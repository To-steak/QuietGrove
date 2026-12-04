using UnityEngine;

namespace QuietGrove.Definitions
{
    /// <summary>
    /// SpringBone 한 줄이 흔들리는 방식. 머리카락, 리본처럼 흔들림이 같은 줄끼리 함께 쓴다.
    /// </summary>
    [CreateAssetMenu(fileName = "SpringBoneDefinition", menuName = "QuietGrove/Spring Bone Definition")]
    public class SpringBoneDefinition : ScriptableObject
    {
        // 본 끝을 쉬는 자세 쪽으로 되돌리는 세기 (1/s²). 클수록 빨리 돌아오고 덜 늘어진다
        public float stiffness = 60f;
        // 1초 동안 줄어드는 흔들림 속도의 비율 (1/s). 클수록 빨리 멈춘다
        public float drag = 4f;
        // 본 끝을 아래로 당기는 가속도 (m/s², 모델 크기 1 기준)
        public float gravity = 1f;
        // 본 끝의 반지름 (m, 모델 크기 1 기준). 몸 부위와 이만큼 떨어진다
        public float radius = 0.02f;
    }
}
