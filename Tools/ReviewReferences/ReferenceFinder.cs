using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using QuietGrove.ComponentMap;

namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// 게임 코드 전체에서 심볼을 쓰는 곳을 찾아 종류(읽기, 쓰기 등)를 붙인다.
    /// 이름이 아니라 의미 모델이 가리키는 심볼로 비교하므로, 이름이 같은 다른 심볼은 섞이지 않는다.
    /// </summary>
    public sealed class ReferenceFinder
    {
        private const string ATTRIBUTE_SUFFIX = "Attribute";

        private readonly SymbolLocator locator;
        private readonly List<SyntaxTree> orderedTrees = new List<SyntaxTree>();
        private readonly Dictionary<string, List<SimpleNameSyntax>> namesByText = new Dictionary<string, List<SimpleNameSyntax>>(StringComparer.Ordinal);
        private readonly List<SyntaxNode> constructorCalls = new List<SyntaxNode>();
        private readonly List<ElementAccessExpressionSyntax> elementAccesses = new List<ElementAccessExpressionSyntax>();

        public ReferenceFinder(SymbolLocator locator)
        {
            this.locator = locator;
            BuildIndex();
        }

        public List<ReferenceRecord> Find(ISymbol target)
        {
            Dictionary<ISymbol, ISymbol> related = CollectRelatedSymbols(target);
            List<ReferenceRecord> records = new List<ReferenceRecord>();

            if (target is IMethodSymbol method && method.MethodKind == MethodKind.Constructor)
            {
                FindConstructorCalls(related, records);
                return records;
            }

            if (target is IPropertySymbol property && property.IsIndexer)
            {
                FindIndexerAccesses(related, records);
                return records;
            }

            FindNames(target.Name, target, related, records);
            if (target is INamedTypeSymbol && target.Name.EndsWith(ATTRIBUTE_SUFFIX, StringComparison.Ordinal) && target.Name.Length > ATTRIBUTE_SUFFIX.Length)
            {
                FindNames(target.Name.Substring(0, target.Name.Length - ATTRIBUTE_SUFFIX.Length), target, related, records);
            }

            return records;
        }

        private void BuildIndex()
        {
            List<string> paths = new List<string>();
            Dictionary<string, SyntaxTree> treesByPath = new Dictionary<string, SyntaxTree>(StringComparer.Ordinal);
            foreach (SyntaxTree tree in locator.Source.Compilation.SyntaxTrees)
            {
                string path = locator.GetRelativePath(tree.FilePath);
                paths.Add(path);
                treesByPath[path] = tree;
            }

            paths.Sort(StringComparer.Ordinal);
            foreach (string path in paths)
            {
                SyntaxTree tree = treesByPath[path];
                orderedTrees.Add(tree);
                foreach (SyntaxNode node in tree.GetRoot().DescendantNodes())
                {
                    switch (node)
                    {
                        case SimpleNameSyntax name:
                            AddName(name);
                            break;
                        case BaseObjectCreationExpressionSyntax:
                        case ConstructorInitializerSyntax:
                            constructorCalls.Add(node);
                            break;
                        case ElementAccessExpressionSyntax element:
                            elementAccesses.Add(element);
                            break;
                    }
                }
            }
        }

        private void AddName(SimpleNameSyntax name)
        {
            string text = name.Identifier.ValueText;
            if (!namesByText.TryGetValue(text, out List<SimpleNameSyntax> names))
            {
                names = new List<SimpleNameSyntax>();
                namesByText[text] = names;
            }

            names.Add(name);
        }

        /// <summary>
        /// 대상과, 대상이 구현하는 인터페이스 멤버, 대상이 재정의하는 base 멤버. 값은 거쳐 온 멤버(대상 자신이면 null)다.
        /// </summary>
        private static Dictionary<ISymbol, ISymbol> CollectRelatedSymbols(ISymbol target)
        {
            Dictionary<ISymbol, ISymbol> related = new Dictionary<ISymbol, ISymbol>(SymbolEqualityComparer.Default);
            related[target] = null;

            ISymbol overridden = GetOverridden(target);
            while (overridden != null)
            {
                overridden = overridden.OriginalDefinition;
                related[overridden] = overridden;
                overridden = GetOverridden(overridden);
            }

            INamedTypeSymbol containingType = target.ContainingType;
            if (containingType == null || target is INamedTypeSymbol)
            {
                return related;
            }

            foreach (INamedTypeSymbol interfaceType in containingType.AllInterfaces)
            {
                foreach (ISymbol member in interfaceType.GetMembers(target.Name))
                {
                    ISymbol implementation = containingType.FindImplementationForInterfaceMember(member);
                    if (implementation != null && SymbolEqualityComparer.Default.Equals(implementation.OriginalDefinition, target))
                    {
                        related[member.OriginalDefinition] = member.OriginalDefinition;
                    }
                }
            }

            return related;
        }

        private static ISymbol GetOverridden(ISymbol symbol)
        {
            switch (symbol)
            {
                case IMethodSymbol method:
                    return method.OverriddenMethod;
                case IPropertySymbol property:
                    return property.OverriddenProperty;
                case IEventSymbol eventSymbol:
                    return eventSymbol.OverriddenEvent;
                default:
                    return null;
            }
        }

        private void FindNames(string text, ISymbol target, Dictionary<ISymbol, ISymbol> related, List<ReferenceRecord> records)
        {
            if (!namesByText.TryGetValue(text, out List<SimpleNameSyntax> names))
            {
                return;
            }

            foreach (SimpleNameSyntax name in names)
            {
                if (IsInUsingDirective(name))
                {
                    continue;
                }

                SemanticModel model = locator.GetModel(name.SyntaxTree);
                ISymbol symbol = SymbolLocator.Normalize(GetSymbol(model, name));
                if (symbol == null || !related.TryGetValue(symbol, out ISymbol through))
                {
                    continue;
                }

                AddRecord(records, model, name, ClassifyName(model, name, target), through);
            }
        }

        private void FindConstructorCalls(Dictionary<ISymbol, ISymbol> related, List<ReferenceRecord> records)
        {
            foreach (SyntaxNode call in constructorCalls)
            {
                SemanticModel model = locator.GetModel(call.SyntaxTree);
                ISymbol symbol = SymbolLocator.Normalize(GetSymbol(model, call));
                if (symbol != null && related.TryGetValue(symbol, out ISymbol through))
                {
                    AddRecord(records, model, call, "call", through);
                }
            }
        }

        private void FindIndexerAccesses(Dictionary<ISymbol, ISymbol> related, List<ReferenceRecord> records)
        {
            foreach (ElementAccessExpressionSyntax access in elementAccesses)
            {
                SemanticModel model = locator.GetModel(access.SyntaxTree);
                ISymbol symbol = SymbolLocator.Normalize(GetSymbol(model, access));
                if (symbol != null && related.TryGetValue(symbol, out ISymbol through))
                {
                    AddRecord(records, model, access, ClassifyValue(model, access), through);
                }
            }
        }

        private void AddRecord(List<ReferenceRecord> records, SemanticModel model, SyntaxNode node, string kind, ISymbol through)
        {
            string at = locator.FormatLocation(node.SyntaxTree, node.SpanStart);
            string throughText = through == null ? null : SymbolLocator.FormatSymbol(through);
            foreach (ReferenceRecord existing in records)
            {
                if (existing.At == at && existing.Kind == kind && existing.Through == throughText)
                {
                    return;
                }
            }

            records.Add(new ReferenceRecord
            {
                At = at,
                Kind = kind,
                Through = throughText,
                Member = locator.GetContainingMember(model, node),
                Code = SymbolLocator.GetLineText(node.SyntaxTree, node.SpanStart),
            });
        }

        private static ISymbol GetSymbol(SemanticModel model, SyntaxNode node)
        {
            SymbolInfo info = model.GetSymbolInfo(node);
            if (info.Symbol != null)
            {
                return info.Symbol;
            }

            return info.CandidateSymbols.Length == 1 ? info.CandidateSymbols[0] : null;
        }

        private static bool IsInUsingDirective(SyntaxNode node)
        {
            foreach (SyntaxNode ancestor in node.Ancestors())
            {
                if (ancestor is UsingDirectiveSyntax)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 이름 하나가 대상을 어떻게 쓰는지 정한다. 기준은 README의 "참조의 종류".
        /// </summary>
        private static string ClassifyName(SemanticModel model, SimpleNameSyntax name, ISymbol target)
        {
            if (target is INamedTypeSymbol)
            {
                return "type";
            }

            ExpressionSyntax expression = name;
            if (name.Parent is MemberAccessExpressionSyntax member && member.Name == name)
            {
                expression = member;
            }
            else if (name.Parent is MemberBindingExpressionSyntax binding && binding.Name == name)
            {
                expression = binding;
            }

            if (target is IMethodSymbol)
            {
                return expression.Parent is InvocationExpressionSyntax invocation && invocation.Expression == expression ? "call" : "pass";
            }

            if (target is IEventSymbol && expression.Parent is InvocationExpressionSyntax eventInvocation && eventInvocation.Expression == expression)
            {
                return "call";
            }

            return ClassifyValue(model, expression);
        }

        /// <summary>
        /// 값(필드, 프로퍼티, 인덱서, 이벤트)을 쓰는 식의 종류. 쓰기 판정은 컴포넌트 지도와 같다.
        /// </summary>
        private static string ClassifyValue(SemanticModel model, ExpressionSyntax expression)
        {
            if (AccessCollector.IsWriteTarget(expression))
            {
                return AccessCollector.IsCopyTarget(model, expression) ? "copyWrite" : "write";
            }

            ITypeSymbol type = model.GetTypeInfo(expression).Type;
            if (IsWholeStruct(type) && IsPassPosition(expression))
            {
                return "pass";
            }

            return "read";
        }

        /// <summary>
        /// 필드를 꺼내지 않고 통째로 넘길 만한 struct인지 확인한다. 숫자, bool, enum은 값 하나라 읽기로 센다.
        /// </summary>
        private static bool IsWholeStruct(ITypeSymbol type)
        {
            return type != null && type.TypeKind == TypeKind.Struct && type.SpecialType == SpecialType.None;
        }

        /// <summary>
        /// 값을 통째로 넘기거나 담는 자리: in·값 인자, 대입·초기값의 오른쪽, 반환, ref 지역 변수.
        /// </summary>
        private static bool IsPassPosition(ExpressionSyntax expression)
        {
            SyntaxNode parent = expression.Parent;
            while (parent is ParenthesizedExpressionSyntax || parent is RefExpressionSyntax)
            {
                parent = parent.Parent;
            }

            switch (parent)
            {
                case ArgumentSyntax:
                case EqualsValueClauseSyntax:
                case ReturnStatementSyntax:
                case ArrowExpressionClauseSyntax:
                    return true;
                case AssignmentExpressionSyntax assignment:
                    return assignment.Right == expression || assignment.Right is RefExpressionSyntax;
                default:
                    return false;
            }
        }
    }
}
