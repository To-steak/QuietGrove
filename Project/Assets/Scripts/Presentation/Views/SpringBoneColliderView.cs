using UnityEngine;

namespace QuietGrove.Presentation.Views
{
    /// <summary>
    /// SpringBone이 부딪혀 밀려나는 몸 부위의 구나 캡슐. 머리, 몸통처럼 몸을 따라 움직이는 오브젝트에 붙인다. 물리 Collider와는 상관없다.
    /// 캡슐의 축은 이 오브젝트의 로컬 Y축이고, 중심은 이 오브젝트의 위치다.
    /// </summary>
    public class SpringBoneColliderView : MonoBehaviour
    {
        // -Y 쪽 끝의 반지름 (m, 모델 크기 1 기준). length가 0이면 구의 반지름이다
        public float radius = 0.1f;
        // 두 끝 구의 중심 사이 거리 (m, 모델 크기 1 기준). 중심에서 로컬 Y축으로 위아래 절반씩 뻗는다. 0이면 구다
        public float length;
        // +Y 쪽 끝의 반지름 (m, 모델 크기 1 기준). 0이면 radius와 같다
        public float endRadius;
    }
}
