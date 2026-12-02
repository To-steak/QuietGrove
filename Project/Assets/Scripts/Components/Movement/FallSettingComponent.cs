using System;

namespace QuietGrove.Components
{
    /// <summary>
    /// 떨어지기 설정.
    /// </summary>
    [Serializable]
    public struct FallSettingComponent
    {
        // 떨어지는 속도가 1초에 빨라지는 정도 (m/s²)
        public float acceleration;
        // 떨어지는 최고 속도 (m/s)
        public float maximumSpeed;
        // 가파른 면이나 모서리에서 미끄러지는 속도 (m/s)
        public float slideSpeed;
    }
}
