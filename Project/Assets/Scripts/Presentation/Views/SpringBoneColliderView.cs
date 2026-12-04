using UnityEngine;

namespace QuietGrove.Presentation.Views
{
    /// <summary>
    /// SpringBone이 부딪혀 밀려나는 몸 부위의 구. 머리, 몸통처럼 몸을 따라 움직이는 오브젝트에 붙인다. 물리 Collider와는 상관없다.
    /// </summary>
    public class SpringBoneColliderView : MonoBehaviour
    {
        // 구의 반지름 (m, 모델 크기 1 기준). 중심은 이 오브젝트의 위치다
        public float radius = 0.1f;
    }
}
