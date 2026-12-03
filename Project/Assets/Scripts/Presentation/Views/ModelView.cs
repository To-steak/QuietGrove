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
