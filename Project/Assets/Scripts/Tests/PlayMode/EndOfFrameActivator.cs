using UnityEngine;

namespace QuietGrove.Tests.PlayMode
{
    /// <summary>
    /// 다른 LateUpdate가 모두 끝난 뒤 오브젝트를 켠다. 켠 오브젝트들의 Start가 씬을 불러올 때처럼 다음 프레임 처음에 함께 불린다.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class EndOfFrameActivator : MonoBehaviour
    {
        // 켤 오브젝트. 켠 뒤에는 비운다
        public GameObject target;

        private void LateUpdate()
        {
            if (target != null)
            {
                target.SetActive(true);
                target = null;
            }
        }
    }
}
