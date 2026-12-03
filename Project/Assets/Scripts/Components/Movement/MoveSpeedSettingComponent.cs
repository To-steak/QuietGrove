using System;

namespace QuietGrove.Components
{
    /// <summary>
    /// 이동 속도 설정.
    /// </summary>
    [Serializable]
    public struct MoveSpeedSettingComponent
    {
        // 달리지 않을 때의 이동 속도 (m/s)
        public float metersPerSecond;
    }
}
