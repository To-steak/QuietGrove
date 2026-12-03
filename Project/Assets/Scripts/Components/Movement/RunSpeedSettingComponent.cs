using System;

namespace QuietGrove.Components
{
    /// <summary>
    /// 달리기 속도 설정. 이 컴포넌트가 없는 엔티티는 달리지 않는다.
    /// </summary>
    [Serializable]
    public struct RunSpeedSettingComponent
    {
        // 달리는 속도 (m/s)
        public float metersPerSecond;
    }
}
