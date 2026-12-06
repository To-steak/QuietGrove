using System;

namespace QuietGrove.Components
{
    /// <summary>
    /// 가파른 경사에서 달리기를 막는 설정. 이 컴포넌트가 없는 엔티티는 경사와 상관없이 달린다.
    /// </summary>
    [Serializable]
    public struct RunSlopeSettingComponent
    {
        // 가려는 방향의 경사가 이 각도(도)를 넘으면 달리기를 막는다. 오르막과 내리막에 같이 쓴다
        public float blockSlopeDegrees;
        // 막힌 뒤 경사가 이 각도(도) 이하가 되면 다시 달릴 수 있다. 막는 각도보다 작게 두어 울퉁불퉁한 땅에서 떨리지 않게 한다
        public float releaseSlopeDegrees;
    }
}
