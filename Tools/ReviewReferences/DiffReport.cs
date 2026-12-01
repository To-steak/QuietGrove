using System.Collections.Generic;

namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// diff 명령의 결과.
    /// </summary>
    public sealed class DiffReport
    {
        public string Base { get; init; }

        public string Commit { get; init; }

        public List<SymbolReport> Changed { get; init; }

        // 상한을 넘어 참조를 찾지 않은 심볼의 이름
        public List<string> TruncatedSymbols { get; init; }

        // commit에서 지워진 파일. 그 안의 심볼은 해석할 수 없어 참조를 찾지 않는다
        public List<string> DeletedFiles { get; init; }

        // 게임 코드(스크립트 루트의 .cs, Tests/ 제외)가 아니라 해석하지 않은 파일
        public List<string> SkippedFiles { get; init; }

        public List<string> Warnings { get; init; }

        public ReportSummary Summary { get; init; }
    }
}
