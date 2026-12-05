using System.Collections.Generic;
using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Definitions;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using QuietGrove.Presentation.ViewSystems;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 발이 발아래 땅 높이에 맞춰 오르내리고, 낮은 쪽 발에 맞춰 몸이 낮아지는지 확인한다.
    /// </summary>
    public class FootPlacementViewSystemTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();
        private EntityStorage _storage;
        private ViewContext _viewContext;
        private ModelView _model;
        private FootPlacementDefinition _definition;
        private FootPlacementViewContext _footPlacement;
        private TerrainLayerSingletonComponent _terrainLayer;
        private Vector3 _leftAnimatedFoot;
        private Vector3 _rightAnimatedFoot;
        private Vector3 _animatedHips;
        // 다른 테스트의 물체와 겹치지 않는 자리. 모델의 발밑이다
        private static readonly Vector3 ORIGIN = new Vector3(3000f, 500f, 3000f);
        private const int TERRAIN_LAYER = 31;
        private const float STEP_HEIGHT = 0.3f;
        // 높이 차이를 바로 따라가게 하는 속도와 프레임 길이
        private const float INSTANT_FOLLOW_SPEED = 1000f;
        private const float LONG_FRAME_SECONDS = 1f;
        private const float TOLERANCE = 0.001f;
        private const int LEFT = 0;
        private const int RIGHT = 1;
        private const float PLATE_THICKNESS = 0.05f;
        // 보폭 테스트에서 발을 골반에서 앞뒤로 벌리는 거리 (m)
        private const float STRIDE_HALF = 0.3f;

        /// <summary>
        /// 발밑이 ORIGIN인 두 다리 모델과, 땅에 서 있는 엔티티를 만든다. 발목은 발밑에서 0.1m 위에 있다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _terrainLayer = new TerrainLayerSingletonComponent { layers = 1 << TERRAIN_LAYER };
            _storage = new EntityStorage();
            _storage.CreateEntity(new EntityTemplate
            {
                walkableGroundSetting = new WalkableGroundSettingComponent { stepHeight = STEP_HEIGHT, maximumSlopeDegrees = 45f },
                fall = new FallComponent(),
                velocity = new VelocityComponent()
            });

            _definition = Track(ScriptableObject.CreateInstance<FootPlacementDefinition>());
            _definition.groundedAnkleHeight = 0.1f;
            _definition.tiltReleaseHeight = 0.05f;
            _definition.followSpeed = INSTANT_FOLLOW_SPEED;
            _definition.strideShrinkStartSlopeDegrees = 10f;
            _definition.strideShrinkFullSlopeDegrees = 35f;
            _definition.minimumStrideScale = 0.6f;

            GameObject modelObject = Track(new GameObject("Model"));
            modelObject.transform.position = ORIGIN;
            _model = modelObject.AddComponent<ModelView>();
            _model.footPlacementDefinition = _definition;
            _model.animator = modelObject.AddComponent<Animator>();
            Transform hips = new GameObject("Hips").transform;
            hips.SetParent(modelObject.transform, false);
            hips.localPosition = new Vector3(0f, 1f, 0f);
            _footPlacement = new FootPlacementViewContext
            {
                hips = hips,
                upperLegs = new Transform[2],
                lowerLegs = new Transform[2],
                feet = new Transform[2],
                footHeightOffsets = new float[2],
            };
            CreateLeg(LEFT, -0.1f);
            CreateLeg(RIGHT, 0.1f);

            _viewContext = new ViewContext();
            _viewContext.models.Add(0, _model);
            _viewContext.footPlacements.Add(0, _footPlacement);
            _leftAnimatedFoot = _footPlacement.feet[LEFT].position;
            _rightAnimatedFoot = _footPlacement.feet[RIGHT].position;
            _animatedHips = hips.position;
        }

        /// <summary>
        /// 만든 것을 모두 없앤다.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            foreach (Object createdObject in _createdObjects)
            {
                Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        /// <summary>
        /// 평평한 땅에서는 애니메이션 자세 그대로다.
        /// </summary>
        [Test]
        public void KeepsPoseOnFlatGround()
        {
            CreateGround(new Vector3(0f, 0f, 0f), new Vector3(4f, 1f, 4f));

            Render(LONG_FRAME_SECONDS);

            AssertNear(_footPlacement.feet[LEFT].position, _leftAnimatedFoot);
            AssertNear(_footPlacement.feet[RIGHT].position, _rightAnimatedFoot);
            AssertNear(_footPlacement.hips.position, _animatedHips);
        }

        /// <summary>
        /// 리뷰 지적 1: 애니메이터가 본을 다시 쓰지 않는 프레임(화면 밖 Cull Update Transforms)이 이어져도,
        /// 골반과 발은 땅 높이 차이만큼만 옮겨지고 프레임마다 쌓이지 않는다.
        /// </summary>
        [Test]
        public void DoesNotAccumulateWhenAnimatorSkipsPose()
        {
            CreateGround(new Vector3(-1f, -0.1f, 0f), new Vector3(2f, 1f, 4f));
            CreateGround(new Vector3(1f, 0f, 0f), new Vector3(2f, 1f, 4f));

            Render(LONG_FRAME_SECONDS);
            // 애니메이터가 자세를 다시 쓰지 않은 채 다음 프레임을 그린다
            Render(LONG_FRAME_SECONDS);

            Assert.That(
                _footPlacement.hips.position.y - _animatedHips.y,
                Is.EqualTo(-0.1f).Within(TOLERANCE),
                "애니메이터가 자세를 쓰지 않은 두 번째 프레임에 골반이 한 번 더 낮아졌다");
            Assert.That(
                _footPlacement.feet[LEFT].position.y - _leftAnimatedFoot.y,
                Is.EqualTo(-0.1f).Within(TOLERANCE),
                "애니메이터가 자세를 쓰지 않은 두 번째 프레임에 낮은 쪽 발이 한 번 더 내려갔다");
        }

        /// <summary>
        /// 한 발 아래 땅이 높으면 그 발만 높이 차이만큼 올라가고, 몸은 그대로다.
        /// </summary>
        [Test]
        public void RaisesFootOnHigherGround()
        {
            CreateGround(new Vector3(0f, 0f, 0f), new Vector3(4f, 1f, 4f));
            CreateGround(new Vector3(-0.3f, 0.1f, 0f), new Vector3(0.5f, 1f, 1f));

            Render(LONG_FRAME_SECONDS);

            AssertNear(_footPlacement.feet[LEFT].position, _leftAnimatedFoot + Vector3.up * 0.1f);
            AssertNear(_footPlacement.feet[RIGHT].position, _rightAnimatedFoot);
            AssertNear(_footPlacement.hips.position, _animatedHips);
        }

        /// <summary>
        /// 한 발 아래 땅이 낮으면 그 발이 내려가고, 몸도 그만큼 낮아진다. 다른 발은 원래 높이에 남는다.
        /// </summary>
        [Test]
        public void LowersFootAndHipsOnLowerGround()
        {
            CreateGround(new Vector3(-1f, -0.1f, 0f), new Vector3(2f, 1f, 4f));
            CreateGround(new Vector3(1f, 0f, 0f), new Vector3(2f, 1f, 4f));

            Render(LONG_FRAME_SECONDS);

            AssertNear(_footPlacement.feet[LEFT].position, _leftAnimatedFoot + Vector3.down * 0.1f);
            AssertNear(_footPlacement.feet[RIGHT].position, _rightAnimatedFoot);
            AssertNear(_footPlacement.hips.position, _animatedHips + Vector3.down * 0.1f);
        }

        /// <summary>
        /// 턱 높이보다 높은 차이는 턱 높이까지만 따라간다.
        /// </summary>
        [Test]
        public void IgnoresGroundBeyondStepHeight()
        {
            CreateGround(new Vector3(0f, 0f, 0f), new Vector3(4f, 1f, 4f));
            CreateGround(new Vector3(-0.3f, STEP_HEIGHT + 0.2f, 0f), new Vector3(0.5f, 1f, 1f));

            Render(LONG_FRAME_SECONDS);

            Assert.That(_footPlacement.feet[LEFT].position.y - _leftAnimatedFoot.y, Is.LessThanOrEqualTo(STEP_HEIGHT + TOLERANCE));
        }

        /// <summary>
        /// 걸을 수 없는 가파른 면 위의 발은 맞추지 않는다.
        /// </summary>
        [Test]
        public void IgnoresSteepGround()
        {
            CreateGround(new Vector3(0f, 0f, 0f), new Vector3(4f, 1f, 4f));
            CreateTiltedPlate(new Vector3(-0.1f, 0.1f, 0f), 60f);

            Render(LONG_FRAME_SECONDS);

            AssertNear(_footPlacement.feet[LEFT].position, _leftAnimatedFoot);
        }

        /// <summary>
        /// 떨어지는 중에는 발을 맞추지 않는다.
        /// </summary>
        [Test]
        public void KeepsPoseWhileFalling()
        {
            CreateGround(new Vector3(0f, 0f, 0f), new Vector3(4f, 1f, 4f));
            CreateGround(new Vector3(-0.3f, 0.1f, 0f), new Vector3(0.5f, 1f, 1f));
            _storage.falls.values[0].speed = 5f;

            Render(LONG_FRAME_SECONDS);

            AssertNear(_footPlacement.feet[LEFT].position, _leftAnimatedFoot);
        }

        /// <summary>
        /// 짧은 프레임에는 높이 차이의 일부만 따라가 튀지 않는다.
        /// </summary>
        [Test]
        public void FollowsHeightGradually()
        {
            _definition.followSpeed = 10f;
            CreateGround(new Vector3(0f, 0f, 0f), new Vector3(4f, 1f, 4f));
            CreateGround(new Vector3(-0.3f, 0.1f, 0f), new Vector3(0.5f, 1f, 1f));

            Render(1f / 60f);

            float raised = _footPlacement.feet[LEFT].position.y - _leftAnimatedFoot.y;
            Assert.That(raised, Is.GreaterThan(0.005f));
            Assert.That(raised, Is.LessThan(0.095f));
        }

        /// <summary>
        /// 땅에 디딘 발은 발바닥을 경사면에 맞춰 기울인다.
        /// </summary>
        [Test]
        public void TiltsGroundedFootToSlope()
        {
            CreateTiltedPlate(new Vector3(-0.1f, 0f, 0f), 20f);

            Render(LONG_FRAME_SECONDS);

            Vector3 normal = Quaternion.Euler(0f, 0f, 20f) * Vector3.up;
            Assert.That(Vector3.Angle(_footPlacement.feet[LEFT].up, normal), Is.LessThan(0.1f));
        }

        /// <summary>
        /// 디딘 높이보다 기울이기를 푸는 높이 이상 들린 발은 기울이지 않는다.
        /// </summary>
        [Test]
        public void KeepsLiftedFootRotation()
        {
            CreateTiltedPlate(new Vector3(-0.1f, 0f, 0f), 20f);
            _footPlacement.feet[LEFT].position += Vector3.up * 0.1f;
            Quaternion liftedRotation = _footPlacement.feet[LEFT].rotation;

            Render(LONG_FRAME_SECONDS);

            Assert.That(Quaternion.Angle(_footPlacement.feet[LEFT].rotation, liftedRotation), Is.LessThan(0.1f));
        }

        /// <summary>
        /// 설정이 비어 있는 모델은 발을 맞추지 않는다.
        /// </summary>
        [Test]
        public void SkipsModelWithoutDefinition()
        {
            _model.footPlacementDefinition = null;
            CreateGround(new Vector3(0f, 0f, 0f), new Vector3(4f, 1f, 4f));
            CreateGround(new Vector3(-0.3f, 0.1f, 0f), new Vector3(0.5f, 1f, 1f));

            Render(LONG_FRAME_SECONDS);

            AssertNear(_footPlacement.feet[LEFT].position, _leftAnimatedFoot);
        }

        /// <summary>
        /// 바라보는 방향으로 가파른 오르막에서는 앞뒤 발 간격을 가장 작은 보폭 비율만큼 좁힌다.
        /// </summary>
        [Test]
        public void ShortensStrideOnSteepUphill()
        {
            SpreadStride(STRIDE_HALF);
            CreateSlope(Quaternion.Euler(-35f, 0f, 0f));

            Render(LONG_FRAME_SECONDS);

            AssertForwardOffsets(STRIDE_HALF * 0.6f);
        }

        /// <summary>
        /// 바라보는 방향으로 가파른 내리막에서도 앞뒤 발 간격을 좁힌다.
        /// </summary>
        [Test]
        public void ShortensStrideOnSteepDownhill()
        {
            SpreadStride(STRIDE_HALF);
            CreateSlope(Quaternion.Euler(35f, 0f, 0f));

            Render(LONG_FRAME_SECONDS);

            AssertForwardOffsets(STRIDE_HALF * 0.6f);
        }

        /// <summary>
        /// 줄이기 시작하는 경사보다 완만하면 앞뒤 발 간격이 그대로다.
        /// </summary>
        [Test]
        public void KeepsStrideOnGentleSlope()
        {
            SpreadStride(STRIDE_HALF);
            CreateSlope(Quaternion.Euler(-8f, 0f, 0f));

            Render(LONG_FRAME_SECONDS);

            AssertForwardOffsets(STRIDE_HALF);
        }

        /// <summary>
        /// 옆으로 기운 경사는 바라보는 방향의 경사가 아니라서 앞뒤 발 간격이 그대로다.
        /// </summary>
        [Test]
        public void KeepsStrideOnSlopeAcrossFacing()
        {
            SpreadStride(STRIDE_HALF);
            CreateSlope(Quaternion.Euler(0f, 0f, 35f));

            Render(LONG_FRAME_SECONDS);

            AssertForwardOffsets(STRIDE_HALF);
        }

        /// <summary>
        /// 좁힌 보폭으로 같은 속도를 내도록, 움직이는 중에는 애니메이션을 보폭 비율로 나눈 만큼 빠르게 재생한다.
        /// </summary>
        [Test]
        public void SpeedsUpAnimationWhileMovingOnSteepSlope()
        {
            CreateSlope(Quaternion.Euler(-35f, 0f, 0f));
            _storage.velocities.values[0].value = new Vector3(0f, 0f, 1f);

            Render(LONG_FRAME_SECONDS);

            Assert.That(_model.animator.speed, Is.EqualTo(1f / 0.6f).Within(TOLERANCE));
        }

        /// <summary>
        /// 멈춰 있으면 가파른 경사에서도 애니메이션을 원래 빠르기로 재생한다.
        /// </summary>
        [Test]
        public void KeepsAnimationSpeedWhileStandingOnSteepSlope()
        {
            CreateSlope(Quaternion.Euler(-35f, 0f, 0f));
            _model.animator.speed = 2f;

            Render(LONG_FRAME_SECONDS);

            Assert.That(_model.animator.speed, Is.EqualTo(1f).Within(TOLERANCE));
        }

        // 왼발을 앞(+Z)으로, 오른발을 뒤로 halfStride만큼 옮겨 애니메이션 자세로 적어 둔다
        private void SpreadStride(float halfStride)
        {
            _footPlacement.feet[LEFT].position += Vector3.forward * halfStride;
            _footPlacement.feet[RIGHT].position += Vector3.back * halfStride;
            _leftAnimatedFoot = _footPlacement.feet[LEFT].position;
            _rightAnimatedFoot = _footPlacement.feet[RIGHT].position;
        }

        // 골반에서 앞(+Z)으로 왼발이 expected만큼, 오른발이 -expected만큼 떨어져 있는지 확인한다
        private void AssertForwardOffsets(float expected)
        {
            float hipsZ = _footPlacement.hips.position.z;
            Assert.That(_footPlacement.feet[LEFT].position.z - hipsZ, Is.EqualTo(expected).Within(TOLERANCE), "왼발의 앞뒤 거리가 다르다");
            Assert.That(_footPlacement.feet[RIGHT].position.z - hipsZ, Is.EqualTo(-expected).Within(TOLERANCE), "오른발의 앞뒤 거리가 다르다");
        }

        // 윗면이 ORIGIN을 지나고 rotation만큼 기운 넓은 경사면을 만든다
        private void CreateSlope(Quaternion rotation)
        {
            GameObject slope = Track(new GameObject("FootPlacementViewSystemTests Slope"));
            slope.layer = TERRAIN_LAYER;
            slope.transform.SetPositionAndRotation(ORIGIN - rotation * Vector3.up * 0.5f, rotation);
            slope.AddComponent<BoxCollider>().size = new Vector3(4f, 1f, 4f);
        }

        // 골반 아래에 허벅지 (sideOffset, 0.9), 무릎 (sideOffset, 0.5, 0.05), 발목 (sideOffset, 0.1)인 다리를 만든다. 무릎은 앞(+Z)으로 조금 굽었다
        private void CreateLeg(int side, float sideOffset)
        {
            Transform upperLeg = new GameObject("UpperLeg").transform;
            upperLeg.SetParent(_footPlacement.hips, false);
            upperLeg.localPosition = new Vector3(sideOffset, -0.1f, 0f);
            Transform lowerLeg = new GameObject("LowerLeg").transform;
            lowerLeg.SetParent(upperLeg, false);
            lowerLeg.localPosition = new Vector3(0f, -0.4f, 0.05f);
            Transform foot = new GameObject("Foot").transform;
            foot.SetParent(lowerLeg, false);
            foot.localPosition = new Vector3(0f, -0.4f, -0.05f);
            _footPlacement.upperLegs[side] = upperLeg;
            _footPlacement.lowerLegs[side] = lowerLeg;
            _footPlacement.feet[side] = foot;
        }

        // 윗면이 ORIGIN + topCenter 높이인 상자를 만든다
        private void CreateGround(Vector3 topCenter, Vector3 size)
        {
            GameObject ground = Track(new GameObject("FootPlacementViewSystemTests Ground"));
            ground.layer = TERRAIN_LAYER;
            ground.transform.position = ORIGIN + topCenter + Vector3.down * (size.y * 0.5f);
            ground.AddComponent<BoxCollider>().size = size;
        }

        // 윗면 가운데가 ORIGIN + topCenter이고, Z축으로 기운 얇은 판을 만든다. 왼발 아래만 덮는다
        private void CreateTiltedPlate(Vector3 topCenter, float slopeDegrees)
        {
            GameObject plate = Track(new GameObject("FootPlacementViewSystemTests Plate"));
            plate.layer = TERRAIN_LAYER;
            Quaternion rotation = Quaternion.Euler(0f, 0f, slopeDegrees);
            plate.transform.SetPositionAndRotation(ORIGIN + topCenter - rotation * Vector3.up * (PLATE_THICKNESS * 0.5f), rotation);
            plate.AddComponent<BoxCollider>().size = new Vector3(0.15f, PLATE_THICKNESS, 0.6f);
        }

        private void Render(float deltaTime)
        {
            Physics.SyncTransforms();
            FootPlacementViewSystem.Render(_storage.velocities, _storage.falls, _storage.walkableGroundSettings, in _terrainLayer, deltaTime, _viewContext);
        }

        private T Track<T>(T createdObject) where T : Object
        {
            _createdObjects.Add(createdObject);
            return createdObject;
        }

        private static void AssertNear(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(TOLERANCE), $"{actual}이 {expected}와 다르다");
        }
    }
}
