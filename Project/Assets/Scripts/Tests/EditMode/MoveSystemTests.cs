using System.Collections.Generic;
using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Records;
using QuietGrove.Systems;
using QuietGrove.Utilities;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 지형을 따라 움직이고 장애물에 막히고 떨어지는지 확인한다. 떨어지는 동작은 MoveSystem과 FallSystem이 이어져 정해지므로 함께 돌린다.
    /// 열려 있는 씬의 콜라이더와 겹치지 않게, 먼 곳에 테스트용 레이어로 지형을 만든다.
    /// </summary>
    public class MoveSystemTests
    {
        private readonly List<GameObject> _terrainObjects = new List<GameObject>();
        private readonly List<LandingRecord> _landingRecords = new List<LandingRecord>();
        private EntityStorage _storage;
        private TerrainLayerSingletonComponent _terrainLayer;
        private static readonly Vector3 ORIGIN = new Vector3(1000f, 500f, 1000f);
        private const int TERRAIN_LAYER = 31;
        private const float SPEED = 5f;
        private const float RADIUS = 0.3f;
        private const float TOLERANCE = 0.01f;

        /// <summary>
        /// 원점에 선 엔티티 하나를 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _terrainLayer = new TerrainLayerSingletonComponent { layers = 1 << TERRAIN_LAYER };
            CreateEntity(true);
        }

        /// <summary>
        /// 만든 지형을 지운다.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            foreach (GameObject terrainObject in _terrainObjects)
            {
                Object.DestroyImmediate(terrainObject);
            }

            _terrainObjects.Clear();
        }

        /// <summary>
        /// 평지에서 한 틱에 속도만큼 움직인다.
        /// </summary>
        [Test]
        public void MovesByVelocityOnFlatGround()
        {
            CreateFloor();

            Tick(Vector3.right, 1);

            Assert.That(Offset().x, Is.EqualTo(SPEED * Time.fixedDeltaTime).Within(0.001f));
            Assert.That(Offset().y, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(_storage.positions.values[0].previous, Is.EqualTo(ORIGIN));
        }

        /// <summary>
        /// 보폭 비율이 있으면 한 틱에 속도에 그 비율을 곱한 만큼 움직인다.
        /// </summary>
        [Test]
        public void ScalesMoveByStrideScale()
        {
            CreateFloor();
            _storage = new EntityStorage();
            _storage.CreateEntity(new EntityTemplate
            {
                position = new PositionComponent { previous = ORIGIN, current = ORIGIN },
                velocity = new VelocityComponent(),
                bodyShapeSetting = new BodyShapeSettingComponent { radius = RADIUS, height = 1.5f },
                walkableGroundSetting = new WalkableGroundSettingComponent { stepHeight = 0.3f, maximumSlopeDegrees = 45f },
                strideScale = new StrideScaleComponent { value = 0.6f }
            });

            Tick(Vector3.right, 1);

            Assert.That(Offset().x, Is.EqualTo(SPEED * 0.6f * Time.fixedDeltaTime).Within(0.001f));
        }

        /// <summary>
        /// 멈추면 이전 위치와 지금 위치가 같아진다.
        /// </summary>
        [Test]
        public void PreviousCatchesUpWhenStopped()
        {
            CreateFloor();
            Tick(Vector3.right, 1);

            Tick(Vector3.zero, 1);

            Assert.That(_storage.positions.values[0].previous, Is.EqualTo(_storage.positions.values[0].current));
        }

        /// <summary>
        /// 벽 앞에서 멈춘다.
        /// </summary>
        [Test]
        public void StopsAtWall()
        {
            CreateFloor();
            CreateBox(new Vector3(3f, 1f, 0f), new Vector3(1f, 4f, 20f), Quaternion.identity);

            Tick(Vector3.right, 100);

            Assert.That(Offset().x, Is.InRange(2.1f, 2.5f - RADIUS + TOLERANCE));
        }

        /// <summary>
        /// 벽에 비스듬히 닿으면 벽을 따라 미끄러진다.
        /// </summary>
        [Test]
        public void SlidesAlongWall()
        {
            CreateFloor();
            CreateBox(new Vector3(3f, 1f, 0f), new Vector3(1f, 4f, 20f), Quaternion.identity);

            Tick(new Vector3(1f, 0f, 1f).normalized, 100);

            Assert.That(Offset().x, Is.LessThanOrEqualTo(2.5f - RADIUS + TOLERANCE));
            Assert.That(Offset().z, Is.GreaterThan(6f));
        }

        /// <summary>
        /// 두 벽이 만나는 모서리에 몰려도 벽을 뚫지 않는다.
        /// </summary>
        [Test]
        public void DoesNotPassThroughCorner()
        {
            CreateFloor();
            CreateBox(new Vector3(3f, 1f, 0f), new Vector3(1f, 4f, 20f), Quaternion.identity);
            CreateBox(new Vector3(0f, 1f, 3f), new Vector3(20f, 4f, 1f), Quaternion.identity);

            Tick(new Vector3(1f, 0f, 0.7f).normalized, 200);

            Assert.That(Offset().x, Is.InRange(2f, 2.5f - RADIUS + TOLERANCE));
            Assert.That(Offset().z, Is.InRange(2f, 2.5f - RADIUS + TOLERANCE));
        }

        /// <summary>
        /// 턱 높이보다 낮은 턱은 올라간다.
        /// </summary>
        [Test]
        public void ClimbsLowStep()
        {
            CreateFloor();
            CreateBox(new Vector3(6f, 0f, 0f), new Vector3(8f, 0.4f, 20f), Quaternion.identity);

            Tick(Vector3.right, 50);

            Assert.That(Offset().x, Is.GreaterThan(4f));
            Assert.That(Offset().y, Is.EqualTo(0.2f).Within(TOLERANCE));
        }

        /// <summary>
        /// 턱 높이보다 높은 턱에는 막힌다.
        /// </summary>
        [Test]
        public void StopsAtHighStep()
        {
            CreateFloor();
            CreateBox(new Vector3(6f, 0f, 0f), new Vector3(8f, 1f, 20f), Quaternion.identity);

            Tick(Vector3.right, 100);

            Assert.That(Offset().x, Is.InRange(1f, 2f));
            Assert.That(Offset().y, Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 완만한 경사는 수평 속도를 유지하며 올라간다.
        /// </summary>
        [Test]
        public void ClimbsGentleSlope()
        {
            CreateFloor();
            CreateRamp(30f);

            Tick(Vector3.right, 60);

            float expectedHeight = (Offset().x - 2f) * Mathf.Tan(30f * Mathf.Deg2Rad);
            Assert.That(Offset().x, Is.EqualTo(6f).Within(0.05f));
            Assert.That(Offset().y, Is.EqualTo(expectedHeight).Within(TOLERANCE));
        }

        /// <summary>
        /// 최대 경사보다 가파른 땅은 오르지 못한다.
        /// </summary>
        [Test]
        public void StopsAtSteepSlope()
        {
            CreateFloor();
            CreateRamp(55f);

            Tick(Vector3.right, 100);

            Assert.That(Offset().x, Is.InRange(1f, 2f + TOLERANCE));
        }

        /// <summary>
        /// 떨어지기 컴포넌트가 없으면 턱보다 깊은 낭떠러지 앞에서 멈춘다.
        /// </summary>
        [Test]
        public void StopsAtCliff()
        {
            CreateEntity(false);
            CreateFloor();

            Tick(Vector3.right, 300);

            Assert.That(Offset().x, Is.InRange(9.8f, 10f + TOLERANCE));
            Assert.That(Offset().y, Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 내리막에서 비탈 벽에 비스듬히 닿아도 벽을 따라 내려간다.
        /// </summary>
        [Test]
        public void SlidesAlongSlopedWallOnDownhill()
        {
            Quaternion rotation = Quaternion.Euler(20f, 0f, 0f);
            CreateBox(rotation * new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), rotation);
            CreateSlopedWall();

            Tick(new Vector3(1f, 0f, 1f).normalized, 100);

            Assert.That(Offset().z, Is.GreaterThan(3f), "비탈 벽에 붙은 뒤 벽을 따라 내려가지 못하고 멈췄다");
        }

        /// <summary>
        /// 몸이 커도 내리막에서 비탈 벽을 따라 내려간다.
        /// </summary>
        [Test]
        public void SlidesAlongSlopedWallOnDownhillWithLargeBody()
        {
            UseLargeBody();
            Quaternion rotation = Quaternion.Euler(20f, 0f, 0f);
            CreateBox(rotation * new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), rotation);
            CreateSlopedWall();

            Tick(new Vector3(1f, 0f, 1f).normalized, 100);

            Assert.That(Offset().z, Is.GreaterThan(3f), "몸 반지름 0.6으로 비탈 벽에 붙은 뒤 벽을 따라 내려가지 못하고 멈췄다");
        }

        /// <summary>
        /// 오르막에서 위로 갈수록 튀어나온 벽에 비스듬히 닿아도 벽을 따라 올라간다.
        /// </summary>
        [Test]
        public void SlidesAlongOverhangingWallOnUphill()
        {
            Quaternion floorRotation = Quaternion.Euler(-20f, 0f, 0f);
            Quaternion wallRotation = Quaternion.Euler(0f, 0f, 120f);
            CreateBox(floorRotation * new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), floorRotation);
            CreateBox(new Vector3(2f, 0f, 0f) + wallRotation * new Vector3(0f, -0.5f, 0f), new Vector3(30f, 1f, 40f), wallRotation);

            Tick(new Vector3(1f, 0f, 1f).normalized, 100);

            Assert.That(Offset().z, Is.GreaterThan(3f), "튀어나온 벽에 붙은 뒤 벽을 따라 올라가지 못하고 멈췄다");
        }

        /// <summary>
        /// 평지에서 같은 비탈 벽에 비스듬히 닿으면 벽을 따라 미끄러진다.
        /// </summary>
        [Test]
        public void SlidesAlongSlopedWallOnFlatGround()
        {
            CreateFloor();
            CreateSlopedWall();

            Tick(new Vector3(1f, 0f, 1f).normalized, 100);

            Assert.That(Offset().z, Is.GreaterThan(5f));
        }

        /// <summary>
        /// 옆면이 가파르게 기울었어도 턱 높이보다 낮은 턱은 올라간다.
        /// </summary>
        [Test]
        public void ClimbsLowStepWithSlantedSide()
        {
            const float STEP_HEIGHT = 0.2f;
            CreateFloor();
            CreateSlantedStep(STEP_HEIGHT);

            Tick(Vector3.right, 50);

            Assert.That(Offset().x, Is.GreaterThan(4f), "턱 높이(0.3m)보다 낮은 0.2m 턱인데 옆면이 60도로 기울어 올라가지 못했다");
            Assert.That(Offset().y, Is.EqualTo(STEP_HEIGHT).Within(TOLERANCE));
        }

        /// <summary>
        /// 옆면이 가파르게 기울었어도 턱 높이보다 낮은 턱에서는 내려온다.
        /// </summary>
        [Test]
        public void DescendsLowStepWithSlantedSide()
        {
            const float STEP_HEIGHT = 0.2f;
            CreateSlantedDrop(STEP_HEIGHT);

            Tick(Vector3.right, 50);

            Assert.That(Offset().x, Is.GreaterThan(4f), "턱 높이(0.3m)보다 낮은 0.2m 턱인데 옆면이 60도로 기울어 내려오지 못했다");
            Assert.That(Offset().y, Is.EqualTo(-STEP_HEIGHT).Within(TOLERANCE));
        }

        /// <summary>
        /// 턱 높이보다 낮은 둥근 돌은 넘어간다.
        /// </summary>
        [Test]
        public void CrossesLowRoundStone()
        {
            CreateFloor();
            // 한 틱에 0.1m씩 움직이는 발이 돌의 가파른 가장자리에 놓이는 위치다
            CreateSphere(new Vector3(2.07f, -0.05f, 0f), 0.3f);

            Tick(Vector3.right, 50);

            Assert.That(Offset().x, Is.GreaterThan(4f), "턱 높이(0.3m)보다 낮은 0.25m 둥근 돌을 넘지 못했다");
            Assert.That(Offset().y, Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 턱 높이보다 높은 턱은 옆면이 기울었어도 올라가지 못한다.
        /// </summary>
        [Test]
        public void StopsAtHighStepWithSlantedSide()
        {
            CreateFloor();
            CreateSlantedStep(0.5f);

            Tick(Vector3.right, 100);

            Assert.That(Offset().x, Is.InRange(1.5f, 2f + TOLERANCE));
            Assert.That(Offset().y, Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 떨어지기 컴포넌트가 없으면 가파르게 내려가는 깊은 낭떠러지 앞에서 멈춘다.
        /// </summary>
        [Test]
        public void StopsAtCliffWithSlantedSide()
        {
            CreateEntity(false);
            CreateSlantedDrop(2f);

            Tick(Vector3.right, 100);

            Assert.That(Offset().x, Is.InRange(1.8f, 2f + TOLERANCE));
            Assert.That(Offset().y, Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 몸이 커도 걸을 수 있는 경사에서는 수평 속도를 유지한다.
        /// </summary>
        [Test]
        public void ClimbsWalkableSlopeWithLargeBody()
        {
            UseLargeBody();
            CreateFloor();
            CreateRamp(44f);

            Tick(Vector3.right, 60);

            Assert.That(Offset().x, Is.EqualTo(6f).Within(0.05f), "몸 반지름 0.6으로 최대 경사 45도보다 완만한 44도를 오를 때 수평 속도가 줄었다");
        }

        /// <summary>
        /// 몸이 작으면 같은 경사에서 수평 속도를 유지한다.
        /// </summary>
        [Test]
        public void ClimbsWalkableSlopeWithSmallBody()
        {
            CreateFloor();
            CreateRamp(44f);

            Tick(Vector3.right, 60);

            Assert.That(Offset().x, Is.EqualTo(6f).Within(0.05f));
        }

        /// <summary>
        /// 몸이 커도 단마다 턱 높이보다 낮은 계단은 올라간다.
        /// </summary>
        [Test]
        public void ClimbsLowStairsWithLargeBody()
        {
            UseLargeBody();
            CreateFloor();
            CreateStairs(0.2f, 0.3f, false);

            Tick(Vector3.right, 100);

            Assert.That(Offset().y, Is.EqualTo(1f).Within(TOLERANCE), "몸 반지름 0.6으로 단 높이 0.2m, 디딤 0.3m 계단을 끝까지 오르지 못했다");
        }

        /// <summary>
        /// 몸이 작으면 같은 계단을 올라간다.
        /// </summary>
        [Test]
        public void ClimbsLowStairsWithSmallBody()
        {
            CreateFloor();
            CreateStairs(0.2f, 0.3f, false);

            Tick(Vector3.right, 100);

            Assert.That(Offset().y, Is.EqualTo(1f).Within(TOLERANCE));
        }

        /// <summary>
        /// 몸이 커도 턱 높이를 함께 키우면 걸을 수 있는 경사에서 수평 속도를 유지한다.
        /// </summary>
        [Test]
        public void ClimbsWalkableSlopeWithLargeBodyAndHighStep()
        {
            UseLargeBody();
            _storage.walkableGroundSettings.values[0].stepHeight = 0.45f;
            CreateFloor();
            CreateRamp(44f);

            Tick(Vector3.right, 60);

            Assert.That(Offset().x, Is.EqualTo(6f).Within(0.05f));
        }

        /// <summary>
        /// 몸이 커도 턱 높이를 함께 키우면 계단을 올라간다.
        /// </summary>
        [Test]
        public void ClimbsLowStairsWithLargeBodyAndHighStep()
        {
            UseLargeBody();
            _storage.walkableGroundSettings.values[0].stepHeight = 0.45f;
            CreateFloor();
            CreateStairs(0.2f, 0.3f, false);

            Tick(Vector3.right, 100);

            Assert.That(Offset().y, Is.EqualTo(1f).Within(TOLERANCE));
        }

        /// <summary>
        /// 벽에 겹친 채 시작해도 벽을 뚫고 지나가지 않는다.
        /// </summary>
        [Test]
        public void DoesNotPassThroughOverlappedWall()
        {
            CreateFloor();
            CreateBox(new Vector3(0.6f, 1f, 0f), new Vector3(1f, 4f, 20f), Quaternion.identity);

            Tick(Vector3.right, 100);

            Assert.That(Offset().x, Is.LessThan(0.6f), "벽과 겹친 채 시작해 벽 쪽으로 걸으니 두께 1m 벽을 통과했다");
        }

        /// <summary>
        /// 벽에 겹친 채 벽 쪽으로 비스듬히 걸으면 더 파고들지 않고 벽을 따라 미끄러진다.
        /// </summary>
        /// <param name="wallDirection">벽 쪽으로 향하는 정도. 벽과 나란한 쪽은 1이다</param>
        [TestCase(1f)]
        [TestCase(0.3f)]
        [TestCase(0.05f)]
        public void SlidesAlongOverlappedWall(float wallDirection)
        {
            CreateFloor();
            CreateBox(new Vector3(0.6f, 1f, 0f), new Vector3(1f, 4f, 40f), Quaternion.identity);

            Tick(new Vector3(wallDirection, 0f, 1f).normalized, 100);

            Assert.That(Offset().x, Is.LessThanOrEqualTo(TOLERANCE), "겹친 벽 안으로 더 파고들었다");
            Assert.That(Offset().z, Is.GreaterThan(6f));
        }

        /// <summary>
        /// 벽에 겹친 채 시작해도 벽에서 멀어지는 쪽으로는 빠져나온다.
        /// </summary>
        [Test]
        public void LeavesOverlappedWall()
        {
            CreateFloor();
            CreateBox(new Vector3(0.6f, 1f, 0f), new Vector3(1f, 4f, 20f), Quaternion.identity);

            Tick(Vector3.left, 20);

            Assert.That(Offset().x, Is.EqualTo(-2f).Within(TOLERANCE));
        }

        /// <summary>
        /// 최대 경사를 조금 넘는 면에 비스듬히 닿아도 면을 따라 미끄러진다.
        /// </summary>
        [Test]
        public void SlidesAlongSlightlyTooSteepSlope()
        {
            CreateFloor();
            CreateRamp(50f);

            Tick(new Vector3(1f, 0f, 1f).normalized, 100);

            Assert.That(Offset().z, Is.GreaterThan(6f), "50도 경사에 비스듬히 닿자 옆으로 미끄러지지 못하고 멈췄다");
        }

        /// <summary>
        /// 훨씬 가파른 면에 비스듬히 닿으면 면을 따라 미끄러진다.
        /// </summary>
        [Test]
        public void SlidesAlongVerySteepSlope()
        {
            CreateFloor();
            CreateRamp(70f);

            Tick(new Vector3(1f, 0f, 1f).normalized, 100);

            Assert.That(Offset().z, Is.GreaterThan(6f));
        }

        /// <summary>
        /// 오르막에서 기울어진 천장에 머리가 닿아도 천장 안으로 파고들지 않는다.
        /// </summary>
        [Test]
        public void DoesNotSinkIntoSlantedCeilingOnUphill()
        {
            UsePlayerBody();
            Quaternion rotation = Quaternion.Euler(-10f, 0f, 0f);
            CreateBox(rotation * new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), rotation);
            Plane ceiling = CreateSlantedCeiling();

            Tick(Vector3.forward, 100);

            float distance = ceiling.GetDistanceToPoint(Offset() + Vector3.up * 1.8f);
            Assert.That(distance, Is.GreaterThan(0.6f - 0.02f - TOLERANCE), "머리 쪽 반구(반지름 0.6)가 기울어진 천장 안으로 파고들었다");
        }

        /// <summary>
        /// 평지에서는 같은 천장 밑을 그대로 지나간다.
        /// </summary>
        [Test]
        public void WalksUnderSlantedCeilingOnFlatGround()
        {
            UsePlayerBody();
            CreateFloor();
            CreateSlantedCeiling();

            Tick(Vector3.forward, 100);

            Assert.That(Offset().z, Is.EqualTo(10f).Within(0.05f));
        }

        /// <summary>
        /// 내려서는 턱 앞에 뒤로 누운 벽이 있어도 앞뒤로 떨지 않는다.
        /// </summary>
        [Test]
        public void DoesNotShakeAtDropInFrontOfSlopedWall()
        {
            UsePlayerBody();
            CreateDropInFrontOfSlopedWall();

            Assert.That(MeasureSwing(Vector3.right), Is.LessThan(0.02f), "턱 앞의 기울어진 벽에 막혀 서지 못하고 앞뒤로 떤다");
        }

        /// <summary>
        /// 내려서는 턱 앞에 뒤로 누운 벽이 있어도 비스듬히 걸으면 벽을 따라 간다.
        /// </summary>
        [Test]
        public void SlidesAlongDropInFrontOfSlopedWall()
        {
            UsePlayerBody();
            CreateDropInFrontOfSlopedWall();

            Tick(new Vector3(1f, 0f, 1f).normalized, 100);

            Assert.That(Offset().z, Is.GreaterThan(6f), "턱 앞의 기울어진 벽에 비스듬히 닿자 벽을 따라 가지 못하고 멈췄다");
        }

        /// <summary>
        /// 단마다 턱 높이보다 낮은 내리막 계단은 옆면이 기울었어도 끝까지 내려간다.
        /// </summary>
        /// <param name="hasSlantedSides">옆면이 60도로 기울었으면 true, 수직이면 false</param>
        [TestCase(true)]
        [TestCase(false)]
        public void DescendsStairs(bool hasSlantedSides)
        {
            UsePlayerBody();
            CreateDescendingStairs(0.2f, 0.4f, hasSlantedSides);

            Tick(Vector3.right, 100);

            Assert.That(Offset().y, Is.EqualTo(-1f).Within(TOLERANCE), "단 높이 0.2m, 간격 0.4m 계단을 끝까지 내려가지 못했다");
        }

        /// <summary>
        /// 단마다 턱 높이보다 낮은 오르막 계단은 옆면이 기울었어도 끝까지 올라간다.
        /// </summary>
        /// <param name="hasSlantedSides">옆면이 60도로 기울었으면 true, 수직이면 false</param>
        [TestCase(true)]
        [TestCase(false)]
        public void ClimbsStairs(bool hasSlantedSides)
        {
            UsePlayerBody();
            CreateFloor();
            CreateStairs(0.25f, 0.35f, hasSlantedSides);

            Tick(Vector3.right, 150);

            Assert.That(Offset().y, Is.EqualTo(1.25f).Within(TOLERANCE), "단 높이 0.25m, 간격 0.35m 계단을 끝까지 오르지 못했다");
        }

        /// <summary>
        /// 발이 옆면의 어디에 놓여도 옆면이 기운 계단을 끝까지 내려간다.
        /// </summary>
        /// <param name="startOffset">시작 위치를 X로 옮긴 거리 (m). 발이 옆면에 놓이는 자리가 달라진다</param>
        [TestCase(0.02f)]
        [TestCase(0.04f)]
        [TestCase(0.06f)]
        [TestCase(0.08f)]
        public void DescendsSlantedStairsFromAnyPosition(float startOffset)
        {
            UsePlayerBody();
            CreateDescendingStairs(0.2f, 0.4f, true);
            _storage.positions.values[0].current = ORIGIN + Vector3.right * startOffset;

            Tick(Vector3.right, 150);

            Assert.That(Offset().y, Is.EqualTo(-1f).Within(TOLERANCE), "옆면이 기운 계단을 끝까지 내려가지 못했다");
        }

        /// <summary>
        /// 발이 옆면의 어디에 놓여도 옆면이 기운 계단을 끝까지 올라간다.
        /// </summary>
        /// <param name="startOffset">시작 위치를 X로 옮긴 거리 (m). 발이 옆면에 놓이는 자리가 달라진다</param>
        [TestCase(0.02f)]
        [TestCase(0.04f)]
        [TestCase(0.06f)]
        [TestCase(0.08f)]
        public void ClimbsSlantedStairsFromAnyPosition(float startOffset)
        {
            UsePlayerBody();
            CreateFloor();
            CreateStairs(0.25f, 0.35f, true);
            _storage.positions.values[0].current = ORIGIN + Vector3.right * startOffset;

            Tick(Vector3.right, 150);

            Assert.That(Offset().y, Is.EqualTo(1.25f).Within(TOLERANCE), "옆면이 기운 계단을 끝까지 오르지 못했다");
        }

        /// <summary>
        /// 낮은 수직 턱 위에서 시작하는 가파른 비탈에 막혀도 앞뒤로 떨지 않는다.
        /// </summary>
        [Test]
        public void DoesNotShakeAtSteepSlopeAboveLowStep()
        {
            UsePlayerBody();
            CreateFloor();
            CreateSteepSlopeAboveLowStep();

            Assert.That(MeasureSwing(Vector3.right), Is.LessThan(0.02f), "낮은 턱 위의 46도 비탈에 막혀 서지 못하고 앞뒤로 떤다");
        }

        /// <summary>
        /// 낮은 수직 턱 위에서 시작하는 가파른 비탈에 비스듬히 닿으면 비탈을 따라 간다.
        /// </summary>
        [Test]
        public void SlidesAlongSteepSlopeAboveLowStep()
        {
            UsePlayerBody();
            CreateFloor();
            CreateSteepSlopeAboveLowStep();

            Tick(new Vector3(1f, 0f, 1f).normalized, 100);

            Assert.That(Offset().z, Is.GreaterThan(6f), "낮은 턱 위의 46도 비탈에 비스듬히 닿자 비탈을 따라 가지 못하고 멈췄다");
        }

        /// <summary>
        /// 디딤이 좁아도 단마다 턱 높이보다 낮은 계단은 올라간다.
        /// </summary>
        [Test]
        public void ClimbsNarrowStairs()
        {
            UsePlayerBody();
            CreateFloor();
            CreateStairs(0.25f, 0.28f, false);

            Tick(Vector3.right, 150);

            Assert.That(Offset().y, Is.EqualTo(1.25f).Within(TOLERANCE), "단 높이 0.25m, 디딤 0.28m 계단을 끝까지 오르지 못했다");
        }

        /// <summary>
        /// 어디에서 출발해도 디딤이 좁은 계단을 끝까지 올라간다.
        /// </summary>
        /// <param name="startOffset">시작 위치를 X로 옮긴 거리 (m). 계단 앞에서 발이 놓이는 자리가 달라진다</param>
        [TestCase(0.02f)]
        [TestCase(0.04f)]
        [TestCase(0.06f)]
        [TestCase(0.08f)]
        public void ClimbsNarrowStairsFromAnyPosition(float startOffset)
        {
            UsePlayerBody();
            CreateFloor();
            CreateStairs(0.25f, 0.28f, false);
            _storage.positions.values[0].current = ORIGIN + Vector3.right * startOffset;

            Tick(Vector3.right, 150);

            Assert.That(Offset().y, Is.EqualTo(1.25f).Within(TOLERANCE), "단 높이 0.25m, 디딤 0.28m 계단을 끝까지 오르지 못했다");
        }

        /// <summary>
        /// 평평한 단 옆의 내리막을 나란히 걸으면 단의 모서리에 걸리지 않고 내려간다.
        /// </summary>
        /// <param name="startOffset">단에서 떨어진 거리 (m). 0.8이면 몸이 단에 닿지 않는다</param>
        [TestCase(0.05f)]
        [TestCase(0.1f)]
        [TestCase(0.2f)]
        [TestCase(0.3f)]
        [TestCase(0.4f)]
        [TestCase(0.8f)]
        public void WalksDownhillBesideLedge(float startOffset)
        {
            UsePlayerBody();
            CreateDownhillBesideLedge();
            _storage.positions.values[0].current = ORIGIN + Vector3.left * startOffset;

            Tick(Vector3.forward, 100);

            Assert.That(Offset().z, Is.GreaterThan(6f), "단 옆의 10도 내리막을 나란히 내려가다 단의 모서리에 걸려 멈췄다");
        }

        /// <summary>
        /// 단 옆의 내리막을 걷는 동안 단에서 조금씩만 멀어지고, 단 쪽으로 되돌아오지 않는다.
        /// </summary>
        /// <param name="startOffset">단에서 떨어진 거리 (m)</param>
        [TestCase(0.05f)]
        [TestCase(0.2f)]
        [TestCase(0.4f)]
        public void DoesNotShakeOnDownhillBesideLedge(float startOffset)
        {
            UsePlayerBody();
            CreateDownhillBesideLedge();
            _storage.positions.values[0].current = ORIGIN + Vector3.left * startOffset;

            for (int tickIndex = 0; tickIndex < 100; tickIndex++)
            {
                float previousOffset = Offset().x;
                Tick(Vector3.forward, 1);
                Assert.That(Offset().x - previousOffset, Is.InRange(-0.1f - TOLERANCE, 0.001f), "단 옆의 내리막에서 옆으로 떨거나 한 틱에 너무 멀리 밀렸다");
            }
        }

        /// <summary>
        /// 낮은 턱 위의 가파른 비탈에 얕은 각도로 닿아도 비탈에서 튕겨 나오지 않는다.
        /// </summary>
        [Test]
        public void DoesNotBounceOffSteepSlopeAboveLowStep()
        {
            UsePlayerBody();
            CreateFloor();
            CreateSteepSlopeAboveLowStep();
            _storage.positions.values[0].current = ORIGIN + Vector3.left * 0.017f;

            float backstep = MeasureBackstep(new Vector3(0.5f, 0f, 0.866f), 100);

            Assert.That(backstep, Is.LessThan(0.05f), "비탈과 30도로 걷는데 한 틱에 비탈에서 멀리 튕겨 나왔다");
        }

        /// <summary>
        /// 내려서는 턱 앞의 누운 벽에 얕은 각도로 닿아도 벽에서 튕겨 나오지 않는다.
        /// </summary>
        [Test]
        public void DoesNotBounceOffSlopedWallAtDrop()
        {
            UsePlayerBody();
            CreateDropInFrontOfSlopedWall();
            _storage.positions.values[0].current = ORIGIN + Vector3.right * 0.02f;

            float backstep = MeasureBackstep(new Vector3(0.4f, 0f, 0.9165f), 100);

            Assert.That(backstep, Is.LessThan(0.05f), "벽과 24도로 걷는데 한 틱에 벽에서 멀리 튕겨 나왔다");
        }

        /// <summary>
        /// 평지의 누운 벽에 얕은 각도로 닿으면 벽에서 튕겨 나오지 않는다.
        /// </summary>
        [Test]
        public void DoesNotBounceOffSlopedWallOnFlatGround()
        {
            UsePlayerBody();
            CreateFloor();
            CreateSlopedWall();

            float backstep = MeasureBackstep(new Vector3(0.5f, 0f, 0.866f), 100);

            Assert.That(backstep, Is.LessThan(0.05f));
        }

        /// <summary>
        /// 기울어진 천장에 닿아 멈춘 뒤 옆벽 쪽으로 비스듬히 되돌아가면 벽을 따라 내려간다.
        /// </summary>
        /// <param name="wallDirection">옆벽 쪽으로 향하는 정도. 벽과 나란한 쪽은 1이다</param>
        [TestCase(1f)]
        [TestCase(0f)]
        public void SlidesAlongWallUnderSlantedCeiling(float wallDirection)
        {
            UsePlayerBody();
            Quaternion rotation = Quaternion.Euler(-10f, 0f, 0f);
            CreateBox(rotation * new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 40f), rotation);
            CreateSlantedCeiling();
            // 시작할 때 몸과 0.02m 떨어진 옆벽
            CreateBox(new Vector3(-1.12f, 0f, 0f), new Vector3(1f, 20f, 40f), Quaternion.identity);
            Tick(Vector3.forward, 100);
            float stopOffset = Offset().z;

            Tick(new Vector3(-wallDirection, 0f, -1f).normalized, 50);

            Assert.That(stopOffset - Offset().z, Is.GreaterThan(1f), "천장에 닿은 채 옆벽 쪽으로 비스듬히 되돌아가자 벽을 따라 가지 못하고 멈췄다");
        }

        /// <summary>
        /// 가파른 계단을 내려가도 한 틱에 설정 속도보다 멀리 나아가지 않는다.
        /// </summary>
        /// <param name="rise">단 높이 (m)</param>
        /// <param name="tread">디딤 (m)</param>
        [TestCase(0.25f, 0.28f)]
        [TestCase(0.3f, 0.3f)]
        [TestCase(0.3f, 0.35f)]
        [TestCase(0.44f, 0.44f)]
        [TestCase(0.4f, 0.35f)]
        [TestCase(0.35f, 0.3f)]
        public void KeepsSpeedOnDescendingStairs(float rise, float tread)
        {
            UsePlayerBody();
            CreateDescendingStairs(rise, tread, false);

            // 한 틱에 가장 멀리 나아간 거리
            float advance = 0f;
            for (int tickIndex = 0; tickIndex < 60; tickIndex++)
            {
                float previousOffset = Offset().x;
                Tick(Vector3.right, 1);
                advance = Mathf.Max(advance, Offset().x - previousOffset);
            }

            Assert.That(Offset().y, Is.EqualTo(-rise * 5f).Within(TOLERANCE), "계단을 끝까지 내려가지 못했다");
            Assert.That(advance, Is.LessThan(0.12f), "계단을 내려가는 한 틱에 설정 속도(0.1m)보다 멀리 나아갔다");
        }

        /// <summary>
        /// 옆벽에 겹친 채 걸어도 턱보다 높은 상자 앞에서 멈춘다.
        /// </summary>
        /// <param name="overlap">옆벽과 겹친 깊이 (m). 음수면 떨어진 거리다</param>
        /// <param name="boxHeight">상자의 높이 (m)</param>
        [TestCase(-0.05f, 0.5f)]
        [TestCase(-0.05f, 0.46f)]
        [TestCase(0.1f, 0.5f)]
        [TestCase(0.015f, 0.46f)]
        [TestCase(0.3f, 0.7f)]
        public void StopsAtHighStepBesideOverlappedWall(float overlap, float boxHeight)
        {
            UsePlayerBody();
            CreateFloor();
            float wallOffset = 0.6f - overlap;
            CreateBox(new Vector3(wallOffset + 0.5f, 0f, 0f), new Vector3(1f, 20f, 40f), Quaternion.identity);
            CreateBox(new Vector3(wallOffset - 2f, boxHeight * 0.5f, 3f), new Vector3(4f, boxHeight, 2f), Quaternion.identity);

            Tick(Vector3.forward, 60);

            Assert.That(Offset().z, Is.LessThan(2f), "옆벽에 겹친 채 걷자 턱보다 높은 상자 안으로 들어갔다");
        }

        /// <summary>
        /// 몸의 둥근 아래쪽이 상자 모서리에 얕게 겹쳐 있어도, 옆벽이나 상자 쪽으로 비스듬히 걸으면 따라 미끄러진다.
        /// </summary>
        /// <param name="sideDirection">옆으로 향하는 정도. 음수면 옆벽 쪽, 양수면 상자 쪽이다</param>
        [TestCase(-1f)]
        [TestCase(1f)]
        public void SlidesWhenBodyBottomOverlapsEdge(float sideDirection)
        {
            UsePlayerBody();
            CreateFloor();
            // 시작할 때 몸의 아래쪽과 0.008m 겹친 상자와, 몸과 0.02m 떨어진 옆벽
            CreateBox(new Vector3(1.22f, 0.25f, 0f), new Vector3(2f, 0.5f, 40f), Quaternion.identity);
            CreateBox(new Vector3(-1.12f, 0f, 0f), new Vector3(1f, 20f, 40f), Quaternion.identity);

            Tick(new Vector3(sideDirection, 0f, 1f).normalized, 50);

            Assert.That(Offset().z, Is.GreaterThan(1f), "몸의 아래쪽이 모서리에 겹친 채 비스듬히 걷자 따라 가지 못하고 멈췄다");
        }

        /// <summary>
        /// 가파른 계단을 내려가는 도중에도 옆이나 뒤로 걸을 수 있다.
        /// </summary>
        /// <param name="rise">단 높이 (m)</param>
        /// <param name="tread">디딤 (m)</param>
        [TestCase(0.3f, 0.35f)]
        [TestCase(0.4f, 0.25f)]
        public void CanLeaveDescendingStairs(float rise, float tread)
        {
            UsePlayerBody();
            CreateDescendingStairs(rise, tread, false);
            Tick(Vector3.right, 30);
            Vector3 stairPosition = _storage.positions.values[0].current;

            // 세 방향 가운데 가장 멀리 간 거리
            float farthestDistance = 0f;
            foreach (Vector3 direction in new[] { Vector3.forward, Vector3.back, Vector3.left })
            {
                _storage.positions.values[0].current = stairPosition;
                Tick(direction, 50);
                farthestDistance = Mathf.Max(farthestDistance, Vector3.Distance(_storage.positions.values[0].current, stairPosition));
            }

            Assert.That(farthestDistance, Is.GreaterThan(1f), "계단을 내려가다 멈춘 뒤 옆으로도 뒤로도 움직이지 못한다");
        }

        /// <summary>
        /// 어디에서 출발해 똑바로나 비스듬히 내려가도, 가파른 계단에서 갇히지 않는다.
        /// </summary>
        /// <param name="rise">단 높이 (m)</param>
        /// <param name="tread">디딤 (m)</param>
        [TestCase(0.4f, 0.25f)]
        [TestCase(0.44f, 0.3f)]
        [TestCase(0.35f, 0.25f)]
        [TestCase(0.3f, 0.2f)]
        public void CanLeaveSteepStairsFromAnyPosition(float rise, float tread)
        {
            UsePlayerBody();
            CreateDescendingStairs(rise, tread, false);

            int trappedCount = 0;
            foreach (Vector3 descendDirection in new[] { Vector3.right, new Vector3(1f, 0f, 1f).normalized })
            {
                for (int startIndex = 0; startIndex < 10; startIndex++)
                {
                    _storage.positions.values[0].current = ORIGIN + Vector3.right * (1.5f + startIndex * 0.01f);
                    Tick(descendDirection, 40);
                    Vector3 stairPosition = _storage.positions.values[0].current;

                    // 열두 방향 가운데 가장 멀리 간 거리
                    float farthestDistance = 0f;
                    for (int directionIndex = 0; directionIndex < 12; directionIndex++)
                    {
                        _storage.positions.values[0].current = stairPosition;
                        Tick(Quaternion.Euler(0f, directionIndex * 30f, 0f) * Vector3.right, 20);
                        farthestDistance = Mathf.Max(farthestDistance, Vector3.Distance(_storage.positions.values[0].current, stairPosition));
                    }

                    if (farthestDistance < 0.5f)
                    {
                        trappedCount++;
                    }
                }
            }

            Assert.That(trappedCount, Is.EqualTo(0), "20번 내려가는 동안 어느 방향으로도 움직이지 못하게 갇힌 횟수");
        }

        /// <summary>
        /// 내리막 홈을 걷는 동안 좌우로 떨지 않는다.
        /// </summary>
        /// <param name="width">홈의 폭 (m). 1.4면 몸이 홈 안에 들어간다</param>
        [TestCase(1.4f)]
        [TestCase(0.8f)]
        public void DoesNotShakeInDescendingGroove(float width)
        {
            UsePlayerBody();
            CreateDescendingStairs(0.15f, 0.4f, false);
            CreateBox(new Vector3(10f, -1f, width * 0.5f + 5f), new Vector3(20f, 2f, 10f), Quaternion.identity);
            CreateBox(new Vector3(10f, -1f, -width * 0.5f - 5f), new Vector3(20f, 2f, 10f), Quaternion.identity);
            _storage.positions.values[0].current = ORIGIN + Vector3.forward * 0.07f;
            Tick(Vector3.right, 60);

            float minimum = Offset().z;
            float maximum = minimum;
            for (int tickIndex = 0; tickIndex < 20; tickIndex++)
            {
                Tick(Vector3.right, 1);
                minimum = Mathf.Min(minimum, Offset().z);
                maximum = Mathf.Max(maximum, Offset().z);
            }

            Assert.That(maximum - minimum, Is.LessThan(0.02f), "몸보다 좁은 내리막 홈을 걷는 동안 좌우로 떤다");
        }

        /// <summary>
        /// 몸보다 좁은 홈으로 어디서 들어가도 좌우로 떨지 않고, 들어간 쪽으로 되돌아 나올 수 있다.
        /// </summary>
        /// <param name="width">홈의 폭 (m)</param>
        /// <param name="isSloped">바닥이 10도 내리막이면 true, 단 높이 0.15m 계단이면 false</param>
        [TestCase(0.6f, true)]
        [TestCase(0.8f, true)]
        [TestCase(0.6f, false)]
        [TestCase(0.8f, false)]
        public void DoesNotShakeOrGetTrappedInNarrowGroove(float width, bool isSloped)
        {
            UsePlayerBody();
            if (isSloped)
            {
                Quaternion rotation = Quaternion.Euler(0f, 0f, -10f);
                CreateBox(new Vector3(-4f, -0.5f, 0f), new Vector3(12f, 1f, 20f), Quaternion.identity);
                CreateBox(new Vector3(2f, 0f, 0f) + rotation * new Vector3(10f, -0.5f, 0f), new Vector3(20f, 1f, 20f), rotation);
            }
            else
            {
                CreateDescendingStairs(0.15f, 0.4f, false);
            }

            CreateBox(new Vector3(10f, -2.5f, width * 0.5f + 5f), new Vector3(20f, 5f, 10f), Quaternion.identity);
            CreateBox(new Vector3(10f, -2.5f, -width * 0.5f - 5f), new Vector3(20f, 5f, 10f), Quaternion.identity);

            for (int startIndex = 0; startIndex < 8; startIndex++)
            {
                _storage.positions.values[0].current = ORIGIN + Vector3.forward * (startIndex * 0.03f);

                // 옆으로 움직인 방향이 앞 틱과 반대로 바뀐 횟수
                int reversalCount = 0;
                float previousMovement = 0f;
                for (int tickIndex = 0; tickIndex < 80; tickIndex++)
                {
                    float previousOffset = Offset().z;
                    Tick(Vector3.right, 1);
                    float movement = Offset().z - previousOffset;
                    if (Mathf.Abs(movement) > 0.005f && movement * previousMovement < 0f)
                    {
                        reversalCount++;
                    }

                    previousMovement = movement;
                }

                float stopOffset = Offset().x;
                Tick(Vector3.left, 20);

                Assert.That(reversalCount, Is.LessThanOrEqualTo(2), $"중심에서 {startIndex * 0.03f}m 벗어나 홈을 걷는 동안 좌우로 떤다");
                Assert.That(stopOffset - Offset().x, Is.GreaterThan(1f), $"중심에서 {startIndex * 0.03f}m 벗어나 홈에 들어간 뒤 되돌아 나오지 못한다");
            }
        }

        /// <summary>
        /// 가파른 계단을 비스듬히 내려가도 한 틱에 설정 속도보다 멀리 나아가지 않는다.
        /// </summary>
        /// <param name="angleDegrees">계단을 똑바로 내려가는 방향에서 옆으로 튼 각도 (도)</param>
        [TestCase(0f)]
        [TestCase(45f)]
        [TestCase(60f)]
        [TestCase(75f)]
        public void KeepsSpeedOnDiagonallyDescendingStairs(float angleDegrees)
        {
            UsePlayerBody();
            CreateDescendingStairs(0.3f, 0.3f, false);
            _storage.positions.values[0].current = ORIGIN + Vector3.right * 1.8f;
            Vector3 direction = Quaternion.Euler(0f, -angleDegrees, 0f) * Vector3.right;

            // 한 틱에 수평으로 가장 멀리 나아간 거리
            float advance = 0f;
            for (int tickIndex = 0; tickIndex < 60; tickIndex++)
            {
                Vector3 previousOffset = Offset();
                Tick(direction, 1);
                Vector3 movement = Offset() - previousOffset;
                advance = Mathf.Max(advance, new Vector2(movement.x, movement.z).magnitude);
            }

            Assert.That(Offset().y, Is.LessThan(-0.5f), "계단을 내려가지 못했다");
            Assert.That(advance, Is.LessThan(0.12f), "계단을 비스듬히 내려가는 한 틱에 설정 속도(0.1m)보다 멀리 나아갔다");
        }

        /// <summary>
        /// 어디에서 어느 각도로 출발해도, 설정 속도를 넘지 않고 계단을 끝까지 비스듬히 내려간다.
        /// </summary>
        /// <param name="rise">단 높이 (m)</param>
        /// <param name="tread">디딤 (m)</param>
        [TestCase(0.25f, 0.28f)]
        [TestCase(0.3f, 0.3f)]
        [TestCase(0.3f, 0.35f)]
        [TestCase(0.4f, 0.35f)]
        [TestCase(0.44f, 0.35f)]
        public void DescendsStairsDiagonallyFromAnyPosition(float rise, float tread)
        {
            UsePlayerBody();
            CreateDescendingStairs(rise, tread, false);

            // 한 틱에 수평으로 가장 멀리 나아간 거리와, 끝까지 내려가지 못한 횟수
            float advance = 0f;
            int stoppedCount = 0;
            foreach (float angleDegrees in new[] { 30f, 45f, 60f, 75f })
            {
                Vector3 direction = Quaternion.Euler(0f, -angleDegrees, 0f) * Vector3.right;
                for (int startIndex = 0; startIndex < 5; startIndex++)
                {
                    _storage.positions.values[0].current = ORIGIN + new Vector3(1.8f + startIndex * 0.02f, 0f, -9f);
                    for (int tickIndex = 0; tickIndex < 150; tickIndex++)
                    {
                        Vector3 previousOffset = Offset();
                        Tick(direction, 1);
                        Vector3 movement = Offset() - previousOffset;
                        advance = Mathf.Max(advance, new Vector2(movement.x, movement.z).magnitude);
                    }

                    if (Offset().y > -rise * 5f + TOLERANCE)
                    {
                        stoppedCount++;
                    }
                }
            }

            Assert.That(advance, Is.LessThan(0.12f), $"비스듬히 내려가는 한 틱에 설정 속도(0.1m)보다 멀리 나아갔다. 끝까지 내려가지 못한 횟수는 {stoppedCount}");
            Assert.That(stoppedCount, Is.EqualTo(0), "20번 가운데 계단을 끝까지 내려가지 못한 횟수");
        }

        /// <summary>
        /// 내리막에서 비탈 벽에 붙은 뒤 벽에서 조금씩 멀어지는 쪽으로 걸어도 멈추지 않는다.
        /// </summary>
        /// <param name="awayDegrees">벽과 나란한 방향에서 벽 반대쪽으로 튼 각도 (도)</param>
        [TestCase(0f)]
        [TestCase(5f)]
        public void WalksDownhillAwayFromSlopedWall(float awayDegrees)
        {
            UsePlayerBody();
            Quaternion rotation = Quaternion.Euler(20f, 0f, 0f);
            CreateBox(rotation * new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 60f), rotation);
            CreateSlopedWall();
            Tick(new Vector3(1f, 0f, 1f).normalized, 40);
            float wallOffset = Offset().z;

            Tick(Quaternion.Euler(0f, -awayDegrees, 0f) * Vector3.forward, 100);

            Assert.That(Offset().z - wallOffset, Is.GreaterThan(6f), "20도 내리막에서 비탈 벽에서 조금씩 멀어지며 걷다 멈췄다");
        }

        /// <summary>
        /// 단 옆의 내리막에서 단에서 조금씩 멀어지는 쪽으로 걸어도 멈추지 않는다.
        /// </summary>
        /// <param name="awayDegrees">단과 나란한 방향에서 단 반대쪽으로 튼 각도 (도)</param>
        [TestCase(0f)]
        [TestCase(1f)]
        [TestCase(3f)]
        public void WalksDownhillAwayFromLedge(float awayDegrees)
        {
            UsePlayerBody();
            CreateDownhillBesideLedge();
            _storage.positions.values[0].current = ORIGIN + Vector3.left * 0.05f;

            Tick(Quaternion.Euler(0f, -awayDegrees, 0f) * Vector3.forward, 100);

            Assert.That(Offset().z, Is.GreaterThan(8f), "단 옆의 10도 내리막에서 단에서 조금씩 멀어지며 걷다 멈췄다");
        }

        /// <summary>
        /// 옆면이 60도로 기운 가파른 계단을 내려가다 멈춰도 갇히지 않는다.
        /// </summary>
        /// <param name="rise">단 높이 (m)</param>
        /// <param name="tread">디딤 (m)</param>
        [TestCase(0.2f, 0.4f)]
        [TestCase(0.4f, 0.25f)]
        [TestCase(0.44f, 0.3f)]
        public void CanLeaveSteepSlantedStairsFromAnyPosition(float rise, float tread)
        {
            UsePlayerBody();
            CreateDescendingStairs(rise, tread, true);

            int trappedCount = 0;
            foreach (Vector3 descendDirection in new[] { Vector3.right, new Vector3(1f, 0f, 1f).normalized })
            {
                for (int startIndex = 0; startIndex < 10; startIndex++)
                {
                    _storage.positions.values[0].current = ORIGIN + Vector3.right * (1.5f + startIndex * 0.01f);
                    Tick(descendDirection, 40);
                    Vector3 stairPosition = _storage.positions.values[0].current;

                    // 열두 방향 가운데 가장 멀리 간 거리
                    float farthestDistance = 0f;
                    for (int directionIndex = 0; directionIndex < 12; directionIndex++)
                    {
                        _storage.positions.values[0].current = stairPosition;
                        Tick(Quaternion.Euler(0f, directionIndex * 30f, 0f) * Vector3.right, 20);
                        farthestDistance = Mathf.Max(farthestDistance, Vector3.Distance(_storage.positions.values[0].current, stairPosition));
                    }

                    if (farthestDistance < 0.5f)
                    {
                        trappedCount++;
                    }
                }
            }

            Assert.That(trappedCount, Is.EqualTo(0), "옆면이 기운 계단을 20번 내려가는 동안 어느 방향으로도 움직이지 못하게 갇힌 횟수");
        }

        /// <summary>
        /// 낭떠러지를 걸어서 넘으면 떨어져 아래 땅에 서고, 공중에서도 걷는 속도로 나아간다.
        /// </summary>
        [Test]
        public void FallsOffCliffAndLands()
        {
            UsePlayerBody();
            CreateCliff(3f);

            Tick(Vector3.right, 100);

            Assert.That(Offset().y, Is.EqualTo(-3f).Within(TOLERANCE), "낭떠러지를 넘어 3m 아래 땅에 서지 못했다");
            Assert.That(_storage.falls.values[0].speed, Is.EqualTo(0f), "땅에 섰는데 떨어지는 속도가 남아 있다");
            Assert.That(Offset().x, Is.EqualTo(10f).Within(0.2f), "떨어지는 동안 수평 속도가 달라졌다");
        }

        /// <summary>
        /// 낭떠러지를 얼마나 넘어 키를 놓아도 모서리에 얹히지 않고 떨어진다.
        /// </summary>
        /// <param name="overDistance">낭떠러지 끝을 넘은 거리 (m)</param>
        /// <param name="angleDegrees">낭떠러지로 똑바로 가는 방향에서 옆으로 튼 각도 (도)</param>
        [Test]
        public void SlidesOffCliffEdgeWhenReleased(
            [Values(0.01f, 0.05f, 0.1f, 0.2f, 0.3f, 0.45f, 0.6f)] float overDistance,
            [Values(0f, 30f, 60f)] float angleDegrees)
        {
            UsePlayerBody();
            CreateCliff(3f);
            Vector3 direction = Quaternion.Euler(0f, angleDegrees, 0f) * Vector3.right;
            _storage.positions.values[0].current = ORIGIN + Vector3.right * (2f + overDistance) - direction * 0.1f;
            Tick(direction, 1);

            Tick(Vector3.zero, 150);

            Assert.That(Offset().y, Is.EqualTo(-3f).Within(TOLERANCE), "낭떠러지 모서리에 얹힌 채 멈췄다");
        }

        /// <summary>
        /// 최대 경사보다 가파른 비탈 위에서는 미끄러져 내려가 아래 땅에 선다.
        /// </summary>
        /// <param name="slopeDegrees">비탈의 기울기 (도)</param>
        [TestCase(48f)]
        [TestCase(55f)]
        [TestCase(70f)]
        public void SlidesDownSteepSlope(float slopeDegrees)
        {
            UsePlayerBody();
            CreateFloor();
            CreateRamp(slopeDegrees);
            float height = 1.5f * Mathf.Tan(slopeDegrees * Mathf.Deg2Rad);
            _storage.positions.values[0].current = ORIGIN + new Vector3(3.5f, height + 1f, 0f);

            Tick(Vector3.zero, 200);

            Assert.That(Offset().y, Is.EqualTo(0f).Within(TOLERANCE), "가파른 비탈에서 아래 땅까지 미끄러져 내려오지 못했다");
            Assert.That(Offset().x, Is.LessThan(2f + TOLERANCE));
        }

        /// <summary>
        /// 계단을 어느 각도로 어디까지 내려가다 키를 놓아도, 설정 속도를 넘지 않고 발이 땅에 닿아 선다.
        /// </summary>
        /// <param name="rise">단 높이 (m)</param>
        /// <param name="tread">디딤 (m)</param>
        /// <param name="hasSlantedSides">옆면이 60도로 기울었으면 true, 수직이면 false</param>
        [TestCase(0.2f, 0.4f, false)]
        [TestCase(0.2f, 0.4f, true)]
        [TestCase(0.3f, 0.3f, false)]
        [TestCase(0.3f, 0.3f, true)]
        [TestCase(0.4f, 0.25f, false)]
        [TestCase(0.4f, 0.25f, true)]
        [TestCase(0.44f, 0.3f, false)]
        [TestCase(0.44f, 0.3f, true)]
        [TestCase(0.45f, 0.45f, false)]
        [TestCase(0.6f, 0.5f, false)]
        [TestCase(0.6f, 0.5f, true)]
        public void StandsOnStairsWhenReleased(float rise, float tread, bool hasSlantedSides)
        {
            UsePlayerBody();
            CreateDescendingStairs(rise, tread, hasSlantedSides);

            // 한 틱에 수평으로 가장 멀리 나아간 거리와, 발이 뜬 채 멈춘 횟수
            float advance = 0f;
            int floatingCount = 0;
            for (float angleDegrees = 0f; angleDegrees <= 75f; angleDegrees += 15f)
            {
                Vector3 direction = Quaternion.Euler(0f, -angleDegrees, 0f) * Vector3.right;
                for (int tickCount = 2; tickCount <= 40; tickCount += 2)
                {
                    PlaceAt(new Vector3(1.83f, 0f, -5f));
                    for (int tickIndex = 0; tickIndex < tickCount + 60; tickIndex++)
                    {
                        Vector3 previousOffset = Offset();
                        Tick(tickIndex < tickCount ? direction : Vector3.zero, 1);
                        Vector3 movement = Offset() - previousOffset;
                        advance = Mathf.Max(advance, new Vector2(movement.x, movement.z).magnitude);
                    }

                    if (FootHeight() > TOLERANCE || _storage.falls.values[0].speed > 0f)
                    {
                        floatingCount++;
                    }
                }
            }

            Assert.That(advance, Is.LessThan(0.101f), $"한 틱에 설정 속도(0.1m)보다 멀리 나아갔다. 발이 뜬 채 멈춘 횟수는 {floatingCount}");
            Assert.That(floatingCount, Is.EqualTo(0), "120번 가운데 발이 뜬 채 멈추거나 계속 떨어지는 횟수");
        }

        /// <summary>
        /// 내리막 옆의 단이나 비탈 벽에서 어느 각도로 걸어도 막히지 않고, 키를 놓으면 발이 땅에 닿아 선다.
        /// </summary>
        /// <param name="hasSlopedWall">옆이 60도 비탈 벽이면 true, 평평한 단이면 false</param>
        /// <param name="awayDegrees">나란한 방향에서 벽이나 단의 반대쪽으로 튼 각도 (도). 음수면 벽이나 단 쪽이다</param>
        [Test]
        public void WalksDownhillBesideObstacleAtAnyAngle(
            [Values] bool hasSlopedWall,
            [Values(-30f, -10f, -3f, -1f, 0f, 1f, 3f, 5f, 10f, 20f)] float awayDegrees)
        {
            UsePlayerBody();
            if (hasSlopedWall)
            {
                Quaternion rotation = Quaternion.Euler(20f, 0f, 0f);
                CreateBox(rotation * new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 60f), rotation);
                CreateSlopedWall();
                Tick(new Vector3(1f, 0f, 1f).normalized, 40);
            }
            else
            {
                CreateDownhillBesideLedge();
                PlaceAt(Vector3.left * 0.05f);
            }

            float startOffset = Offset().z;
            Tick(Quaternion.Euler(0f, -awayDegrees, 0f) * Vector3.forward, 60);
            float walkedDistance = Offset().z - startOffset;
            Tick(Vector3.zero, 60);

            Assert.That(walkedDistance, Is.GreaterThan(4f), "내리막을 걷다 막혔다");
            Assert.That(FootHeight(), Is.LessThan(TOLERANCE), "키를 놓았는데 발이 뜬 채 멈췄다");
        }

        /// <summary>
        /// 평지에 있는, 양 끝이 막힌 깊은 틈 위에서 멈춰도 걸어서 나올 수 있다.
        /// </summary>
        /// <param name="width">틈의 폭 (m). 몸 지름은 1.2m다</param>
        [TestCase(0.2f)]
        [TestCase(0.4f)]
        [TestCase(0.6f)]
        [TestCase(0.9f)]
        [TestCase(1.1f)]
        public void WalksOutOfNarrowClosedPit(float width)
        {
            UsePlayerBody();
            CreateClosedPit(width);
            PlaceAt(Vector3.right * 1.5f);
            Tick(Vector3.right, Mathf.RoundToInt((0.5f + width * 0.5f) / (SPEED * Time.fixedDeltaTime)));
            Tick(Vector3.zero, 60);
            Vector3 stoppedOffset = Offset();

            float walkedDistance = 0f;
            for (float angleDegrees = 0f; angleDegrees < 360f; angleDegrees += 45f)
            {
                PlaceAt(stoppedOffset);
                Tick(Quaternion.Euler(0f, angleDegrees, 0f) * Vector3.right, 60);
                Vector3 movement = Offset() - stoppedOffset;
                walkedDistance = Mathf.Max(walkedDistance, new Vector2(movement.x, movement.z).magnitude);
            }

            Assert.That(walkedDistance, Is.GreaterThan(2f), $"여덟 방향으로 걸어도 틈에서 나오지 못했다. 멈춘 발 높이는 {stoppedOffset.y}m");
        }

        /// <summary>
        /// 몸 지름보다 좁은 깊은 틈은 어느 각도로 걸어도 발 높이를 지키며 건너가고, 틈 위에서 멈춰도 그대로 선다.
        /// </summary>
        /// <param name="width">틈의 폭 (m)</param>
        /// <param name="angleDegrees">틈을 똑바로 건너는 방향에서 튼 각도 (도)</param>
        [Test]
        public void CrossesNarrowPit(
            [Values(0.2f, 0.4f, 0.6f, 0.9f, 1.1f, 1.18f)] float width,
            [Values(0f, 11f, 30f, 45f)] float angleDegrees)
        {
            UsePlayerBody();
            CreateClosedPit(width);
            Vector3 direction = Quaternion.Euler(0f, angleDegrees, 0f) * Vector3.right;
            PlaceAt(new Vector3(1.5f, 0f, 0f));

            float lowestHeight = 0f;
            for (int tickIndex = 0; tickIndex < 40; tickIndex++)
            {
                Tick(direction, 1);
                Vector3 walkedOffset = Offset();
                Tick(Vector3.zero, 10);
                lowestHeight = Mathf.Min(lowestHeight, Offset().y);
                Assert.That(Vector3.Distance(Offset(), walkedOffset), Is.LessThan(TOLERANCE), "틈 위에서 멈췄는데 움직였다");
            }

            Assert.That(lowestHeight, Is.GreaterThan(-TOLERANCE), "틈으로 내려갔다");
            Assert.That(Offset().x, Is.GreaterThan(2f + width), "틈을 건너지 못했다");
        }

        /// <summary>
        /// 위에서 떨어져도 좁은 틈에 빠지지 않고 윗면 높이에 선다.
        /// </summary>
        /// <param name="width">틈의 폭 (m)</param>
        /// <param name="height">떨어지기 시작하는 높이 (m)</param>
        [Test]
        public void LandsOnNarrowPit([Values(0.4f, 0.9f, 1.1f)] float width, [Values(0.3f, 3f, 30f)] float height)
        {
            UsePlayerBody();
            CreateClosedPit(width);
            PlaceAt(new Vector3(2f + width * 0.5f, height, 0f));

            Tick(Vector3.zero, 200);

            Assert.That(Offset().y, Is.EqualTo(0f).Within(TOLERANCE), "좁은 틈으로 떨어졌다");
            Assert.That(_storage.falls.values[0].speed, Is.EqualTo(0f));
        }

        /// <summary>
        /// 몸이 들어가는 넓은 틈에는 바닥까지 떨어진다.
        /// </summary>
        /// <param name="width">틈의 폭 (m)</param>
        [TestCase(1.5f)]
        [TestCase(2f)]
        public void FallsIntoWidePit(float width)
        {
            UsePlayerBody();
            CreateClosedPit(width);
            PlaceAt(new Vector3(2f + width * 0.5f, 0f, 0f));

            Tick(Vector3.zero, 100);

            Assert.That(Offset().y, Is.EqualTo(-3f).Within(TOLERANCE), "넓은 틈의 바닥까지 떨어지지 않았다");
        }

        /// <summary>
        /// 안쪽으로 꺾인 낭떠러지 모서리는 대각선 양쪽에 땅이 있어도 좁은 틈으로 보지 않아, 윗면 높이에 서지 않는다.
        /// </summary>
        /// <param name="overDistance">두 모서리에서 각각 떨어진 거리 (m)</param>
        /// <param name="rotationDegrees">지형을 돌린 각도 (도)</param>
        [Test]
        public void DoesNotStandOverInnerCliffCorner(
            [Values(0.05f, 0.1f, 0.2f, 0.3f, 0.45f, 0.6f)] float overDistance,
            [Values(0f, 10f, 22.5f, 45f)] float rotationDegrees)
        {
            UsePlayerBody();
            Quaternion rotation = Quaternion.Euler(0f, rotationDegrees, 0f);
            CreateBox(rotation * new Vector3(-10f, -5f, 0f), new Vector3(20f, 10f, 40f), rotation);
            CreateBox(rotation * new Vector3(10f, -5f, -10f), new Vector3(20f, 10f, 20f), rotation);
            CreateBox(new Vector3(0f, -3.5f, 0f), new Vector3(60f, 1f, 60f), Quaternion.identity);
            PlaceAt(rotation * new Vector3(overDistance, 0f, overDistance));

            Tick(Vector3.zero, 150);

            Assert.That(Offset().y, Is.LessThan(-0.3f), "안쪽 모서리에서 윗면 높이의 공중에 섰다");
        }

        /// <summary>
        /// 안쪽으로 꺾인 낭떠러지 모서리에서 멈추면, 두 모서리 사이에 걸리지 않고 아래 땅까지 떨어진다.
        /// </summary>
        /// <param name="cornerDegrees">두 낭떠러지 사이의 빈 곳의 각도 (도)</param>
        /// <param name="overDistance">꺾인 곳에서 빈 곳의 가운데로 떨어진 거리 (m)</param>
        /// <param name="sideDistance">가운데에서 한쪽으로 치우친 거리 (m)</param>
        [Test]
        public void FallsAtInnerCliffCorner(
            [Values(90f, 120f, 150f)] float cornerDegrees,
            [Values(0.1f, 0.3f, 0.6f, 0.8f)] float overDistance,
            [Values(-0.05f, 0f, 0.02f)] float sideDistance)
        {
            UsePlayerBody();
            CreateInnerCliffCorner(cornerDegrees);
            PlaceAt(new Vector3(overDistance, 0f, sideDistance));

            Tick(Vector3.zero, 200);

            Assert.That(Offset().y, Is.EqualTo(-3f).Within(TOLERANCE), "안쪽 모서리에 걸린 채 멈췄다");
        }

        /// <summary>
        /// 땅 끝과 높은 벽 사이의 좁고 막힌 도랑으로 걸어가 멈춰도 걸어서 나올 수 있다.
        /// </summary>
        /// <param name="width">도랑의 폭 (m)</param>
        [TestCase(0.5f)]
        [TestCase(0.9f)]
        public void WalksOutOfDitchBesideWall(float width)
        {
            UsePlayerBody();
            CreateDitch(width, 5f);
            PlaceAt(Vector3.right * 1.2f);
            Tick(Vector3.right, 40);
            Tick(Vector3.zero, 60);

            Assert.That(FindWalkedDistance(), Is.GreaterThan(2f), $"벽 옆의 도랑에서 나오지 못했다. 멈춘 발 높이는 {Offset().y}m");
        }

        /// <summary>
        /// 건너편이 높은, 좁고 막힌 도랑 위에서 멈춰도 걸어서 나올 수 있다.
        /// </summary>
        /// <param name="oppositeHeight">건너편 땅의 높이 (m). 턱 높이는 0.45m다</param>
        /// <param name="overDistance">땅 끝을 넘은 거리 (m)</param>
        [Test]
        public void WalksOutOfDitchBelowHigherGround([Values(0.3f, 0.52f)] float oppositeHeight, [Values(0.1f, 0.28f, 0.45f)] float overDistance)
        {
            UsePlayerBody();
            CreateDitch(0.9f, oppositeHeight);
            PlaceAt(Vector3.right * (2f + overDistance));
            Tick(Vector3.zero, 60);

            Assert.That(FindWalkedDistance(), Is.GreaterThan(2f), $"건너편이 높은 도랑에서 나오지 못했다. 멈춘 발 높이는 {Offset().y}m");
        }

        /// <summary>
        /// 벽에서 끝나는 좁은 틈 위에, 벽에 붙어 멈춰도 걸어서 나올 수 있다.
        /// </summary>
        /// <param name="wallDistance">몸의 중심과 벽 사이의 거리 (m)</param>
        [TestCase(0.62f)]
        [TestCase(0.75f)]
        public void WalksOutOfPitEndingAtWall(float wallDistance)
        {
            UsePlayerBody();
            CreatePitEndingAtWall();
            PlaceAt(new Vector3(2.5f, 0f, 1f - wallDistance));
            Tick(Vector3.zero, 60);

            Assert.That(FindWalkedDistance(), Is.GreaterThan(2f), $"벽에서 끝나는 틈에서 나오지 못했다. 멈춘 발 높이는 {Offset().y}m");
        }

        /// <summary>
        /// 낭떠러지로 열린 좁은 틈에서 멈추면, 윗면 높이에 서거나 아래 땅까지 떨어진다.
        /// </summary>
        /// <param name="insideDistance">열린 끝에서 안쪽으로 들어온 거리 (m)</param>
        [TestCase(0.1f)]
        [TestCase(0.4f)]
        [TestCase(0.6f)]
        [TestCase(1f)]
        public void DoesNotHangNearOpenEndOfPit(float insideDistance)
        {
            UsePlayerBody();
            CreateBox(new Vector3(-8f, -5f, -10f), new Vector3(20f, 10f, 20f), Quaternion.identity);
            CreateBox(new Vector3(13f, -5f, -10f), new Vector3(20f, 10f, 20f), Quaternion.identity);
            CreateBox(new Vector3(0f, -3.5f, 0f), new Vector3(60f, 1f, 60f), Quaternion.identity);
            PlaceAt(new Vector3(2.5f, 0f, -insideDistance));

            Tick(Vector3.zero, 200);

            Assert.That(Offset().y, Is.EqualTo(0f).Within(TOLERANCE).Or.EqualTo(-3f).Within(TOLERANCE), "열린 틈의 모서리에 걸린 채 멈췄다");
        }

        /// <summary>
        /// 옆면이 가파르게 기운 V자 틈의 어느 자리에서 멈춰도 걸어서 나올 수 있다.
        /// </summary>
        /// <param name="overDistance">틈의 한쪽 끝을 넘은 거리 (m)</param>
        [TestCase(0.05f)]
        [TestCase(0.1f)]
        [TestCase(0.2f)]
        [TestCase(0.3f)]
        public void WalksOutOfSteepSidedPit(float overDistance)
        {
            UsePlayerBody();
            CreateSteepSidedPit();
            PlaceAt(Vector3.right * (2f + overDistance));
            Tick(Vector3.zero, 60);

            Assert.That(FindWalkedDistance(), Is.GreaterThan(2f), $"V자 틈에서 나오지 못했다. 멈춘 발 높이는 {Offset().y}m");
        }

        /// <summary>
        /// 비탈을 따라 난 깊은 좁은 틈을 오르막으로 비스듬히 건널 수 있다.
        /// </summary>
        /// <param name="slopeDegrees">비탈의 기울기 (도)</param>
        [TestCase(0f)]
        [TestCase(20f)]
        public void CrossesPitAlongSlopeUphill(float slopeDegrees)
        {
            UsePlayerBody();
            Quaternion rotation = Quaternion.Euler(-slopeDegrees, 0f, 0f);
            CreatePit(0.8f, 3f, 3f, rotation);
            PlaceAt(rotation * new Vector3(1.9f, 0f, -1f));

            Tick(Quaternion.Euler(0f, 30f, 0f) * Vector3.forward, 70);

            Assert.That(Offset().x, Is.GreaterThan(3.5f), $"비탈을 따라 난 틈을 건너지 못했다. 발 위치는 {Offset()}");
        }

        /// <summary>
        /// 턱 높이와 비슷한 깊이의 좁은 구덩이에서 멈춰도 걸어서 나올 수 있다.
        /// </summary>
        /// <param name="depth">구덩이의 깊이 (m). 턱 높이는 0.45m다</param>
        [TestCase(0.44f)]
        [TestCase(0.46f)]
        [TestCase(0.48f)]
        public void WalksOutOfPitAsDeepAsStep(float depth)
        {
            UsePlayerBody();
            CreatePit(0.9f, 2f, depth, Quaternion.identity);
            PlaceAt(Vector3.right * 2.45f);
            Tick(Vector3.zero, 60);

            Assert.That(FindWalkedDistance(), Is.GreaterThan(2f), $"깊이 {depth}m의 구덩이에서 나오지 못했다. 멈춘 발 높이는 {Offset().y}m");
        }

        /// <summary>
        /// 빠르게 떨어져 좁은 틈에 설 때, 옆에 있는 높은 상자와 겹치지 않는다.
        /// </summary>
        [Test]
        public void DoesNotOverlapObstacleWhenLandingOnNarrowPit()
        {
            UsePlayerBody();
            CreateClosedPit(0.4f);
            CreateBox(new Vector3(3f, 0.45f, 0f), new Vector3(1f, 0.9f, 4f), Quaternion.identity);

            int overlapCount = 0;
            for (int heightIndex = 0; heightIndex < 12; heightIndex++)
            {
                PlaceAt(new Vector3(2.2f, 40f + heightIndex * 0.05f, 0f));
                Tick(Vector3.zero, 200);
                if (ObstacleQueryUtility.IsOverlapping(
                        _storage.positions.values[0].current, 0.55f,
                        in _storage.bodyShapeSettings.values[0], in _storage.walkableGroundSettings.values[0], in _terrainLayer))
                {
                    overlapCount++;
                }
            }

            Assert.That(overlapCount, Is.EqualTo(0), "12번 가운데 틈 옆의 상자와 겹친 채 선 횟수");
        }

        /// <summary>
        /// 턱 높이가 0에 가까워도 좁고 막힌 틈 위에서 멈춘 뒤 걸어서 나올 수 있다.
        /// </summary>
        /// <param name="stepHeight">턱 높이 (m)</param>
        [TestCase(0f)]
        [TestCase(0.01f)]
        [TestCase(0.45f)]
        public void WalksOutOfPitWithLowStepHeight(float stepHeight)
        {
            UsePlayerBody();
            _storage.walkableGroundSettings.values[0].stepHeight = stepHeight;
            CreateClosedPit(0.4f);
            PlaceAt(Vector3.right * 2.2f);
            Tick(Vector3.zero, 60);

            Assert.That(FindWalkedDistance(), Is.GreaterThan(2f), $"턱 높이 {stepHeight}m로 틈에서 나오지 못했다. 멈춘 발 높이는 {Offset().y}m");
        }

        /// <summary>
        /// 가파른 비탈의 맨 위쪽 면에 발이 닿은 채 놓여도 아래 땅까지 미끄러져 내려온다.
        /// </summary>
        /// <param name="slopeDegrees">비탈의 기울기 (도)</param>
        [TestCase(50f)]
        [TestCase(55f)]
        [TestCase(70f)]
        public void SlidesFromTopOfSteepSlope(float slopeDegrees)
        {
            UsePlayerBody();
            CreateSteepSlopeBelowFlatTop(slopeDegrees);
            Physics.SyncTransforms();

            int standingCount = 0;
            for (int placeIndex = 1; placeIndex <= 30; placeIndex++)
            {
                Vector3 above = ORIGIN + new Vector3(2f + placeIndex * 0.01f, 1f, 0f);
                Assert.That(Physics.Raycast(above, Vector3.down, out RaycastHit hit, 10f, _terrainLayer.layers), Is.True);
                PlaceAt(hit.point - ORIGIN);
                Tick(Vector3.zero, 150);
                if (Offset().y > -3f + TOLERANCE)
                {
                    standingCount++;
                }
            }

            Assert.That(standingCount, Is.EqualTo(0), "30곳 가운데 가파른 면 위에 선 채 미끄러지지 않은 횟수");
        }

        /// <summary>
        /// 가파른 비탈을 미끄러지다 위로 걷고 키를 놓으면, 윗면에 올라서거나 아래 땅까지 내려온다.
        /// </summary>
        [Test]
        public void DoesNotStandOnSteepSlopeAfterWalkingUp()
        {
            UsePlayerBody();
            CreateSteepSlopeBelowFlatTop(55f);

            int standingCount = 0;
            for (int downTickCount = 1; downTickCount <= 12; downTickCount++)
            {
                for (int upTickCount = 1; upTickCount <= 6; upTickCount++)
                {
                    PlaceAt(Vector3.right * 1.93f);
                    Tick(Vector3.right, downTickCount);
                    Tick(Vector3.left, upTickCount);
                    Tick(Vector3.zero, 150);
                    if (Offset().y > -3f + TOLERANCE && Offset().y < -TOLERANCE)
                    {
                        standingCount++;
                    }
                }
            }

            Assert.That(standingCount, Is.EqualTo(0), "72번 가운데 가파른 면 위에 선 채 미끄러지지 않은 횟수");
        }

        /// <summary>
        /// 가파른 비탈의 윗면 끝을 살짝 넘어도, 위로 걷는 동안은 윗면으로 돌아온다.
        /// </summary>
        /// <param name="slopeDegrees">비탈의 기울기 (도)</param>
        [TestCase(50f)]
        [TestCase(55f)]
        [TestCase(70f)]
        public void ReturnsToTopOfSteepSlopeByWalkingUp(float slopeDegrees)
        {
            UsePlayerBody();
            CreateSteepSlopeBelowFlatTop(slopeDegrees);
            PlaceAt(Vector3.right * 1.93f);
            Tick(Vector3.right, 5);

            Tick(Vector3.left, 40);

            Assert.That(Offset().y, Is.EqualTo(0f).Within(TOLERANCE), "윗면 끝을 0.43m 넘은 뒤 위로 걸어도 윗면에 돌아오지 못했다");
        }

        /// <summary>
        /// 턱 높이가 낮아도 낭떠러지 모서리에서 멈추면 아래 땅까지 떨어진다.
        /// </summary>
        /// <param name="stepHeight">턱 높이 (m)</param>
        /// <param name="overDistance">낭떠러지 끝을 넘은 거리 (m)</param>
        [Test]
        public void SlidesOffCliffEdgeWithLowStepHeight(
            [Values(0f, 0.01f, 0.02f, 0.05f, 0.1f)] float stepHeight,
            [Values(0.01f, 0.1f, 0.3f, 0.55f)] float overDistance)
        {
            UsePlayerBody();
            _storage.walkableGroundSettings.values[0].stepHeight = stepHeight;
            CreateCliff(3f);
            PlaceAt(Vector3.right * (2f + overDistance));

            Tick(Vector3.zero, 200);

            Assert.That(Offset().y, Is.EqualTo(-3f).Within(TOLERANCE), "턱 높이가 낮을 때 낭떠러지 모서리에 얹힌 채 멈췄다");
        }

        /// <summary>
        /// 턱 높이가 낮아도 가파른 비탈에서 아래 땅까지 미끄러져 내려온다.
        /// </summary>
        /// <param name="stepHeight">턱 높이 (m)</param>
        /// <param name="slopeDegrees">비탈의 기울기 (도)</param>
        [Test]
        public void SlidesDownSteepSlopeWithLowStepHeight(
            [Values(0f, 0.01f, 0.02f, 0.05f, 0.1f)] float stepHeight,
            [Values(50f, 60f, 70f)] float slopeDegrees)
        {
            UsePlayerBody();
            _storage.walkableGroundSettings.values[0].stepHeight = stepHeight;
            CreateSteepSlopeBelowFlatTop(slopeDegrees);
            PlaceAt(new Vector3(2.5f, 1f, 0f));

            Tick(Vector3.zero, 200);

            Assert.That(Offset().y, Is.EqualTo(-3f).Within(0.05f), "턱 높이가 낮을 때 가파른 비탈에서 멈췄다");
        }

        /// <summary>
        /// 턱 높이가 0이어도 낭떠러지 모서리에 얹힌 채 멈추지 않고 떨어진다.
        /// </summary>
        [Test]
        public void SlidesOffCliffEdgeWithoutStepHeight()
        {
            UsePlayerBody();
            _storage.walkableGroundSettings.values[0].stepHeight = 0f;
            CreateCliff(3f);
            PlaceAt(Vector3.right * 2.3f);

            Tick(Vector3.zero, 150);

            Assert.That(Offset().y, Is.EqualTo(-3f).Within(TOLERANCE), "턱 높이가 0일 때 낭떠러지 모서리에 얹힌 채 멈췄다");
        }

        // x가 2인 곳에서 시작하는 깊이 3m의 틈. z 방향의 양 끝은 2m 떨어진 곳에서 막힌다
        private void CreateClosedPit(float width)
        {
            CreateBox(new Vector3(-8f, -5f, 0f), new Vector3(20f, 10f, 40f), Quaternion.identity);
            CreateBox(new Vector3(12f + width, -5f, 0f), new Vector3(20f, 10f, 40f), Quaternion.identity);
            CreateBox(new Vector3(2f + width * 0.5f, -5f, 12f), new Vector3(width, 10f, 20f), Quaternion.identity);
            CreateBox(new Vector3(2f + width * 0.5f, -5f, -12f), new Vector3(width, 10f, 20f), Quaternion.identity);
            CreateBox(new Vector3(2f + width * 0.5f, -3.5f, 0f), new Vector3(width, 1f, 4f), Quaternion.identity);
        }

        // x가 2인 곳에서 평평한 윗면이 끝나고, 3m 아래 땅까지 가파른 비탈이 이어진다
        private void CreateSteepSlopeBelowFlatTop(float slopeDegrees)
        {
            CreateCliff(3f);
            Quaternion rotation = Quaternion.Euler(0f, 0f, -slopeDegrees);
            CreateBox(new Vector3(2f, 0f, 0f) + rotation * new Vector3(2.5f, -0.5f, 0f), new Vector3(5f, 1f, 40f), rotation);
        }

        // 원점에서 x 방향으로 벌어지는 빈 곳을 낭떠러지 두 개가 둘러싼다. 아래 땅은 3m 아래에 있다
        private void CreateInnerCliffCorner(float cornerDegrees)
        {
            CreateBox(new Vector3(0f, -3.5f, 0f), new Vector3(60f, 1f, 60f), Quaternion.identity);
            for (int sideIndex = -1; sideIndex <= 1; sideIndex += 2)
            {
                // 낭떠러지의 한 면이 원점을 지나고, 빈 곳의 반대쪽으로 10m 두껍다
                Quaternion rotation = Quaternion.Euler(0f, sideIndex * cornerDegrees * 0.5f, 0f);
                CreateBox(rotation * new Vector3(0f, -5f, -sideIndex * 5f), new Vector3(40f, 10f, 10f), rotation);
            }
        }

        // 지금 자리에서 여덟 방향으로 걸어 보고 가장 멀리 간 수평 거리를 구한다. 끝나면 처음 자리로 돌아온다
        private float FindWalkedDistance()
        {
            Vector3 startOffset = Offset();
            float walkedDistance = 0f;
            for (float angleDegrees = 0f; angleDegrees < 360f; angleDegrees += 45f)
            {
                PlaceAt(startOffset);
                Tick(Quaternion.Euler(0f, angleDegrees, 0f) * Vector3.right, 60);
                Vector3 movement = Offset() - startOffset;
                walkedDistance = Mathf.Max(walkedDistance, new Vector2(movement.x, movement.z).magnitude);
            }

            PlaceAt(startOffset);
            return walkedDistance;
        }

        // x가 2인 곳에서 시작하는 깊이 3m의 도랑. 건너편은 도랑 바닥까지 하나로 이어진 상자다. z 방향의 양 끝은 1m 떨어진 곳에서 막힌다
        private void CreateDitch(float width, float oppositeHeight)
        {
            CreateBox(new Vector3(-8f, -5f, 0f), new Vector3(20f, 10f, 40f), Quaternion.identity);
            CreateBox(
                new Vector3(12f + width, (oppositeHeight - 10f) * 0.5f, 0f), new Vector3(20f, oppositeHeight + 10f, 40f), Quaternion.identity);
            CreateBox(new Vector3(2f + width * 0.5f, -5f, 11f), new Vector3(width, 10f, 20f), Quaternion.identity);
            CreateBox(new Vector3(2f + width * 0.5f, -5f, -11f), new Vector3(width, 10f, 20f), Quaternion.identity);
            CreateBox(new Vector3(2f + width * 0.5f, -3.5f, 0f), new Vector3(width, 1f, 2f), Quaternion.identity);
        }

        // x가 2인 곳에서 시작하는 폭 1m, 깊이 3m의 틈. z가 1인 곳에서 틈 바닥까지 하나로 이어진 벽에 막히고, -1인 곳에서도 막힌다
        private void CreatePitEndingAtWall()
        {
            CreateBox(new Vector3(-8f, -5f, -9f), new Vector3(20f, 10f, 20f), Quaternion.identity);
            CreateBox(new Vector3(13f, -5f, -9f), new Vector3(20f, 10f, 20f), Quaternion.identity);
            CreateBox(new Vector3(2.5f, -5f, -11f), new Vector3(1f, 10f, 20f), Quaternion.identity);
            CreateBox(new Vector3(2.5f, -3.5f, 0f), new Vector3(1f, 1f, 2f), Quaternion.identity);
            CreateBox(new Vector3(2.5f, -2.5f, 6f), new Vector3(60f, 15f, 10f), Quaternion.identity);
        }

        // x가 2인 곳에서 시작하는 틈을 원점에서 돌려 만든다. z 방향의 양 끝은 endDistance에서 막힌다
        private void CreatePit(float width, float endDistance, float depth, Quaternion rotation)
        {
            CreateBox(rotation * new Vector3(-8f, -5f, 0f), new Vector3(20f, 10f, 40f), rotation);
            CreateBox(rotation * new Vector3(12f + width, -5f, 0f), new Vector3(20f, 10f, 40f), rotation);
            CreateBox(rotation * new Vector3(2f + width * 0.5f, -5f, endDistance + 10f), new Vector3(width, 10f, 20f), rotation);
            CreateBox(rotation * new Vector3(2f + width * 0.5f, -5f, -endDistance - 10f), new Vector3(width, 10f, 20f), rotation);
            CreateBox(rotation * new Vector3(2f + width * 0.5f, -depth - 0.5f, 0f), new Vector3(width, 1f, endDistance * 2f), rotation);
        }

        // x가 2인 곳에서 시작하는, 윗폭 0.6m에 옆면이 70도인 V자 틈. z 방향의 양 끝은 1m 떨어진 곳에서 막힌다
        private void CreateSteepSidedPit()
        {
            CreatePit(0.6f, 1f, 3f, Quaternion.identity);
            Quaternion rotation = Quaternion.Euler(0f, 0f, -70f);
            CreateBox(new Vector3(2f, 0f, 0f) + rotation * new Vector3(0.5f, -0.5f, 0f), new Vector3(1f, 1f, 2f), rotation);
            Quaternion oppositeRotation = Quaternion.Euler(0f, 0f, 70f);
            CreateBox(new Vector3(2.6f, 0f, 0f) + oppositeRotation * new Vector3(-0.5f, -0.5f, 0f), new Vector3(1f, 1f, 2f), oppositeRotation);
        }

        // 떨어지던 속도를 지우고 위치를 옮긴다
        private void PlaceAt(Vector3 offset)
        {
            _storage.positions.values[0].current = ORIGIN + offset;
            _storage.falls.values[0].speed = 0f;
        }

        // 발과 그 아래 땅 사이의 거리
        private float FootHeight()
        {
            Vector3 position = _storage.positions.values[0].current;
            return Physics.Raycast(position + Vector3.up * 0.05f, Vector3.down, out RaycastHit hit, 100f, _terrainLayer.layers)
                ? hit.distance - 0.05f
                : 100f;
        }

        private void Tick(Vector3 direction, int tickCount)
        {
            Physics.SyncTransforms();
            _storage.velocities.values[0].value = direction * SPEED;
            for (int tickIndex = 0; tickIndex < tickCount; tickIndex++)
            {
                SavePreviousPositionSystem.Tick(_storage.positions);
                MoveSystem.Tick(
                    _storage.velocities,
                    _storage.strideScales,
                    _storage.bodyShapeSettings,
                    _storage.walkableGroundSettings,
                    _storage.falls,
                    in _terrainLayer,
                    _storage.positions);
                FallSystem.Tick(
                    _storage.fallSettings,
                    _storage.landingSettings,
                    _storage.bodyShapeSettings,
                    _storage.walkableGroundSettings,
                    _storage.Generations,
                    in _terrainLayer,
                    _storage.falls,
                    _storage.moveLocks,
                    _storage.positions,
                    _landingRecords);
            }
        }

        private void CreateEntity(bool canFall)
        {
            EntityTemplate template = new EntityTemplate
            {
                position = new PositionComponent { previous = ORIGIN, current = ORIGIN },
                velocity = new VelocityComponent(),
                bodyShapeSetting = new BodyShapeSettingComponent { radius = RADIUS, height = 1.5f },
                walkableGroundSetting = new WalkableGroundSettingComponent { stepHeight = 0.3f, maximumSlopeDegrees = 45f }
            };
            if (canFall)
            {
                template.fallSetting = new FallSettingComponent { acceleration = 20f, maximumSpeed = 30f, slideSpeed = 5f };
                template.fall = new FallComponent();
            }

            _storage = new EntityStorage();
            _storage.CreateEntity(in template);
        }

        private Vector3 Offset()
        {
            return _storage.positions.values[0].current - ORIGIN;
        }

        private void CreateFloor()
        {
            CreateBox(new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 40f), Quaternion.identity);
        }

        // 윗면이 x = 2, y = 0에서 시작해 +X로 올라가는 경사로
        private void CreateRamp(float slopeDegrees)
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, slopeDegrees);
            Vector3 center = new Vector3(2f, 0f, 0f) + rotation * new Vector3(5f, -0.5f, 0f);
            CreateBox(center, new Vector3(10f, 1f, 20f), rotation);
        }

        // 리뷰할 때 PlayerDefinition 에셋에 있던 몸 크기
        private void UseLargeBody()
        {
            _storage.bodyShapeSettings.values[0] = new BodyShapeSettingComponent { radius = 0.6f, height = 3f };
        }

        // Z축과 나란하고 60도로 기운 벽. y = 0에서 표면이 x = 2에 있다
        private void CreateSlopedWall()
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, 60f);
            CreateBox(new Vector3(2f, 0f, 0f) + rotation * new Vector3(0f, -0.5f, 0f), new Vector3(30f, 1f, 40f), rotation);
        }

        // x = 2에서 시작해 올라가는 계단 다섯 단. 마지막 단은 길다
        private void CreateStairs(float rise, float tread, bool hasSlantedSides)
        {
            float sideWidth = hasSlantedSides ? rise / Mathf.Tan(60f * Mathf.Deg2Rad) : 0f;
            for (int stepIndex = 0; stepIndex < 5; stepIndex++)
            {
                Vector3 sideStart = new Vector3(2f + stepIndex * tread, stepIndex * rise, 0f);
                float topHeight = sideStart.y + rise;
                CreateBox(new Vector3(sideStart.x + sideWidth + 10f, topHeight * 0.5f, 0f), new Vector3(20f, topHeight, 20f), Quaternion.identity);
                if (hasSlantedSides)
                {
                    CreateStairSide(sideStart, rise, 60f);
                }
            }
        }

        // x = 2.05에서 시작해 내려가는 계단 다섯 단. 마지막 단은 길다. 한 틱에 0.1m씩 움직이는 발이 옆면의 0.05m 안쪽에 놓인다
        private void CreateDescendingStairs(float rise, float tread, bool hasSlantedSides)
        {
            for (int stepIndex = 0; stepIndex <= 5; stepIndex++)
            {
                float end = stepIndex < 5 ? 2.05f + stepIndex * tread : 20f;
                CreateBox(new Vector3((end - 10f) * 0.5f, -stepIndex * rise - 1f, 0f), new Vector3(end + 10f, 2f, 20f), Quaternion.identity);
                if (hasSlantedSides && stepIndex < 5)
                {
                    CreateStairSide(new Vector3(end, -stepIndex * rise, 0f), rise, -60f);
                }
            }
        }

        private void CreateStairSide(Vector3 start, float rise, float slopeDegrees)
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, slopeDegrees);
            float sideLength = rise / Mathf.Sin(60f * Mathf.Deg2Rad);
            CreateBox(start + rotation * new Vector3(sideLength * 0.5f, -0.05f, 0f), new Vector3(sideLength, 0.1f, 20f), rotation);
        }

        // 리뷰할 때의 플레이어 값. 반지름 0.6, 높이 2.4, 턱 높이 0.45
        private void UsePlayerBody()
        {
            _storage.bodyShapeSettings.values[0] = new BodyShapeSettingComponent { radius = 0.6f, height = 2.4f };
            _storage.walkableGroundSettings.values[0].stepHeight = 0.45f;
        }

        // X쪽으로 30도 기운 천장. 원점에 선 플레이어의 머리 쪽 반구와 0.05m 떨어져 있다
        private Plane CreateSlantedCeiling()
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, 150f);
            Vector3 normal = rotation * Vector3.up;
            Vector3 surfacePoint = new Vector3(0f, 1.8f, 0f) - normal * 0.65f;
            CreateBox(surfacePoint - normal * 0.5f, new Vector3(4f, 1f, 40f), rotation);
            return new Plane(normal, surfacePoint);
        }

        // 걷는 동안 한 틱에 -X로 가장 멀리 밀린 거리
        private float MeasureBackstep(Vector3 direction, int tickCount)
        {
            float backstep = 0f;
            for (int tickIndex = 0; tickIndex < tickCount; tickIndex++)
            {
                float previousOffset = Offset().x;
                Tick(direction, 1);
                backstep = Mathf.Max(backstep, previousOffset - Offset().x);
            }

            return backstep;
        }

        // 막힐 때까지 걸은 뒤, 계속 걷는 동안 X가 움직인 폭
        private float MeasureSwing(Vector3 direction)
        {
            Tick(direction, 100);
            float minimum = Offset().x;
            float maximum = minimum;
            for (int tickIndex = 0; tickIndex < 20; tickIndex++)
            {
                Tick(direction, 1);
                minimum = Mathf.Min(minimum, Offset().x);
                maximum = Mathf.Max(maximum, Offset().x);
            }

            return maximum - minimum;
        }

        // x < 0은 z = 0에서 y = 0이고 +Z로 내려가는 10도 내리막, x > 0은 윗면이 y = 0인 단
        private void CreateDownhillBesideLedge()
        {
            Quaternion rotation = Quaternion.Euler(10f, 0f, 0f);
            CreateBox(new Vector3(-5f, 0f, 0f) + rotation * new Vector3(0f, -0.5f, 0f), new Vector3(10f, 1f, 40f), rotation);
            CreateBox(new Vector3(5f, -5f, 0f), new Vector3(10f, 10f, 40f), Quaternion.identity);
        }

        // x = 2에서 0.4m 내려가는 수직 턱과, 그 앞에 60도로 누운 벽
        private void CreateDropInFrontOfSlopedWall()
        {
            CreateBox(new Vector3(-4f, -0.5f, 0f), new Vector3(12f, 1f, 40f), Quaternion.identity);
            CreateBox(new Vector3(7f, -0.9f, 0f), new Vector3(10f, 1f, 40f), Quaternion.identity);
            Quaternion rotation = Quaternion.Euler(0f, 0f, 60f);
            Vector3 normal = rotation * Vector3.up;
            // 발이 x = 2.05까지 갈 수 있는 벽. 낮은 바닥을 덮지 않게 y = 0쯤에서 시작한다
            Vector3 surfacePoint = new Vector3(2.05f, 1.05f, 0f) - normal * 0.62f;
            CreateBox(surfacePoint + rotation * new Vector3(4.15f, -0.5f, 0f), new Vector3(10f, 1f, 40f), rotation);
        }

        // x = 2에 0.1m 수직 턱이 있고, 그 위로 이어지는 46도 비탈
        private void CreateSteepSlopeAboveLowStep()
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, 46f);
            CreateBox(new Vector3(2.1f, 0.05f, 0f), new Vector3(0.2f, 0.1f, 20f), Quaternion.identity);
            CreateBox(new Vector3(2f, 0.1f, 0f) + rotation * new Vector3(5f, -0.5f, 0f), new Vector3(10f, 1f, 20f), rotation);
        }

        // y = 0인 바닥이 x = 2에서 끝나고, 수직으로 낮은 바닥까지 떨어진다
        private void CreateCliff(float dropHeight)
        {
            CreateBox(new Vector3(-4f, -5f, 0f), new Vector3(12f, 10f, 40f), Quaternion.identity);
            CreateBox(new Vector3(12f, -dropHeight - 0.5f, 0f), new Vector3(40f, 1f, 40f), Quaternion.identity);
        }

        // x = 2에서 60도 옆면이 시작해 올라가는 턱
        private void CreateSlantedStep(float stepHeight)
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, 60f);
            float sideLength = stepHeight / Mathf.Sin(60f * Mathf.Deg2Rad);
            float sideWidth = stepHeight / Mathf.Tan(60f * Mathf.Deg2Rad);
            CreateBox(new Vector3(2f, 0f, 0f) + rotation * new Vector3(sideLength * 0.5f, -0.1f, 0f), new Vector3(sideLength, 0.2f, 20f), rotation);
            CreateBox(new Vector3(6f + sideWidth, 0f, 0f), new Vector3(8f, stepHeight * 2f, 20f), Quaternion.identity);
        }

        // y = 0인 바닥이 x = 2에서 끝나고, 60도 옆면으로 낮은 바닥까지 내려간다
        private void CreateSlantedDrop(float dropHeight)
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, -60f);
            float sideLength = dropHeight / Mathf.Sin(60f * Mathf.Deg2Rad);
            CreateBox(new Vector3(-4f, -0.5f, 0f), new Vector3(12f, 1f, 20f), Quaternion.identity);
            CreateBox(new Vector3(2f, 0f, 0f) + rotation * new Vector3(sideLength * 0.5f, -0.1f, 0f), new Vector3(sideLength, 0.2f, 20f), rotation);
            CreateBox(new Vector3(6f, -dropHeight - 0.5f, 0f), new Vector3(10f, 1f, 20f), Quaternion.identity);
        }

        private void CreateSphere(Vector3 offset, float radius)
        {
            GameObject terrainObject = new GameObject("MoveSystemTests Terrain");
            terrainObject.hideFlags = HideFlags.HideAndDontSave;
            terrainObject.layer = TERRAIN_LAYER;
            terrainObject.transform.position = ORIGIN + offset;
            terrainObject.AddComponent<SphereCollider>().radius = radius;
            _terrainObjects.Add(terrainObject);
        }

        private void CreateBox(Vector3 offset, Vector3 size, Quaternion rotation)
        {
            GameObject terrainObject = new GameObject("MoveSystemTests Terrain");
            terrainObject.hideFlags = HideFlags.HideAndDontSave;
            terrainObject.layer = TERRAIN_LAYER;
            terrainObject.transform.SetPositionAndRotation(ORIGIN + offset, rotation);
            terrainObject.AddComponent<BoxCollider>().size = size;
            _terrainObjects.Add(terrainObject);
        }
    }
}
