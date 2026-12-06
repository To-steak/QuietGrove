using System;

namespace QuietGrove.Components
{
    /// <summary>
    /// 경사에서 보폭을 줄이는 설정. 보폭 비율은 옮기는 거리와 화면의 보폭에 함께 곱한다.
    /// </summary>
    [Serializable]
    public struct SlopeStrideSettingComponent
    {
        // 가려는 방향의 경사가 이 각도(도)를 넘으면 보폭을 줄이기 시작한다. 오르막과 내리막에 같이 쓴다
        public float shrinkStartSlopeDegrees;
        // 가려는 방향의 경사가 이 각도(도) 이상이면 보폭을 가장 작은 비율까지 줄인다
        public float shrinkFullSlopeDegrees;
        // 가장 가파른 경사에서의 보폭 비율 (평지 1에 대한 비율)
        public float minimumScale;
    }
}
