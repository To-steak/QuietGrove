using System.Collections.Generic;

namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// 명령을 끝내지 못했을 때의 결과.
    /// </summary>
    public sealed class ErrorReport
    {
        public string Error { get; init; }

        // 심볼을 하나로 정하지 못했을 때 그 줄에서 찾은 후보
        public List<string> Candidates { get; init; }
    }
}
