using System;

namespace QuietGrove.Components
{
    /// <summary>
    /// 공격하는 동안의 이동.
    /// </summary>
    [Serializable]
    public struct AttackMoveSettingComponent
    {
        // 공격하는 동안 걷기 속도에 곱하는 비율 (0~1)
        public float speedScale;
    }
}
