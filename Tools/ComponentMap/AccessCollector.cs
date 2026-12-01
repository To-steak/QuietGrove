using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace QuietGrove.ComponentMap
{
    /// <summary>
    /// 컴포넌트에 닿는 곳의 종류.
    /// </summary>
    public enum AccessKind
    {
        // 컴포넌트의 필드 값을 꺼낸다
        Read,
        // 컴포넌트의 필드나 컴포넌트 전체에 값을 넣는다(ref·out으로 넘기는 것 포함)
        Write,
        // 필드를 꺼내지 않고 컴포넌트를 통째로 넘기거나 담는다(in·값 인자, 대입의 오른쪽, 반환)
        Pass,
    }

    /// <summary>
    /// 컴포넌트에 닿은 곳 하나.
    /// </summary>
    public sealed class AccessRecord
    {
        public INamedTypeSymbol Component { get; init; }

        // 필드를 거친 접근이면 그 필드 이름, 컴포넌트 전체면 null
        public string FieldName { get; init; }

        public AccessKind Kind { get; init; }

        // 스크립트 루트 아래 상대 경로
        public string FilePath { get; init; }

        public int Line { get; init; }
    }

    /// <summary>
    /// 모은 컴포넌트와 접근 기록.
    /// </summary>
    public sealed class AccessCollection
    {
        public List<INamedTypeSymbol> Components { get; } = new List<INamedTypeSymbol>();

        public List<AccessRecord> Records { get; } = new List<AccessRecord>();
    }

    /// <summary>
    /// 컴파일의 모든 파일을 돌며 컴포넌트에 닿는 식을 읽기·쓰기·넘기기로 나눠 모은다.
    /// </summary>
    public static class AccessCollector
    {
        private const string COMPONENTS_NAMESPACE = "QuietGrove.Components";
        private const string COMPONENT_SUFFIX = "Component";

        public static AccessCollection Collect(ProjectSource source)
        {
            AccessCollection collection = new AccessCollection();
            CollectComponents(source.Compilation.GlobalNamespace, collection.Components);
            collection.Components.Sort(CompareByName);

            foreach (SyntaxTree tree in source.Compilation.SyntaxTrees)
            {
                SemanticModel model = source.Compilation.GetSemanticModel(tree);
                string filePath = ProjectSource.GetRelativePath(source.ScriptRoot, tree.FilePath);
                foreach (SyntaxNode node in tree.GetRoot().DescendantNodes())
                {
                    if (node is ExpressionSyntax expression)
                    {
                        CollectExpression(model, expression, filePath, collection.Records);
                    }
                }
            }

            return collection;
        }

        /// <summary>
        /// 이름이 <c>~Component</c>로 끝나는 <c>QuietGrove.Components</c>의 struct인지 확인한다.
        /// </summary>
        public static bool IsComponent(ITypeSymbol type)
        {
            return type is INamedTypeSymbol named
                && named.TypeKind == TypeKind.Struct
                && named.Name.EndsWith(COMPONENT_SUFFIX, StringComparison.Ordinal)
                && named.ContainingNamespace?.ToDisplayString() == COMPONENTS_NAMESPACE;
        }

        private static int CompareByName(INamedTypeSymbol left, INamedTypeSymbol right)
        {
            return string.CompareOrdinal(left.Name, right.Name);
        }

        private static void CollectComponents(INamespaceSymbol namespaceSymbol, List<INamedTypeSymbol> components)
        {
            foreach (INamedTypeSymbol type in namespaceSymbol.GetTypeMembers())
            {
                if (IsComponent(type))
                {
                    components.Add(type);
                }
            }

            foreach (INamespaceSymbol child in namespaceSymbol.GetNamespaceMembers())
            {
                CollectComponents(child, components);
            }
        }

        private static void CollectExpression(SemanticModel model, ExpressionSyntax expression, string filePath, List<AccessRecord> records)
        {
            // 컴포넌트의 필드를 거치는 접근: a.field, 또는 초기화 식 안의 field = ...
            // new X { field = ... }는 새 값을 만드는 것이라 세지 않는다. 만든 값을 담는 대입(entity.x = new X {...})에서 쓰기로 센다
            if (expression is MemberAccessExpressionSyntax)
            {
                if (model.GetSymbolInfo(expression).Symbol is IFieldSymbol field && !field.IsStatic && IsComponent(field.ContainingType))
                {
                    bool isWrite = IsWriteTarget(expression);
                    if (isWrite && IsCopyTarget(model, expression))
                    {
                        // 값 지역 변수·값 매개변수(복사본)에 쓰는 것은 저장된 컴포넌트를 바꾸지 않는다
                        return;
                    }

                    records.Add(CreateRecord(field.ContainingType, field.Name, isWrite ? AccessKind.Write : AccessKind.Read, filePath, expression));
                }
            }

            // 컴포넌트 전체를 다루는 식: 필드를 꺼내는 쪽(a.field의 a)이 아닐 때만 센다
            if (!IsWholeValueCandidate(expression))
            {
                return;
            }

            // 타입 이름 자리(필드 선언의 타입, typeof, 제네릭 인자)는 값이 아니다
            if (model.GetSymbolInfo(expression).Symbol is ITypeSymbol)
            {
                return;
            }

            ITypeSymbol type = model.GetTypeInfo(expression).Type;
            if (!IsComponent(type) || IsFieldReceiver(model, expression) || IsDeclarationName(model, expression))
            {
                return;
            }

            bool isWholeWrite = IsWriteTarget(expression);
            if (isWholeWrite && IsCopyTarget(model, expression))
            {
                return;
            }

            records.Add(CreateRecord((INamedTypeSymbol)type, null, isWholeWrite ? AccessKind.Write : AccessKind.Pass, filePath, expression));
        }

        /// <summary>
        /// 쓰는 자리가 복사본인지 확인한다. 식의 맨 왼쪽이 값 지역 변수나 값 매개변수이고,
        /// 거치는 값이 모두 struct면 복사본이다. 중간에 배열이나 class를 거치면 저장된 값이다.
        /// </summary>
        internal static bool IsCopyTarget(SemanticModel model, ExpressionSyntax expression)
        {
            ExpressionSyntax current = expression;
            while (true)
            {
                if (current is MemberAccessExpressionSyntax member)
                {
                    ITypeSymbol receiverType = model.GetTypeInfo(member.Expression).Type;
                    if (receiverType == null || receiverType.IsReferenceType)
                    {
                        return false;
                    }

                    current = member.Expression;
                    continue;
                }

                if (current is ParenthesizedExpressionSyntax parenthesized)
                {
                    current = parenthesized.Expression;
                    continue;
                }

                if (!(current is IdentifierNameSyntax))
                {
                    return false;
                }

                ISymbol root = model.GetSymbolInfo(current).Symbol;
                if (root is ILocalSymbol local)
                {
                    return local.RefKind == RefKind.None && !local.Type.IsReferenceType;
                }

                if (root is IParameterSymbol parameter)
                {
                    return parameter.RefKind == RefKind.None && !parameter.Type.IsReferenceType;
                }

                return false;
            }
        }

        private static AccessRecord CreateRecord(INamedTypeSymbol component, string fieldName, AccessKind kind, string filePath, SyntaxNode node)
        {
            return new AccessRecord
            {
                Component = component,
                FieldName = fieldName,
                Kind = kind,
                FilePath = filePath,
                Line = node.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
            };
        }

        private static bool IsWholeValueCandidate(ExpressionSyntax expression)
        {
            // 이름, 멤버 접근, 배열 원소만 센다. 그 밖의 식(new, 호출, 조건식)은 값을 만들 뿐 기존 컴포넌트에 닿지 않는다
            if (expression is ElementAccessExpressionSyntax)
            {
                return true;
            }

            if (expression is MemberAccessExpressionSyntax)
            {
                return true;
            }

            // a.b의 b처럼 멤버 접근의 이름 부분은 멤버 접근 전체에서 이미 센다
            if (expression is IdentifierNameSyntax identifier)
            {
                return !(identifier.Parent is MemberAccessExpressionSyntax parent && parent.Name == identifier);
            }

            return false;
        }

        private static bool IsInitializerTarget(ExpressionSyntax expression)
        {
            return expression is IdentifierNameSyntax
                && expression.Parent is AssignmentExpressionSyntax assignment
                && assignment.Left == expression
                && assignment.Parent is InitializerExpressionSyntax;
        }

        private static bool IsFieldReceiver(SemanticModel model, ExpressionSyntax expression)
        {
            if (!(expression.Parent is MemberAccessExpressionSyntax parent) || parent.Expression != expression)
            {
                return false;
            }

            return model.GetSymbolInfo(parent).Symbol is IFieldSymbol;
        }

        private static bool IsDeclarationName(SemanticModel model, ExpressionSyntax expression)
        {
            // 초기화 식의 왼쪽(new X { position = ... }의 position)은 필드 쓰기로 이미 센다
            return IsInitializerTarget(expression);
        }

        /// <summary>
        /// 식이 값을 받는 자리인지 확인한다. a.b.c = 1이면 a.b.c와 a.b 모두 쓰기다(struct라 바깥 값도 바뀐다).
        /// </summary>
        internal static bool IsWriteTarget(ExpressionSyntax expression)
        {
            SyntaxNode parent = expression.Parent;

            if (parent is AssignmentExpressionSyntax assignment)
            {
                return assignment.Left == expression;
            }

            if (parent is PrefixUnaryExpressionSyntax prefix)
            {
                return prefix.IsKind(SyntaxKind.PreIncrementExpression) || prefix.IsKind(SyntaxKind.PreDecrementExpression);
            }

            if (parent is PostfixUnaryExpressionSyntax)
            {
                return true;
            }

            if (parent is ArgumentSyntax argument)
            {
                return argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword) || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword);
            }

            if (parent is MemberAccessExpressionSyntax member && member.Expression == expression)
            {
                return IsWriteTarget(member);
            }

            if (parent is ElementAccessExpressionSyntax element && element.Expression == expression)
            {
                return IsWriteTarget(element);
            }

            return false;
        }
    }
}
