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
        /// 프레임 길이가 1/60초 근처에서 조금씩 흔들려도, 같은 속도로 계속 움직이면 끝이 프레임마다 떨리지 않는다.
        /// </summary>
        [Test]
        public void DoesNotJitterWhileMovingWithUnevenFrames()
        {
            const float FRAME_WOBBLE_SECONDS = 0.0005f;
            Vector3 restOffset = GetTip() - _bones[0].position;
            float largestDeviation = 0f;

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
            {
                float frameSeconds = FRAME_SECONDS + (frame % 2 == 0 ? FRAME_WOBBLE_SECONDS : -FRAME_WOBBLE_SECONDS);
                _model.transform.position += new Vector3(0f, 0f, RUN_SPEED * frameSeconds);
                Render(1, frameSeconds);
                if (frame >= SETTLE_FRAMES / 2)
                {
                    largestDeviation = Mathf.Max(largestDeviation, Vector3.Distance(GetTip() - _bones[0].position, restOffset));
                }
            }

            Assert.That(largestDeviation, Is.LessThan(0.01f), $"프레임 길이가 ±{FRAME_WOBBLE_SECONDS}초 흔들리는 {RUN_SPEED}m/s 등속 이동 중 끝이 쉬는 자리에서 최대 {largestDeviation:F3}m 벗어났다");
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

        private Vector3 GetTipAfterRootMove(float frameSeconds, int frameCount)
        {
            Render(1, frameSeconds);
            _model.transform.position += new Vector3(0f, 0f, 1f);
            Render(frameCount, frameSeconds);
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
