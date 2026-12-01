using Microsoft.CodeAnalysis;

namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// diff에서 바뀐 심볼 하나.
    /// </summary>
    public sealed class ChangedSymbol
    {
        public ISymbol Symbol { get; init; }

        public bool IsSignatureChanged { get; set; }
    }
}
