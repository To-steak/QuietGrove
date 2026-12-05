using System.Collections.Generic;
using QuietGrove.Presentation.Views;
using UnityEngine;

namespace QuietGrove.Presentation.ViewContexts
{
    /// <summary>
    /// 화면 쪽에서 필요한 상태.
    /// </summary>
    public class ViewContext
    {
        // 카메라가 따라가는 대상. 카메라는 이 대상의 회전을 그대로 쓴다
        public Transform cameraTarget;
        // 모델 프리팹 목록. ModelSettingComponent.prefabIndex가 이 목록의 번호다
        public readonly List<ModelView> modelPrefabs = new List<ModelView>();
        // 엔티티 번호마다 붙어 있는 모델
        public readonly Dictionary<int, ModelView> models = new Dictionary<int, ModelView>();
        // 엔티티 번호마다 모델의 SpringBone 상태. 흔들리는 본이 있는 모델만 있다
        public readonly Dictionary<int, SpringBoneViewContext> springBones = new Dictionary<int, SpringBoneViewContext>();
        // 엔티티 번호마다 모델의 FootPlacement 상태. 설정이 있는 모델만 있고, 다리 본을 찾지 못한 모델은 값이 null이다
        public readonly Dictionary<int, FootPlacementViewContext> footPlacements = new Dictionary<int, FootPlacementViewContext>();
    }
}
