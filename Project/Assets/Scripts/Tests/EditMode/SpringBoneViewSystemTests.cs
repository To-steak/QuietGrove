using NUnit.Framework;
using QuietGrove.Definitions;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using QuietGrove.Presentation.ViewSystems;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// SpringBone 줄이 쉬는 자세, 중력, 몸 부위, 모델 크기, 프레임 길이에 맞게 흔들리는지 확인한다.
    /// </summary>
    public class SpringBoneViewSystemTests
    {
        private ViewContext _viewContext;
        private ModelView _model;
        private SpringBoneDefinition _definition;
        private Transform[] _bones;
        private const int BONE_COUNT = 3;
        private const float SEGMENT_LENGTH = 0.1f;
        private const float FRAME_SECONDS = 1f / 60f;
        private const int SETTLE_FRAMES = 600;
        private const float TOLERANCE = 0.001f;
        // 달릴 때의 빠르기 (m/s)
        private const float RUN_SPEED = 6f;

        /// <summary>
        /// 모델 아래에 x축으로 뻗은 본 3개짜리 줄을 만든다. 중력은 0으로 시작한다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _viewContext = new ViewContext();
            _definition = ScriptableObject.CreateInstance<SpringBoneDefinition>();
            _definition.gravity = 0f;
            GameObject modelObject = new GameObject("Model");
            _model = modelObject.AddComponent<ModelView>();
            _bones = new Transform[BONE_COUNT];
            Transform parent = modelObject.transform;
            for (int boneIndex = 0; boneIndex < BONE_COUNT; boneIndex++)
            {
                Transform bone = new GameObject($"Bone{boneIndex}").transform;
                bone.SetParent(parent, false);
                bone.localPosition = boneIndex == 0 ? new Vector3(0f, 1f, 0f) : new Vector3(SEGMENT_LENGTH, 0f, 0f);
                _bones[boneIndex] = bone;
                parent = bone;
            }

            SpringBoneChainView chain = _bones[0].gameObject.AddComponent<SpringBoneChainView>();
            chain.bones = _bones;
            chain.definition = _definition;
            _model.springBoneChains = new[] { chain };
            _viewContext.models.Add(0, _model);
        }

        /// <summary>
        /// 만든 오브젝트를 없앤다.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_model.gameObject);
            Object.DestroyImmediate(_definition);
        }

        /// <summary>
        /// 중력이 없고 움직이지 않으면 쉬는 자세 그대로 있다.
        /// </summary>
        [Test]
        public void StaysAtRestWithoutForce()
        {
            Vector3 restTip = GetTip();

            Render(SETTLE_FRAMES, FRAME_SECONDS);

            Assert.That(Vector3.Distance(GetTip(), restTip), Is.LessThan(TOLERANCE));
        }

        /// <summary>
        /// 중력이 있으면 끝이 아래로 처진다.
        /// </summary>
        [Test]
        public void SagsUnderGravity()
        {
            _definition.gravity = 5f;
            float restHeight = GetTip().y;

            Render(SETTLE_FRAMES, FRAME_SECONDS);

            Assert.That(GetTip().y, Is.LessThan(restHeight - 0.01f));
        }

        /// <summary>
        /// 뿌리가 갑자기 옮겨지면 끝이 늦게 따라온다.
        /// </summary>
        [Test]
        public void TipLagsBehindWhenRootMoves()
        {
            Render(1, FRAME_SECONDS);
            _model.transform.position += new Vector3(0f, 0f, 1f);

            // 보여 주는 자세는 한 간격 전과 지금 사이를 보간하므로, 옮긴 뒤 두 번째 간격부터 늦음이 보인다
            Render(2, FRAME_SECONDS);

            Assert.That(GetTip().z - _bones[0].position.z, Is.LessThan(-0.01f));
        }

        /// <summary>
        /// 같은 속도로 계속 움직이면 끌림이 그 움직임을 깎지 않아, 끝이 뒤로 젖혀지지 않는다.
        /// </summary>
        [Test]
        public void DoesNotTrailWhileMovingAtConstantSpeed()
        {
            Vector3 restOffset = GetTip() - _bones[0].position;

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
            {
                _model.transform.position += new Vector3(0f, 0f, RUN_SPEED * FRAME_SECONDS);
                Render(1, FRAME_SECONDS);
            }

            Vector3 offset = GetTip() - _bones[0].position;
            Assert.That(Vector3.Distance(offset, restOffset), Is.LessThan(0.01f));
        }

        /// <summary>
        /// 한 프레임에 계산 간격이 두 번 도는 30fps에서도, 같은 속도로 계속 움직이면 끝이 뒤로 젖혀지지 않는다.
        /// </summary>
        [Test]
        public void DoesNotTrailWhileMovingAtLowFrameRate()
        {
            const float LOW_FRAME_SECONDS = 1f / 30f;
            Vector3 restOffset = GetTip() - _bones[0].position;

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
            {
                _model.transform.position += new Vector3(0f, 0f, RUN_SPEED * LOW_FRAME_SECONDS);
                Render(1, LOW_FRAME_SECONDS);
            }

            float deviation = Vector3.Distance(GetTip() - _bones[0].position, restOffset);
            Assert.That(deviation, Is.LessThan(0.01f), $"30fps로 {RUN_SPEED}m/s 등속 이동 중 끝이 쉬는 자리에서 {deviation:F3}m 벗어났다");
        }

        /// <summary>
        /// 시간이 흐르지 않은 프레임에서도 본이 망가지지 않고 그대로 있다.
        /// </summary>
        [Test]
        public void KeepsPoseWhenNoTimePasses()
        {
            _definition.gravity = 5f;
            Render(30, FRAME_SECONDS);
            Vector3 tip = GetTip();

            Render(10, 0f);

            Assert.That(float.IsNaN(GetTip().x), Is.False);
            Assert.That(Vector3.Distance(GetTip(), tip), Is.LessThan(TOLERANCE));
        }

        /// <summary>
        /// 같은 시간이 흐르면 프레임이 길든 짧든 끝이 거의 같은 곳에 있다.
        /// </summary>
        [Test]
        public void MovesTheSameRegardlessOfFrameLength()
        {
            Vector3 slowTip = GetTipAfterRootMove(1f / 30f, 15);
            TearDown();
            SetUp();

            Vector3 fastTip = GetTipAfterRootMove(1f / 120f, 60);

            Assert.That(Vector3.Distance(slowTip, fastTip), Is.LessThan(0.01f));
        }

        /// <summary>
        /// 끝이 몸 부위의 구 안으로 들어가지 않는다.
        /// </summary>
        [Test]
        public void TipStaysOutsideCollider()
        {
            _definition.gravity = 5f;
            _definition.radius = 0f;
            GameObject colliderObject = new GameObject("Collider");
            colliderObject.transform.SetParent(_model.transform, false);
            colliderObject.transform.position = _bones[BONE_COUNT - 1].position + new Vector3(0f, -0.05f, 0f);
            SpringBoneColliderView collider = colliderObject.AddComponent<SpringBoneColliderView>();
            collider.radius = 0.05f;
            _model.springBoneColliders = new[] { collider };

            Render(SETTLE_FRAMES, FRAME_SECONDS);

            float distance = Vector3.Distance(GetTip(), colliderObject.transform.position);
            Assert.That(distance, Is.GreaterThanOrEqualTo(collider.radius - TOLERANCE));
        }

        /// <summary>
        /// 모델이 2배 크면 처지는 거리도 2배라, 모양은 크기 1일 때와 같다.
        /// </summary>
        [Test]
        public void SagScalesWithModelSize()
        {
            _definition.gravity = 5f;
            float smallSag = GetSettledSag();
            TearDown();
            SetUp();
            _definition.gravity = 5f;
            _model.transform.localScale = Vector3.one * 2f;

            float largeSag = GetSettledSag();

            Assert.That(largeSag, Is.EqualTo(smallSag * 2f).Within(smallSag * 0.05f));
        }

        /// <summary>
        /// 애니메이션처럼 밖에서 본의 회전을 바꾸면, 그 회전이 새 쉬는 자세가 된다.
        /// </summary>
        [Test]
        public void FollowsRotationSetByAnimation()
        {
            Render(1, FRAME_SECONDS);
            Quaternion animated = Quaternion.Euler(0f, 90f, 0f);

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
            {
                _bones[0].localRotation = animated;
                Render(1, FRAME_SECONDS);
            }

            Vector3 expectedTip = _bones[0].position + animated * new Vector3(SEGMENT_LENGTH * 2f, 0f, 0f);
            Assert.That(Vector3.Distance(GetTip(), expectedTip), Is.LessThan(TOLERANCE));
        }

        /// <summary>
        /// 밖에서 회전을 바꾸지 않는 본은 처음 회전을 쉬는 자세로 삼아, 지난 프레임의 흔들림이 쌓이지 않는다.
        /// </summary>
        [Test]
        public void ReturnsToInitialRotationWhenNotAnimated()
        {
            Vector3 restTip = GetTip();
            Render(1, FRAME_SECONDS);
            _model.transform.position += new Vector3(0f, 0f, 1f);
            Render(5, FRAME_SECONDS);

            Render(SETTLE_FRAMES, FRAME_SECONDS);

            Assert.That(Vector3.Distance(GetTip(), restTip + new Vector3(0f, 0f, 1f)), Is.LessThan(TOLERANCE));
        }

        /// <summary>
        /// 되돌리는 힘의 곡선이 끝으로 갈수록 작으면, 곡선이 없을 때보다 끝이 더 처진다.
        /// </summary>
        [Test]
        public void SagsMoreWhenStiffnessChainCurveFallsTowardTip()
        {
            _definition.gravity = 5f;
            float uniformSag = GetSettledSag();
            TearDown();
            SetUp();
            _definition.gravity = 5f;
            _definition.stiffnessChainCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.25f);

            float curvedSag = GetSettledSag();

            Assert.That(curvedSag, Is.GreaterThan(uniformSag * 1.2f), $"곡선이 없을 때 {uniformSag:F4}m, 끝으로 갈수록 작은 곡선일 때 {curvedSag:F4}m 처졌다");
        }

        /// <summary>
        /// 끌림의 곡선이 0이면 끌림이 커도 흔들림이 줄지 않아, 곡선이 없을 때보다 오래 흔들린다.
        /// </summary>
        [Test]
        public void KeepsSwingingWhenDragChainCurveIsZero()
        {
            _definition.drag = 20f;
            float uniformSwing = GetSwingAfterRootMove();
            TearDown();
            SetUp();
            _definition.drag = 20f;
            _definition.dragChainCurve = AnimationCurve.Constant(0f, 1f, 0f);

            float curvedSwing = GetSwingAfterRootMove();

            Assert.That(curvedSwing, Is.GreaterThan(uniformSwing * 2f), $"곡선이 없을 때 {uniformSwing:F4}m, 곡선이 0일 때 {curvedSwing:F4}m 흔들렸다");
        }

        /// <summary>
        /// 반지름의 곡선이 0.5면, 끝이 몸 부위에서 반지름의 절반만큼만 떨어진다.
        /// </summary>
        [Test]
        public void TipKeepsCurvedRadiusFromCollider()
        {
            _definition.gravity = 5f;
            _definition.radius = 0.04f;
            _definition.radiusChainCurve = AnimationCurve.Constant(0f, 1f, 0.5f);
            GameObject colliderObject = new GameObject("Collider");
            colliderObject.transform.SetParent(_model.transform, false);
            colliderObject.transform.position = _bones[BONE_COUNT - 1].position + new Vector3(0f, -0.05f, 0f);
            SpringBoneColliderView collider = colliderObject.AddComponent<SpringBoneColliderView>();
            collider.radius = 0.05f;
            _model.springBoneColliders = new[] { collider };

            Render(SETTLE_FRAMES, FRAME_SECONDS);

            float distance = Vector3.Distance(GetTip(), colliderObject.transform.position);
            Assert.That(distance, Is.EqualTo(collider.radius + 0.02f).Within(0.002f));
        }

        /// <summary>
        /// 중력이 세게 당겨도 본마다 쉬는 방향에서 최대 각도보다 더 벗어나지 않는다.
        /// </summary>
        [Test]
        public void SwingsNoMoreThanMaxSwingAngle()
        {
            _definition.gravity = 50f;
            _definition.maxSwingAngle = 20f;

            Render(SETTLE_FRAMES, FRAME_SECONDS);

            Assert.That(GetLargestSwingAngle(), Is.LessThanOrEqualTo(20f + 0.5f));
            Assert.That(GetLargestSwingAngle(), Is.GreaterThan(15f), "중력이 세서 최대 각도 가까이 처져야 한다");
        }

        /// <summary>
        /// 최대 각도의 곡선이 0.5면, 최대 각도의 절반까지만 벗어난다.
        /// </summary>
        [Test]
        public void SwingsNoMoreThanCurvedMaxSwingAngle()
        {
            _definition.gravity = 50f;
            _definition.maxSwingAngle = 40f;
            _definition.maxSwingAngleChainCurve = AnimationCurve.Constant(0f, 1f, 0.5f);

            Render(SETTLE_FRAMES, FRAME_SECONDS);

            Assert.That(GetLargestSwingAngle(), Is.LessThanOrEqualTo(20f + 0.5f));
        }

        /// <summary>
        /// 끝 바로 아래를 지나는 캡슐은 중심이 멀어도 끝을 막는다.
        /// </summary>
        [Test]
        public void TipStaysOutsideCapsule()
        {
            _definition.radius = 0f;
            // 로컬 Y축이 세상 Z축을 향하게 눕힌다. 축은 z = -0.05부터 0.35까지라 끝(z = 0) 0.03m 아래를 지나지만, 중심은 끝에서 0.15m 떨어져 있다
            SpringBoneColliderView collider = AddCollider(new Vector3(0.2f, 0.97f, 0.15f), Quaternion.Euler(90f, 0f, 0f), 0.05f);
            collider.length = 0.4f;

            Render(SETTLE_FRAMES, FRAME_SECONDS);

            float distance = GetDistanceToCapsuleAxis(GetTip(), collider);
            Assert.That(distance, Is.GreaterThanOrEqualTo(collider.radius - TOLERANCE), $"끝이 캡슐 축에서 {distance:F4}m 떨어져 반지름 {collider.radius}m 안으로 들어왔다");
        }

        /// <summary>
        /// 두 끝의 반지름이 다른 캡슐은, 축의 가운데에서 두 반지름의 중간만큼 끝을 밀어낸다.
        /// </summary>
        [Test]
        public void TipKeepsBlendedRadiusFromTaperedCapsule()
        {
            _definition.radius = 0f;
            // 축은 z = -0.2부터 0.2까지라 끝(z = 0)이 축의 가운데에서 0.03m 위에 온다. 반지름은 -Y(z = -0.2) 쪽 0.01, +Y(z = 0.2) 쪽 0.09다
            SpringBoneColliderView collider = AddCollider(new Vector3(0.2f, 0.97f, 0f), Quaternion.Euler(90f, 0f, 0f), 0.01f);
            collider.length = 0.4f;
            collider.endRadius = 0.09f;

            Render(SETTLE_FRAMES, FRAME_SECONDS);

            Assert.That(GetDistanceToCapsuleAxis(GetTip(), collider), Is.EqualTo(0.05f).Within(0.003f));
        }

        /// <summary>
        /// inert가 1이면 모델이 갑자기 옮겨져도 끝이 함께 옮겨져 늦게 따라오지 않는다.
        /// </summary>
        [Test]
        public void TipDoesNotLagWhenInertIsOne()
        {
            _definition.inert = 1f;
            Vector3 restOffset = GetTip() - _bones[0].position;
            Render(1, FRAME_SECONDS);
            _model.transform.position += new Vector3(0f, 0f, 1f);

            Render(3, FRAME_SECONDS);

            float deviation = Vector3.Distance(GetTip() - _bones[0].position, restOffset);
            Assert.That(deviation, Is.LessThan(TOLERANCE), $"모델을 옮긴 뒤 끝이 쉬는 자리에서 {deviation:F4}m 벗어났다");
        }

        /// <summary>
        /// inert가 1이면 달리다 멈춰도 끝이 앞으로 쏠리지 않는다.
        /// </summary>
        [Test]
        public void TipDoesNotSwingForwardOnStopWhenInertIsOne()
        {
            _definition.inert = 1f;
            Vector3 restOffset = GetTip() - _bones[0].position;
            for (int frame = 0; frame < 30; frame++)
            {
                _model.transform.position += new Vector3(0f, 0f, RUN_SPEED * FRAME_SECONDS);
                Render(1, FRAME_SECONDS);
            }

            Render(5, FRAME_SECONDS);

            float deviation = Vector3.Distance(GetTip() - _bones[0].position, restOffset);
            Assert.That(deviation, Is.LessThan(TOLERANCE), $"멈춘 뒤 끝이 쉬는 자리에서 {deviation:F4}m 벗어났다");
        }

        /// <summary>
        /// inert의 곡선이 0이면 inert가 1이어도 끝이 늦게 따라온다.
        /// </summary>
        [Test]
        public void TipLagsWhenInertChainCurveIsZero()
        {
            _definition.inert = 1f;
            _definition.inertChainCurve = AnimationCurve.Constant(0f, 1f, 0f);
            Render(1, FRAME_SECONDS);
            _model.transform.position += new Vector3(0f, 0f, 1f);

            Render(2, FRAME_SECONDS);

            Assert.That(GetTip().z - _bones[0].position.z, Is.LessThan(-0.01f));
        }

        /// <summary>
        /// 쉬는 자세의 중력을 빼면, 처음 자세 그대로 있을 때는 중력이 세도 처지지 않는다.
        /// </summary>
        [Test]
        public void DoesNotSagWhenRestPoseGravityIsCanceled()
        {
            _definition.gravity = 5f;
            _definition.isRestPoseGravityCanceled = true;
            Vector3 restTip = GetTip();

            Render(SETTLE_FRAMES, FRAME_SECONDS);

            float deviation = Vector3.Distance(GetTip(), restTip);
            Assert.That(deviation, Is.LessThan(TOLERANCE), $"끝이 쉬는 자리에서 {deviation:F4}m 처졌다");
        }

        /// <summary>
        /// 쉬는 자세의 중력을 빼도, 뿌리가 처음 자세에서 기울어지면 그만큼 처진다.
        /// </summary>
        [Test]
        public void SagsWhenRootTiltsWithRestPoseGravityCanceled()
        {
            _definition.gravity = 5f;
            _definition.isRestPoseGravityCanceled = true;
            Render(1, FRAME_SECONDS);
            // x축으로 90° 돌리면 줄은 그대로 x축으로 누워 있고, 처음 자세의 아래쪽은 옆을 향해 중력이 모두 걸린다
            _model.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            Render(SETTLE_FRAMES, FRAME_SECONDS);

            Assert.That(GetTip().y, Is.LessThan(_bones[0].position.y - 0.01f));
        }

        private SpringBoneColliderView AddCollider(Vector3 position, Quaternion rotation, float radius)
        {
            GameObject colliderObject = new GameObject("Collider");
            colliderObject.transform.SetParent(_model.transform, false);
            colliderObject.transform.SetPositionAndRotation(position, rotation);
            SpringBoneColliderView collider = colliderObject.AddComponent<SpringBoneColliderView>();
            collider.radius = radius;
            _model.springBoneColliders = new[] { collider };
            return collider;
        }

        // 점에서 캡슐 축(선분)까지의 거리 (m). 모델 크기는 1이다
        private static float GetDistanceToCapsuleAxis(Vector3 point, SpringBoneColliderView collider)
        {
            Vector3 halfAxis = collider.transform.up * (collider.length * 0.5f);
            Vector3 start = collider.transform.position - halfAxis;
            Vector3 axis = halfAxis * 2f;
            float axisProgress = Mathf.Clamp01(Vector3.Dot(point - start, axis) / axis.sqrMagnitude);
            return Vector3.Distance(point, start + axis * axisProgress);
        }

        // 본마다 쉬는 방향(+x)과 지금 방향이 이루는 각도 중 가장 큰 값 (도)
        private float GetLargestSwingAngle()
        {
            float largestAngle = 0f;
            for (int boneIndex = 1; boneIndex < BONE_COUNT; boneIndex++)
            {
                Vector3 direction = _bones[boneIndex].position - _bones[boneIndex - 1].position;
                largestAngle = Mathf.Max(largestAngle, Vector3.Angle(Vector3.right, direction));
            }

            return largestAngle;
        }

        // 뿌리를 한 번 옮긴 뒤 0.5초부터 1.5초 사이에 끝이 쉬는 자리에서 가장 멀리 벗어난 거리
        private float GetSwingAfterRootMove()
        {
            Vector3 restOffset = GetTip() - _bones[0].position;
            Render(1, FRAME_SECONDS);
            _model.transform.position += new Vector3(0f, 0f, 0.1f);
            Render(30, FRAME_SECONDS);
            float largestDeviation = 0f;
            for (int frame = 0; frame < 60; frame++)
            {
                Render(1, FRAME_SECONDS);
                largestDeviation = Mathf.Max(largestDeviation, Vector3.Distance(GetTip() - _bones[0].position, restOffset));
            }

            return largestDeviation;
        }

        // 0.2초 동안 달리다 멈춘 뒤, frameCount 프레임이 지난 끝의 자리. 한 프레임에 순간이동하면 프레임 길이마다 다른 움직임이라 같은 속도로 옮긴다
        private Vector3 GetTipAfterRootMove(float frameSeconds, int frameCount)
        {
            int moveFrames = Mathf.RoundToInt(0.2f / frameSeconds);
            Render(1, frameSeconds);
            for (int frame = 0; frame < frameCount; frame++)
            {
                if (frame < moveFrames)
                {
                    _model.transform.position += new Vector3(0f, 0f, RUN_SPEED * frameSeconds);
                }

                Render(1, frameSeconds);
            }

            return GetTip() - _bones[0].position;
        }

        private float GetSettledSag()
        {
            float restHeight = GetTip().y;
            Render(SETTLE_FRAMES, FRAME_SECONDS);
            return restHeight - GetTip().y;
        }

        private Vector3 GetTip()
        {
            return _bones[BONE_COUNT - 1].position;
        }

        private void Render(int frameCount, float deltaTime)
        {
            for (int frame = 0; frame < frameCount; frame++)
            {
                SpringBoneViewSystem.Render(deltaTime, _viewContext);
            }
        }
    }
}
