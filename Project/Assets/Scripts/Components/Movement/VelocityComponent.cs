using UnityEngine;

namespace QuietGrove.Components
{
    /// <summary>
    /// 엔티티가 가려는 속도. 장애물에 막혀도 줄지 않는다.
    /// </summary>
    public struct VelocityComponent
    {
        // XZ 평면의 속도 (m/s). y는 0이다
        public Vector3 value;
    }
}
