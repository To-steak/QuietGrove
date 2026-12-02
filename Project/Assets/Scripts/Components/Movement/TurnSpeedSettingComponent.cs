using System;

namespace QuietGrove.Components
{
    /// <summary>
    /// 회전 속도 설정.
    /// </summary>
    [Serializable]
    public struct TurnSpeedSettingComponent
    {
        // 1초에 도는 각도 (도)
        public float degreesPerSecond;
    }
}
