using System.Collections.Generic;
using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Systems;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 가려는 방향 앞뒤 땅의 높이 차이로 경사를 재는지 확인한다.
    /// 열려 있는 씬의 콜라이더와 겹치지 않게, 먼 곳에 테스트용 레이어로 지형을 만든다.
    /// </summary>
    public class SlopeSystemTests
    {
        private readonly List<GameObject> _terrainObjects = new List<GameObject>();
        private EntityStorage _storage;
        private TerrainLayerSingletonComponent _terrainLayer;
        private static readonly Vector3 ORIGIN = new Vector3(4000f, 500f, 4000f);
        private const int TERRAIN_LAYER = 31;
        private const float TOLERANCE = 0.001f;

        /// <summary>
        /// 원점에 선 엔티티 하나를 만든다. 경사는 아직 재지 않았다.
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
                walkableGroundSetting = new WalkableGroundSettingComponent { stepHeight = 0.3f, maximumSlopeDegrees = 45f },
                fall = new FallComponent(),
                slope = new SlopeComponent { degrees = -1f }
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
        /// 평지에서는 0°다.
        /// </summary>
        [Test]
        public void IsZeroOnFlatGround()
        {
            CreateSlope(0f);

            Tick(Vector3.right);

            Assert.That(Degrees(), Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 오르막을 오르면 그 경사 각도다.
        /// </summary>
        [Test]
        public void MeasuresUphill()
        {
            CreateSlope(25f);

            Tick(Vector3.right);

            Assert.That(Degrees(), Is.EqualTo(25f).Within(0.01f));
        }

        /// <summary>
        /// 내리막은 음수 각도다.
        /// </summary>
        [Test]
        public void MeasuresDownhillAsNegative()
        {
            CreateSlope(25f);

            Tick(Vector3.left);

            Assert.That(Degrees(), Is.EqualTo(-25f).Within(0.01f));
        }

        /// <summary>
        /// 경사를 가로질러 가면 앞뒤 높이가 같아 0°다.
        /// </summary>
        [Test]
        public void IsZeroAcrossSlope()
        {
            CreateSlope(38f);

            Tick(Vector3.forward);

            Assert.That(Degrees(), Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 발밑의 작은 턱은 앞뒤 높이에 닿지 않아 0°다.
        /// </summary>
        [Test]
        public void IgnoresBumpUnderFoot()
        {
            CreateSlope(0f);
            CreateBox(new Vector3(0f, 0.05f, 0f), new Vector3(0.3f, 0.1f, 0.3f), Quaternion.identity);

            Tick(Vector3.right);

            Assert.That(Degrees(), Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 멈춰 있으면 0°다.
        /// </summary>
        [Test]
        public void IsZeroWhileStanding()
        {
            CreateSlope(38f);

            Tick(Vector3.zero);

            Assert.That(Degrees(), Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 떨어지는 중이면 0°다.
        /// </summary>
        [Test]
        public void IsZeroWhileFalling()
        {
            CreateSlope(38f);
            _storage.falls.values[0].speed = 5f;

            Tick(Vector3.right);

            Assert.That(Degrees(), Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 앞쪽에 땅이 없으면 0°다.
        /// </summary>
        [Test]
        public void IsZeroWithoutGroundAhead()
        {
            CreateBox(new Vector3(-2f, -0.5f, 0f), new Vector3(4.2f, 1f, 4f), Quaternion.identity);

            Tick(Vector3.right);

            Assert.That(Degrees(), Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 넘을 수 없는 높이의 상자 옆을 비스듬히 밀며 가도, 상자 윗면은 땅이 아니라 평지의 0°다.
        /// </summary>
        [Test]
        public void IgnoresTopOfObstacleTooHighToStep()
        {
            CreateSlope(0f);
            // 높이 0.6m 상자의 옆면이 +X로 0.3m(몸 반지름) 떨어져 있다
            CreateBox(new Vector3(2.3f, 0.3f, 0f), new Vector3(4f, 0.6f, 10f), Quaternion.identity);

            Tick(new Vector3(1f, 0f, 1f).normalized);

            Assert.That(Degrees(), Is.EqualTo(0f).Within(1f),
                $"턱 높이(0.3m)를 넘는 0.6m 상자 윗면을 앞 땅으로 쳐서 평지를 {Degrees():F1}°로 쟀다");
        }

        private void Tick(Vector3 direction)
        {
            Physics.SyncTransforms();
            _storage.velocities.values[0].value = direction * 5f;
            SlopeSystem.Tick(
                _storage.positions,
                _storage.velocities,
                _storage.walkableGroundSettings,
                _storage.falls,
                in _terrainLayer,
                _storage.slopes);
        }

        private float Degrees()
        {
            return _storage.slopes.values[0].degrees;
        }

        // 윗면이 ORIGIN을 지나고 +X로 slopeDegrees만큼 올라가는 넓은 경사면
        private void CreateSlope(float slopeDegrees)
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, slopeDegrees);
            CreateBox(rotation * new Vector3(0f, -0.5f, 0f), new Vector3(10f, 1f, 10f), rotation);
        }

        private void CreateBox(Vector3 center, Vector3 size, Quaternion rotation)
        {
            GameObject box = new GameObject("SlopeSystemTests Terrain");
            box.layer = TERRAIN_LAYER;
            box.transform.SetPositionAndRotation(ORIGIN + center, rotation);
            box.AddComponent<BoxCollider>().size = size;
            _terrainObjects.Add(box);
        }
    }
}
