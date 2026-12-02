using UnityEngine;

namespace QuietGrove.Components
{
    /// <summary>
    /// 엔티티의 위치. 발바닥 기준이다.
    /// </summary>
    public struct PositionComponent
    {
        // 이전 틱의 월드 위치 (m). 화면 보간에 쓴다
        public Vector3 previous;
        // 지금 틱의 월드 위치 (m)
        public Vector3 current;
    }
}
