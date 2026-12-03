using System;

namespace QuietGrove.Components
{
    /// <summary>
    /// 착지 설정.
    /// </summary>
    [Serializable]
    public struct LandingSettingComponent
    {
        // 낙하로 보는 최소 속도 (m/s). 미끄러지는 속도보다 커야 미끄러질 때 낙하로 보지 않는다
        public float minimumFallSpeed;
        // 착지한 뒤 움직이지 못하는 틱 수. 애니메이터의 착지 동작 길이와 맞춘다
        public int moveLockTicks;
    }
}
