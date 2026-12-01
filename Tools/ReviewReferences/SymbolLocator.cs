using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using QuietGrove.ComponentMap;

namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// 파일과 줄로 심볼을 찾고, 선언과 참조의 위치를 저장소 루트 기준 <c>경로:줄</c>로 적는다.
    /// </summary>
    public sealed class SymbolLocator
    {
        private readonly Dictionary<string, SyntaxTree> treesByPath = new Dictionary<string, SyntaxTree>(StringComparer.OrdinalIgnoreCase);

        public SymbolLocator(string repositoryRoot, ProjectSource source)
        {
            RepositoryRoot = repositoryRoot;
            Source = source;
            foreach (SyntaxTree tree in source.Compilation.SyntaxTrees)
            {
                treesByPath[GetRelativePath(tree.FilePath)] = tree;
            }
        }

        public string RepositoryRoot { get; }

        public ProjectSource Source { get; }

        public string GetRelativePath(string path)
        {
            return Path.GetRelativePath(RepositoryRoot, Path.GetFullPath(path)).Replace('\\', '/');
        }

        public SyntaxTree FindTree(string relativePath)
        {
            string normalizedPath = relativePath.Replace('\\', '/');
            return treesByPath.TryGetValue(normalizedPath, out SyntaxTree tree) ? tree : null;
        }

        public SemanticModel GetModel(SyntaxTree tree)
        {
            return Source.Compilation.GetSemanticModel(tree);
        }

        public string FormatLocation(SyntaxTree tree, int position)
        {
            int line = tree.GetLineSpan(new Microsoft.CodeAnalysis.Text.TextSpan(position, 0)).StartLinePosition.Line + 1;
            return GetRelativePath(tree.FilePath) + ":" + line;
        }

        /// <summary>
        /// 심볼 이름이 선언된 곳. 소스에 없는 심볼(Unity, 패키지)이면 null.
        /// </summary>
        public string FormatDeclaration(ISymbol symbol)
        {
            foreach (Location location in symbol.Locations)
            {
                if (location.IsInSource)
                {
                    return FormatLocation(location.SourceTree, location.SourceSpan.Start);
                }
            }

            return null;
        }

        public static string GetLineText(SyntaxTree tree, int position)
        {
            Microsoft.CodeAnalysis.Text.SourceText text = tree.GetText();
            return text.Lines.GetLineFromPosition(position).ToString().Trim();
        }

        /// <summary>
        /// 줄(1부터)에서 이름이 name인 식별자가 가리키거나 선언하는 심볼을 모은다.
        /// </summary>
        public List<ISymbol> FindSymbolsAt(SyntaxTree tree, int line, string name)
        {
            List<ISymbol> symbols = new List<ISymbol>();
            Microsoft.CodeAnalysis.Text.SourceText text = tree.GetText();
            if (line < 1 || line > text.Lines.Count)
            {
                return symbols;
            }

            SemanticModel model = GetModel(tree);
            Microsoft.CodeAnalysis.Text.TextSpan lineSpan = text.Lines[line - 1].Span;
            foreach (SyntaxToken token in tree.GetRoot().DescendantTokens(lineSpan))
            {
                if (!token.IsKind(SyntaxKind.IdentifierToken) || token.ValueText != name || !lineSpan.Contains(token.SpanStart))
                {
                    continue;
                }

                ISymbol symbol = GetDeclaredSymbol(model, token) ?? GetReferencedSymbol(model, token);
                symbol = Normalize(symbol);
                if (symbol != null && !ContainsSymbol(symbols, symbol))
                {
                    symbols.Add(symbol);
                }
            }

            return symbols;
        }

        /// <summary>
        /// 바뀐 줄을 고를 단위인 선언(타입, 멤버, 필드의 변수 하나)을 파일에서 모두 모은다.
        /// 지역 함수는 바깥 메서드의 일부로 본다.
        /// </summary>
        public static List<SyntaxNode> CollectDeclarations(SyntaxTree tree)
        {
            List<SyntaxNode> declarations = new List<SyntaxNode>();
            foreach (SyntaxNode node in tree.GetRoot().DescendantNodes())
            {
                if (node is BaseTypeDeclarationSyntax
                    || node is DelegateDeclarationSyntax
                    || node is BaseMethodDeclarationSyntax
                    || node is BasePropertyDeclarationSyntax
                    || node is EnumMemberDeclarationSyntax
                    || node is BaseFieldDeclarationSyntax)
                {
                    declarations.Add(node);
                }
            }

            return declarations;
        }

        /// <summary>
        /// 선언 노드가 만드는 심볼. 필드 선언은 변수마다 하나씩 나온다.
        /// </summary>
        public static List<ISymbol> GetDeclaredSymbols(SemanticModel model, SyntaxNode declaration)
        {
            List<ISymbol> symbols = new List<ISymbol>();
            if (declaration is BaseFieldDeclarationSyntax field)
            {
                foreach (VariableDeclaratorSyntax variable in field.Declaration.Variables)
                {
                    ISymbol symbol = model.GetDeclaredSymbol(variable);
                    if (symbol != null)
                    {
                        symbols.Add(symbol);
                    }
                }

                return symbols;
            }

            ISymbol declared = model.GetDeclaredSymbol(declaration);
            if (declared != null)
            {
                symbols.Add(declared);
            }

            return symbols;
        }

        /// <summary>
        /// 선언의 시그니처(이름, 타입, 매개변수, 특성)가 끝나는 위치. 본문, 접근자, 초기값은 시그니처가 아니다.
        /// </summary>
        public static int GetSignatureEnd(SyntaxNode declaration)
        {
            switch (declaration)
            {
                case BaseTypeDeclarationSyntax type:
                    return type.OpenBraceToken.IsMissing ? type.Span.End : type.OpenBraceToken.SpanStart;
                case BaseMethodDeclarationSyntax method:
                    if (method.Body != null)
                    {
                        return method.Body.SpanStart;
                    }

                    return method.ExpressionBody != null ? method.ExpressionBody.SpanStart : method.Span.End;
                case PropertyDeclarationSyntax property:
                    if (property.AccessorList != null)
                    {
                        return property.AccessorList.SpanStart;
                    }

                    return property.ExpressionBody != null ? property.ExpressionBody.SpanStart : property.Span.End;
                case BasePropertyDeclarationSyntax otherProperty:
                    return otherProperty.AccessorList != null ? otherProperty.AccessorList.SpanStart : otherProperty.Span.End;
                case BaseFieldDeclarationSyntax field:
                    VariableDeclaratorSyntax lastVariable = field.Declaration.Variables[field.Declaration.Variables.Count - 1];
                    return lastVariable.Initializer != null ? lastVariable.Initializer.SpanStart : field.Span.End;
                default:
                    return declaration.Span.End;
            }
        }

        /// <summary>
        /// 참조가 든 멤버. 접근자는 프로퍼티로, 익명 함수는 바깥 멤버로 올린다.
        /// </summary>
        public MemberLocation GetContainingMember(SemanticModel model, SyntaxNode node)
        {
            foreach (SyntaxNode ancestor in node.AncestorsAndSelf())
            {
                ISymbol symbol = null;
                if (ancestor is LocalFunctionStatementSyntax
                    || ancestor is BaseMethodDeclarationSyntax
                    || ancestor is BasePropertyDeclarationSyntax
                    || ancestor is EnumMemberDeclarationSyntax
                    || ancestor is BaseTypeDeclarationSyntax
                    || ancestor is DelegateDeclarationSyntax)
                {
                    symbol = model.GetDeclaredSymbol(ancestor);
                }
                else if (ancestor is VariableDeclaratorSyntax variable && variable.Parent?.Parent is BaseFieldDeclarationSyntax)
                {
                    symbol = model.GetDeclaredSymbol(variable);
                }

                symbol = Normalize(symbol);
                if (symbol != null)
                {
                    return new MemberLocation
                    {
                        Symbol = FormatSymbol(symbol),
                        Name = GetLookupName(symbol),
                        At = FormatDeclaration(symbol),
                    };
                }
            }

            return null;
        }

        /// <summary>
        /// 접근자는 프로퍼티로, 확장 메서드 호출형은 원래 선언으로, 제네릭 사용형은 원래 정의로 바꾼다.
        /// </summary>
        public static ISymbol Normalize(ISymbol symbol)
        {
            if (symbol is IMethodSymbol method)
            {
                if (method.AssociatedSymbol != null && (method.MethodKind == MethodKind.PropertyGet || method.MethodKind == MethodKind.PropertySet
                    || method.MethodKind == MethodKind.EventAdd || method.MethodKind == MethodKind.EventRemove))
                {
                    symbol = method.AssociatedSymbol;
                }
                else if (method.ReducedFrom != null)
                {
                    symbol = method.ReducedFrom;
                }
            }

            return symbol?.OriginalDefinition;
        }

        public static string FormatSymbol(ISymbol symbol)
        {
            return symbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
        }

        /// <summary>
        /// refs의 --name에 넘길 이름. 생성자는 타입 이름으로 선언되므로 타입 이름이다.
        /// </summary>
        public static string GetLookupName(ISymbol symbol)
        {
            if (symbol is IMethodSymbol method && (method.MethodKind == MethodKind.Constructor || method.MethodKind == MethodKind.StaticConstructor))
            {
                return method.ContainingType.Name;
            }

            return symbol.Name;
        }

        public static string GetKindName(ISymbol symbol)
        {
            switch (symbol)
            {
                case INamedTypeSymbol:
                    return "type";
                case IFieldSymbol field:
                    return field.ContainingType?.TypeKind == TypeKind.Enum ? "enumMember" : "field";
                case IPropertySymbol property:
                    return property.IsIndexer ? "indexer" : "property";
                case IEventSymbol:
                    return "event";
                case IMethodSymbol method:
                    switch (method.MethodKind)
                    {
                        case MethodKind.Constructor:
                        case MethodKind.StaticConstructor:
                            return "constructor";
                        case MethodKind.LocalFunction:
                            return "localFunction";
                        case MethodKind.UserDefinedOperator:
                        case MethodKind.Conversion:
                            return "operator";
                        default:
                            return "method";
                    }
                case ILocalSymbol:
                    return "local";
                case IParameterSymbol:
                    return "parameter";
                default:
                    return symbol.Kind.ToString();
            }
        }

        public static bool ContainsSymbol(List<ISymbol> symbols, ISymbol symbol)
        {
            foreach (ISymbol existing in symbols)
            {
                if (SymbolEqualityComparer.Default.Equals(existing, symbol))
                {
                    return true;
                }
            }

            return false;
        }

        private static ISymbol GetDeclaredSymbol(SemanticModel model, SyntaxToken token)
        {
            SyntaxNode parent = token.Parent;
            if (parent == null || parent is IdentifierNameSyntax || parent is GenericNameSyntax)
            {
                return null;
            }

            ISymbol symbol = model.GetDeclaredSymbol(parent);
            if (symbol == null)
            {
                return null;
            }

            // 선언 노드의 이름 토큰일 때만 그 선언으로 본다(특성 인자 등 다른 토큰은 제외)
            foreach (Location location in symbol.Locations)
            {
                if (location.IsInSource && location.SourceTree == token.SyntaxTree && location.SourceSpan.Start == token.SpanStart)
                {
                    return symbol;
                }
            }

            return null;
        }

        private static ISymbol GetReferencedSymbol(SemanticModel model, SyntaxToken token)
        {
            if (!(token.Parent is SimpleNameSyntax name))
            {
                return null;
            }

            SymbolInfo info = model.GetSymbolInfo(name);
            if (info.Symbol != null)
            {
                return info.Symbol;
            }

            return info.CandidateSymbols.Length == 1 ? info.CandidateSymbols[0] : null;
        }
    }
}
