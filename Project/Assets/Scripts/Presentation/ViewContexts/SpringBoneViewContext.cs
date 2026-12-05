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
        // 이번 프레임에 본마다 쓰는 되돌리는 세기 (1/s²). ChainCurve를 곱한 값이고, 프레임마다 한 번 계산한다. 첫 칸은 쓰지 않는다
        public float[][] boneStiffnesses;
        // 이번 프레임에 본마다 한 간격 동안 남기는 흔들림 속도의 비율 (0~1). drag와 ChainCurve로 구한다. 첫 칸은 쓰지 않는다
        public float[][] boneDampings;
        // 이번 프레임에 본마다 쓰는 본 끝의 반지름 (m, 모델 크기를 곱한 값). 첫 칸은 쓰지 않는다
        public float[][] boneRadii;
        // 이번 프레임에 본마다 쓰는 최대 각도 (도). 첫 칸은 쓰지 않는다
        public float[][] boneMaxSwingAngles;
        // 이번 프레임에 본마다 쓰는 inert (0~1). 첫 칸은 쓰지 않는다
        public float[][] boneInerts;
        // 줄마다 이번 프레임의 중력 가속도 (월드, m/s²). 모델 크기와 쉬는 자세 중력 빼기를 반영했다
        public Vector3[] gravities;
        // 줄마다 처음 자세에서 뿌리 본이 본 아래쪽 (뿌리 본의 로컬, 길이 1). 쉬는 자세가 이미 받는 중력을 뺄 때 쓴다
        public Vector3[] restPoseLocalGravityDirections;
        // 줄마다 지난 프레임 끝의 뿌리 위치 (월드, m)
        public Vector3[] previousFrameRootPositions;
        // 몸 부위마다 지난 프레임 끝의 -Y 쪽 축 끝 위치 (월드, m). 구는 중심이다
        public Vector3[] previousFrameColliderStartPositions;
        // 몸 부위마다 지난 프레임 끝의 +Y 쪽 축 끝 위치 (월드, m). 구는 중심이다
        public Vector3[] previousFrameColliderEndPositions;
        // 본의 쉬는 자세 로컬 회전. 처음 회전으로 시작하고, 애니메이션이 회전을 바꾸면 그 회전으로 바뀐다
        public Quaternion[][] restLocalRotations;
        // 지난 프레임에 흔들림을 넣은 뒤의 로컬 회전. 이 값과 다르면 애니메이션이 회전을 바꾼 것이다
        public Quaternion[][] writtenLocalRotations;
        // 부딪히는 몸 부위. 빈 칸은 뺐다
        public SpringBoneColliderView[] colliders;
        // 지난 프레임 끝의 모델 위치 (월드, m)
        public Vector3 previousFrameModelPosition;
        // 마지막 계산 간격의 모델 위치 (월드, m). 프레임 사이를 보간한 값이다
        public Vector3 stepModelPosition;
        // 마지막 계산 간격에 모델이 옮겨진 거리 (월드, m). 그 간격에 본 끝을 함께 옮긴 몫을 흔들림 속도에서 빼는 데 쓴다
        public Vector3 previousStepModelMovement;
        // 고정 간격으로 아직 계산하지 않은 시간 (초)
        public float remainingSeconds;
    }
}
