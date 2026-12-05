using UnityEngine;

namespace QuietGrove.Definitions
{
    /// <summary>
    /// 모델의 발을 발아래 땅 높이에 맞추는 방식. 거리 값은 모델 크기 1 기준이고, 쓸 때 모델의 크기를 곱한다.
    /// 땅을 찾는 범위와 발을 옮기는 최대 높이는 엔티티의 턱 높이(WalkableGroundSettingComponent.stepHeight)를 쓴다.
    /// </summary>
    [CreateAssetMenu(fileName = "FootPlacementDefinition", menuName = "QuietGrove/Foot Placement Definition")]
    public class FootPlacementDefinition : ScriptableObject
    {
        // 땅을 디딘 발의 발목이 모델 발밑보다 높은 거리 (m, 모델 크기 1 기준). 발목이 이 높이에 있으면 발바닥을 땅의 기울기에 다 맞춘다
        public float groundedAnkleHeight = 0.06f;
        // 발목이 디딘 높이보다 이만큼 더 들리면 발바닥 기울이기를 다 푼다 (m, 모델 크기 1 기준). 그 사이는 비율대로 기울인다
        public float tiltReleaseHeight = 0.05f;
        // 발과 몸이 땅 높이 차이를 따라가는 빠르기 (1/s). 클수록 빨리 따라가고, 착지하거나 턱을 넘을 때 더 튄다
        public float followSpeed = 15f;
        // 바라보는 방향의 경사가 이 각도(도)를 넘으면 보폭을 줄이기 시작한다. 오르막과 내리막에 같이 쓴다
        public float strideShrinkStartSlopeDegrees = 10f;
        // 바라보는 방향의 경사가 이 각도(도) 이상이면 보폭을 가장 작은 보폭 비율까지 줄인다
        public float strideShrinkFullSlopeDegrees = 35f;
        // 가장 가파른 경사에서 애니메이션의 보폭에 곱하는 비율. 같은 속도를 내도록 움직이는 동안 애니메이션을 이 비율로 나눈 만큼 빠르게 재생한다
        public float minimumStrideScale = 0.6f;
    }
}
