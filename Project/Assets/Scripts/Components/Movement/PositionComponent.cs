using UnityEngine;

namespace QuietGrove.Components
{
    /// <summary>
    /// 엔티티의 위치. 발바닥 기준이다.
    /// </summary>
    public struct PositionComponent
    {
        // 이번 틱을 시작할 때의 월드 위치 (m). 화면 보간과, FallSystem이 이번 틱에 걸은 거리와 올라서는 중인지를 아는 데 쓴다
        public Vector3 previous;
        // 지금 틱의 월드 위치 (m)
        public Vector3 current;
    }
}
