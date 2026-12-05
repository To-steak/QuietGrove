using UnityEngine;

namespace QuietGrove.Presentation.ViewContexts
{
    /// <summary>
    /// 모델 하나의 FootPlacement 상태. 다리마다의 배열은 0이 왼쪽, 1이 오른쪽이다.
    /// </summary>
    public class FootPlacementViewContext
    {
        // 골반 본. 낮은 쪽 발에 맞춰 몸을 낮출 때 옮긴다
        public Transform hips;
        // 다리마다 허벅지 본
        public Transform[] upperLegs;
        // 다리마다 무릎 본
        public Transform[] lowerLegs;
        // 다리마다 발목 본
        public Transform[] feet;
        // 다리마다 지금 발을 옮긴 높이 (m). 위가 양수이고, 프레임마다 땅 높이 차이를 향해 따라간다
        public float[] footHeightOffsets;
    }
}
