using System.Collections.Generic;
using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Systems;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 지형을 따라 움직이고 장애물에 막히는지 확인한다.
    /// 열려 있는 씬의 콜라이더와 겹치지 않게, 먼 곳에 테스트용 레이어로 지형을 만든다.
    /// </summary>
    public class MoveSystemTests
    {
        private readonly List<GameObject> _terrainObjects = new List<GameObject>();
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
            _storage = new EntityStorage();
            _storage.CreateEntity(new EntityTemplate
            {
                position = new PositionComponent { previous = ORIGIN, current = ORIGIN },
                velocity = new VelocityComponent(),
                bodyShapeSetting = new BodyShapeSettingComponent { radius = RADIUS, height = 1.5f },
                walkableGroundSetting = new WalkableGroundSettingComponent { stepHeight = 0.3f, maximumSlopeDegrees = 45f }
            });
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
        /// 턱보다 깊은 낭떠러지 앞에서 멈춘다.
        /// </summary>
        [Test]
        public void StopsAtCliff()
        {
            CreateFloor();

            Tick(Vector3.right, 300);

            Assert.That(Offset().x, Is.InRange(9.8f, 10f + TOLERANCE));
            Assert.That(Offset().y, Is.EqualTo(0f).Within(TOLERANCE));
        }

        private void Tick(Vector3 direction, int tickCount)
        {
            Physics.SyncTransforms();
            _storage.velocities.values[0].value = direction * SPEED;
            for (int tickIndex = 0; tickIndex < tickCount; tickIndex++)
            {
                MoveSystem.Tick(
                    _storage.velocities,
                    _storage.bodyShapeSettings,
                    _storage.walkableGroundSettings,
                    in _terrainLayer,
                    _storage.positions);
            }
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
