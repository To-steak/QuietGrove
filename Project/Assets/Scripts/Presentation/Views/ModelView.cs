using QuietGrove.Definitions;
using UnityEngine;

namespace QuietGrove.Presentation.Views
{
    /// <summary>
    /// 엔티티를 화면에 보여 주는 모델의 참조.
    /// </summary>
    public class ModelView : MonoBehaviour
    {
        // 모델의 애니메이터
        public Animator animator;
        // 발자국 소리를 내는 곳. 비어 있으면 소리를 내지 않는다
        public AudioSource audioSource;
        // 흔들리는 본의 줄. 비어 있으면 흔들리는 본이 없다
        public SpringBoneChainView[] springBoneChains = new SpringBoneChainView[0];
        // SpringBone이 부딪히는 몸 부위. 모든 줄이 모든 몸 부위와 부딪힌다
        public SpringBoneColliderView[] springBoneColliders = new SpringBoneColliderView[0];
        // 발을 땅 높이에 맞추는 방식. 비어 있으면 맞추지 않는다. 애니메이터가 Humanoid여야 한다
        public FootPlacementDefinition footPlacementDefinition;
        // 발이 땅에 닿았다는 표시. 그때 애니메이션 클립의 비중(0~1)이고, 0이면 닿지 않았다
        [System.NonSerialized] public float footstepWeight;

        /// <summary>
        /// 발이 땅에 닿았다는 표시를 남긴다. 애니메이션 이벤트가 이 이름으로 부르므로, 애니메이터와 같은 오브젝트에 있어야 한다.
        /// </summary>
        /// <param name="animationEvent">발이 닿는 시점에 넣은 애니메이션 이벤트</param>
        public void OnFootstep(AnimationEvent animationEvent)
        {
            footstepWeight = Mathf.Max(footstepWeight, animationEvent.animatorClipInfo.weight);
        }
    }
}
