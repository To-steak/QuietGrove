using System;

namespace QuietGrove.Components
{
    /// <summary>
    /// 걸을 수 있는 땅의 조건 설정.
    /// </summary>
    [Serializable]
    public struct WalkableGroundSettingComponent
    {
        // 한 번에 오르내릴 수 있는 턱 높이 (m). 이보다 낮은 장애물은 벽으로 보지 않는다
        public float stepHeight;
        // 다닐 수 있는 땅의 최대 경사 (도)
        public float maximumSlopeDegrees;
    }
}
