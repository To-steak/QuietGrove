using UnityEngine;

namespace QuietGrove.Definitions
{
    /// <summary>
    /// SpringBone 한 줄이 흔들리는 방식. 머리카락, 리본처럼 흔들림이 같은 줄끼리 함께 쓴다.
    /// ChainCurve는 줄의 뿌리(0)부터 끝(1)까지 본마다 수치에 곱하는 값이다. 위치는 뿌리부터 그 본까지의 길이를 줄 전체 길이로 나눈 값이다.
    /// </summary>
    [CreateAssetMenu(fileName = "SpringBoneDefinition", menuName = "QuietGrove/Spring Bone Definition")]
    public class SpringBoneDefinition : ScriptableObject
    {
        // 본 끝을 쉬는 자세 쪽으로 되돌리는 세기 (1/s²). 클수록 빨리 돌아오고 덜 늘어진다
        public float stiffness = 60f;
        // stiffness에 곱하는 곡선 (가로: 줄의 위치 0~1, 세로: 배율)
        public AnimationCurve stiffnessChainCurve = AnimationCurve.Constant(0f, 1f, 1f);
        // 본 끝이 쉬는 방향에서 벗어날 수 있는 최대 각도 (도, 0~180). 180이면 제한이 없다
        public float maxSwingAngle = 180f;
        // maxSwingAngle에 곱하는 곡선 (가로: 줄의 위치 0~1, 세로: 배율)
        public AnimationCurve maxSwingAngleChainCurve = AnimationCurve.Constant(0f, 1f, 1f);
        // 1초 동안 줄어드는 흔들림 속도의 비율 (1/s). 클수록 빨리 멈춘다
        public float drag = 4f;
        // drag에 곱하는 곡선 (가로: 줄의 위치 0~1, 세로: 배율)
        public AnimationCurve dragChainCurve = AnimationCurve.Constant(0f, 1f, 1f);
        // 모델이 옮겨진 거리 중 본 끝을 함께 옮기는 비율 (0~1). 1이면 출발하거나 멈출 때 늦게 따라오지 않고, 몸을 돌리거나 애니메이션으로 움직일 때만 흔들린다
        public float inert;
        // inert에 곱하는 곡선 (가로: 줄의 위치 0~1, 세로: 배율)
        public AnimationCurve inertChainCurve = AnimationCurve.Constant(0f, 1f, 1f);
        // 본 끝을 아래로 당기는 가속도 (m/s², 모델 크기 1 기준)
        public float gravity = 1f;
        // 켜면 쉬는 자세가 이미 받고 있는 중력을 뺀다. 뿌리 본이 처음 자세에서 기울어진 만큼만 중력이 걸려, 곧게 서 있으면 처지지 않는다
        public bool isRestPoseGravityCanceled;
        // 본 끝의 반지름 (m, 모델 크기 1 기준). 몸 부위와 이만큼 떨어진다
        public float radius = 0.02f;
        // radius에 곱하는 곡선 (가로: 줄의 위치 0~1, 세로: 배율)
        public AnimationCurve radiusChainCurve = AnimationCurve.Constant(0f, 1f, 1f);
    }
}
