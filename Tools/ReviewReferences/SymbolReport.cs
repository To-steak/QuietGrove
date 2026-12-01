using System.Collections.Generic;

namespace QuietGrove.ReviewReferences
{
    /// <summary>
    /// 심볼 하나와 그 심볼을 쓰는 곳.
    /// </summary>
    public sealed class SymbolReport
    {
        public string Symbol { get; init; }

        public string Name { get; init; }

        // type, field, property, event, method, constructor, enumMember, localFunction 등
        public string Kind { get; init; }

        // 심볼 이름이 선언된 곳. 저장소 루트 기준 경로:줄(1부터)
        public string At { get; init; }

        // diff에서만 쓴다. 선언 줄(이름, 타입, 매개변수)이 바뀌었으면 true
        public bool? SignatureChanged { get; init; }

        public List<ReferenceRecord> References { get; init; }
    }
}
