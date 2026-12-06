using System.Collections.Generic;
using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Records;
using QuietGrove.Systems;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 땅이 없으면 설정대로 빨라지며 떨어지고, 땅에 닿으면 서는지 확인한다.
    /// </summary>
    public class FallSystemTests
    {
        private readonly List<LandingRecord> _landingRecords = new List<LandingRecord>();
        private EntityStorage _storage;
        private TerrainLayerSingletonComponent _terrainLayer;
        private GameObject _floor;
        private static readonly Vector3 ORIGIN = new Vector3(2000f, 500f, 2000f);
        private const int TERRAIN_LAYER = 31;

        /// <summary>
        /// 공중에 뜬 엔티티 하나를 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _terrainLayer = new TerrainLayerSingletonComponent { layers = 1 << TERRAIN_LAYER };
            _storage = new EntityStorage();
            _storage.CreateEntity(new EntityTemplate
            {
                position = new PositionComponent { previous = ORIGIN, current = ORIGIN },
                bodyShapeSetting = new BodyShapeSettingComponent { radius = 0.6f, height = 2.4f },
                walkableGroundSetting = new WalkableGroundSettingComponent { stepHeight = 0.45f, maximumSlopeDegrees = 45f },
                fallSetting = new FallSettingComponent { acceleration = 20f, maximumSpeed = 30f, slideSpeed = 5f },
                fall = new FallComponent()
            });
        }

        /// <summary>
        /// 만든 땅을 지운다.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            if (_floor != null)
            {
                Object.DestroyImmediate(_floor);
            }
        }

        /// <summary>
        /// 땅이 없으면 틱마다 가속만큼 빨라지며 떨어진다.
        /// </summary>
        [Test]
        public void AcceleratesWithoutGround()
        {
            Tick(10);

            float tickSeconds = Time.fixedDeltaTime;
            // 1부터 10까지의 합이 55다
            float expectedDistance = 20f * 55f * tickSeconds * tickSeconds;
            Assert.That(_storage.falls.values[0].speed, Is.EqualTo(20f * 10f * tickSeconds).Within(0.001f));
            Assert.That(ORIGIN.y - _storage.positions.values[0].current.y, Is.EqualTo(expectedDistance).Within(0.001f));
        }

        /// <summary>
        /// 최고 속도보다 빨라지지 않는다.
        /// </summary>
        [Test]
        public void DoesNotExceedMaximumSpeed()
        {
            Tick(200);

            Assert.That(_storage.falls.values[0].speed, Is.EqualTo(30f).Within(0.001f));
        }

        /// <summary>
        /// 빠르게 떨어져도 얇은 땅을 뚫지 않고 그 위에 선다.
        /// </summary>
        [Test]
        public void LandsOnThinFloorAtMaximumSpeed()
        {
            _floor = new GameObject("FallSystemTests Terrain");
            _floor.hideFlags = HideFlags.HideAndDontSave;
            _floor.layer = TERRAIN_LAYER;
            _floor.transform.position = ORIGIN + Vector3.down * 60.05f;
            _floor.AddComponent<BoxCollider>().size = new Vector3(20f, 0.1f, 20f);

            Tick(250);

            Assert.That(ORIGIN.y - _storage.positions.values[0].current.y, Is.EqualTo(60f).Within(0.01f));
            Assert.That(_storage.falls.values[0].speed, Is.EqualTo(0f));
        }

        /// <summary>
        /// 속도 컴포넌트가 없는 엔티티도 땅에 서면 이전 위치와 지금 위치가 같아진다. World의 순서대로 MoveSystem 다음에 돌린다.
        /// </summary>
        [Test]
        public void PreviousCatchesUpWithoutVelocity()
        {
            _floor = new GameObject("FallSystemTests Terrain");
            _floor.hideFlags = HideFlags.HideAndDontSave;
            _floor.layer = TERRAIN_LAYER;
            _floor.transform.position = ORIGIN + Vector3.down * 3.5f;
            _floor.AddComponent<BoxCollider>().size = new Vector3(20f, 1f, 20f);
            Physics.SyncTransforms();

            for (int tickIndex = 0; tickIndex < 100; tickIndex++)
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

            ref readonly PositionComponent position = ref _storage.positions.values[0];
            Assert.That(ORIGIN.y - position.current.y, Is.EqualTo(3f).Within(0.01f));
            Assert.That(
                Vector3.Distance(position.previous, position.current),
                Is.LessThan(0.001f),
                "땅에 선 뒤에도 이전 위치가 떨어지기 전 위치에 남았다");
        }

        private void Tick(int tickCount)
        {
            Physics.SyncTransforms();
            for (int tickIndex = 0; tickIndex < tickCount; tickIndex++)
            {
                SavePreviousPositionSystem.Tick(_storage.positions);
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
    }
}
