using QuietGrove.Presentation.Views;
using UnityEngine;

namespace QuietGrove.Presentation.ViewContexts
{
    /// <summary>
    /// 모델 하나의 SpringBone 상태. 바깥 배열은 줄, 안쪽 배열은 그 줄의 본 순서다. 쓸 수 없는 줄은 안쪽 배열이 null이다.
    /// </summary>
    public class SpringBoneViewContext
    {
        // 본 끝의 지금 위치 (월드, m). 첫 칸은 뿌리라 계산하지 않는다
        public Vector3[][] currentPositions;
        // 한 번 전 계산의 본 끝 위치 (월드, m)
        public Vector3[][] previousPositions;
        // 쉬는 자세에서 앞 본으로부터 이 본으로 향하는 방향 (월드, 길이 1). 프레임마다 다시 잰다. 첫 칸은 쓰지 않는다
        public Vector3[][] restDirections;
        // 쉬는 자세에서 앞 본과 이 본 사이의 거리 (m). 프레임마다 다시 잰다. 첫 칸은 쓰지 않는다
        public float[][] restLengths;
        // 지난 프레임 끝의 쉬는 방향 (월드, 길이 1). 이번 프레임의 간격들이 지난 프레임과 이번 프레임 사이를 보간한다
        public Vector3[][] previousFrameRestDirections;
        // 줄마다 지난 프레임 끝의 뿌리 위치 (월드, m)
        public Vector3[] previousFrameRootPositions;
        // 몸 부위마다 지난 프레임 끝의 위치 (월드, m)
        public Vector3[] previousFrameColliderPositions;
        // 본의 쉬는 자세 로컬 회전. 처음 회전으로 시작하고, 애니메이션이 회전을 바꾸면 그 회전으로 바뀐다
        public Quaternion[][] restLocalRotations;
        // 지난 프레임에 흔들림을 넣은 뒤의 로컬 회전. 이 값과 다르면 애니메이션이 회전을 바꾼 것이다
        public Quaternion[][] writtenLocalRotations;
        // 부딪히는 몸 부위. 빈 칸은 뺐다
        public SpringBoneColliderView[] colliders;
        // 고정 간격으로 아직 계산하지 않은 시간 (초)
        public float remainingSeconds;
    }
}
