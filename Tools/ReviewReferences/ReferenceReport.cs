using System.Collections.Generic;

namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// refs 명령의 결과.
    /// </summary>
    public sealed class ReferenceReport
    {
        public SymbolReport Target { get; init; }

        public List<string> Warnings { get; init; }

        public ReportSummary Summary { get; init; }
    }
}
