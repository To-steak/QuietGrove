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
        // 지금 애니메이션의 보폭에 곱하는 비율. 프레임마다 발밑 경사로 정한 비율을 향해 따라간다
        public float strideScale = 1f;
        // 애니메이션이 정한 골반의 로컬 위치. 애니메이터가 본을 쓰지 않은 프레임(화면 밖 등)에는 이 값으로 되돌린 뒤 맞춘다
        public Vector3 animatedHipsLocalPosition;
        // 지난 프레임에 맞춘 뒤의 골반 로컬 위치. 이 값과 다르면 애니메이터가 골반을 새로 쓴 것이다
        public Vector3 writtenHipsLocalPosition;
        // 다리마다 애니메이션이 정한 허벅지의 로컬 회전
        public readonly Quaternion[] animatedUpperLegLocalRotations = new Quaternion[2];
        // 다리마다 지난 프레임에 맞춘 뒤의 허벅지 로컬 회전. 처음에는 어떤 회전과도 같지 않은 0이다
        public readonly Quaternion[] writtenUpperLegLocalRotations = new Quaternion[2];
        // 다리마다 애니메이션이 정한 무릎의 로컬 회전
        public readonly Quaternion[] animatedLowerLegLocalRotations = new Quaternion[2];
        // 다리마다 지난 프레임에 맞춘 뒤의 무릎 로컬 회전. 처음에는 어떤 회전과도 같지 않은 0이다
        public readonly Quaternion[] writtenLowerLegLocalRotations = new Quaternion[2];
        // 다리마다 애니메이션이 정한 발목의 로컬 회전
        public readonly Quaternion[] animatedFootLocalRotations = new Quaternion[2];
        // 다리마다 지난 프레임에 맞춘 뒤의 발목 로컬 회전. 처음에는 어떤 회전과도 같지 않은 0이다
        public readonly Quaternion[] writtenFootLocalRotations = new Quaternion[2];
    }
}
