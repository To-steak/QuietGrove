using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// 바뀐 줄 묶음을 그 줄을 품은 가장 안쪽 선언(타입, 멤버, 필드의 변수)으로 바꾼다.
    /// 선언의 범위는 위의 주석부터 끝까지이고, 줄이 지워지기만 한 곳은 지워진 자리의 앞뒤 줄을 함께 품은 선언으로 본다.
    /// </summary>
    public static class ChangedSymbolCollector
    {
        public static List<ChangedSymbol> Collect(SymbolLocator locator, List<ChangedHunk> hunks, List<string> skippedFiles)
        {
            List<ChangedSymbol> changedSymbols = new List<ChangedSymbol>();
            Dictionary<SyntaxTree, List<SyntaxNode>> declarationsByTree = new Dictionary<SyntaxTree, List<SyntaxNode>>();

            foreach (ChangedHunk hunk in hunks)
            {
                SyntaxTree tree = locator.FindTree(hunk.FilePath);
                if (tree == null)
                {
                    if (!skippedFiles.Contains(hunk.FilePath))
                    {
                        skippedFiles.Add(hunk.FilePath);
                    }

                    continue;
                }

                if (!declarationsByTree.TryGetValue(tree, out List<SyntaxNode> declarations))
                {
                    declarations = SymbolLocator.CollectDeclarations(tree);
                    declarationsByTree[tree] = declarations;
                }

                SemanticModel model = locator.GetModel(tree);
                if (hunk.LineCount == 0)
                {
                    AddDeletionPoint(changedSymbols, model, tree, declarations, hunk.StartLine);
                    continue;
                }

                for (int line = hunk.StartLine; line < hunk.StartLine + hunk.LineCount; line++)
                {
                    SyntaxNode declaration = FindInnermost(tree, declarations, line, line);
                    if (declaration != null)
                    {
                        AddDeclaration(changedSymbols, model, declaration, IsSignatureLine(tree, declaration, line, line));
                    }
                }
            }

            return changedSymbols;
        }

        /// <summary>
        /// line 다음에서 줄이 지워진 곳. line과 line + 1을 함께 품은 선언이 바뀐 것이다.
        /// </summary>
        private static void AddDeletionPoint(List<ChangedSymbol> changedSymbols, SemanticModel model, SyntaxTree tree, List<SyntaxNode> declarations, int line)
        {
            SyntaxNode declaration = FindInnermost(tree, declarations, line, line + 1);
            if (declaration != null)
            {
                // 지워진 자리의 앞뒤 줄이 모두 시그니처 안이어야 시그니처가 바뀐 것이다
                AddDeclaration(changedSymbols, model, declaration, IsSignatureLine(tree, declaration, line + 1, line));
            }
        }

        private static void AddDeclaration(List<ChangedSymbol> changedSymbols, SemanticModel model, SyntaxNode declaration, bool isSignatureChanged)
        {
            foreach (ISymbol declared in SymbolLocator.GetDeclaredSymbols(model, declaration))
            {
                ISymbol symbol = SymbolLocator.Normalize(declared);
                ChangedSymbol existing = FindChanged(changedSymbols, symbol);
                if (existing == null)
                {
                    changedSymbols.Add(new ChangedSymbol { Symbol = symbol, IsSignatureChanged = isSignatureChanged });
                }
                else if (isSignatureChanged)
                {
                    existing.IsSignatureChanged = true;
                }
            }
        }

        private static ChangedSymbol FindChanged(List<ChangedSymbol> changedSymbols, ISymbol symbol)
        {
            foreach (ChangedSymbol changed in changedSymbols)
            {
                if (SymbolEqualityComparer.Default.Equals(changed.Symbol, symbol))
                {
                    return changed;
                }
            }

            return null;
        }

        /// <summary>
        /// firstLine부터 lastLine까지(1부터)를 모두 품은 선언 중 범위가 가장 좁은 것.
        /// </summary>
        private static SyntaxNode FindInnermost(SyntaxTree tree, List<SyntaxNode> declarations, int firstLine, int lastLine)
        {
            SyntaxNode innermost = null;
            foreach (SyntaxNode declaration in declarations)
            {
                int startLine = GetLine(tree, declaration.FullSpan.Start);
                int endLine = GetLine(tree, Math.Max(declaration.Span.Start, declaration.Span.End - 1));
                if (startLine > firstLine || endLine < lastLine)
                {
                    continue;
                }

                if (innermost == null || declaration.FullSpan.Length < innermost.FullSpan.Length)
                {
                    innermost = declaration;
                }
            }

            return innermost;
        }

        /// <summary>
        /// 바뀐 줄이 선언의 시그니처(특성부터 본문·접근자·초기값 앞까지)에 걸리는지 확인한다.
        /// </summary>
        private static bool IsSignatureLine(SyntaxTree tree, SyntaxNode declaration, int firstLine, int lastLine)
        {
            int signatureStartLine = GetLine(tree, declaration.Span.Start);
            int signatureEnd = SymbolLocator.GetSignatureEnd(declaration);
            int signatureEndLine = GetLine(tree, Math.Max(declaration.Span.Start, signatureEnd - 1));
            return firstLine <= signatureEndLine && lastLine >= signatureStartLine;
        }

        private static int GetLine(SyntaxTree tree, int position)
        {
            return tree.GetLineSpan(new Microsoft.CodeAnalysis.Text.TextSpan(position, 0)).StartLinePosition.Line + 1;
        }
    }
}
