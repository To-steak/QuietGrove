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
    }
}
