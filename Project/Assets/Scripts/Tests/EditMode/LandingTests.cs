using System.Collections.Generic;
using NUnit.Framework;
using QuietGrove.Commands;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Records;
using QuietGrove.Systems;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 높은 곳에서 떨어져 서면 착지 기록이 남고 정해진 틱 동안 움직이지 못하는지 확인한다. 이동 System을 World의 순서대로 돌린다.
    /// </summary>
    public class LandingTests
    {
        private readonly List<LandingRecord> _landingRecords = new List<LandingRecord>();
        private EntityStorage _storage;
        private TerrainLayerSingletonComponent _terrainLayer;
        private GameObject _floor;
        private static readonly Vector3 ORIGIN = new Vector3(2500f, 500f, 2500f);
        private const int TERRAIN_LAYER = 31;
        private const int LOCK_TICKS = 30;
        private const int MAXIMUM_FALL_TICKS = 200;

        /// <summary>
        /// 기록을 비운다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _landingRecords.Clear();
            _terrainLayer = new TerrainLayerSingletonComponent { layers = 1 << TERRAIN_LAYER };
        }

        /// <summary>
        /// 만든 땅을 지운다.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_floor);
        }

        /// <summary>
        /// 높은 곳에서 떨어져 서면 기록이 하나만 남는다.
        /// </summary>
        [Test]
        public void HighFallLeavesOneRecord()
        {
            CreateEntityAbove(3f);

            Tick(Vector2.zero, MAXIMUM_FALL_TICKS);

            Assert.That(_landingRecords.Count, Is.EqualTo(1));
            Assert.That(_landingRecords[0].entity.index, Is.EqualTo(0));
        }

        /// <summary>
        /// 낮은 곳에서 떨어지면 기록이 남지 않고 움직일 수 있다.
        /// </summary>
        [Test]
        public void LowFallIsNotLanding()
        {
            CreateEntityAbove(0.6f);

            for (int tickIndex = 0; tickIndex < MAXIMUM_FALL_TICKS; tickIndex++)
            {
                Tick(Vector2.zero, 1);
                Assert.That(_storage.moveLocks.values[0].remainingTicks, Is.EqualTo(0));
            }

            Assert.That(_storage.falls.values[0].speed, Is.EqualTo(0f));
            Assert.That(_landingRecords, Is.Empty);
        }

        /// <summary>
        /// 착지한 다음 틱부터 정해진 틱 수만큼 움직이지 못하고, 그 뒤에는 움직인다.
        /// </summary>
        [Test]
        public void CannotMoveForLockTicks()
        {
            CreateEntityAbove(3f);
            for (int tickIndex = 0; tickIndex < MAXIMUM_FALL_TICKS && _landingRecords.Count == 0; tickIndex++)
            {
                Tick(Vector2.zero, 1);
            }

            Assert.That(_landingRecords.Count, Is.EqualTo(1));
            Vector3 landingPosition = _storage.positions.values[0].current;

            Tick(Vector2.up, LOCK_TICKS);
            Assert.That(Vector3.Distance(_storage.positions.values[0].current, landingPosition), Is.LessThan(0.001f));

            Tick(Vector2.up, 1);
            Assert.That(_storage.positions.values[0].current.z, Is.GreaterThan(landingPosition.z + 0.01f));
        }

        /// <summary>
        /// 착지 설정이 없는 엔티티는 높은 곳에서 떨어져도 기록이 남지 않는다.
        /// </summary>
        [Test]
        public void EntityWithoutSettingHasNoLanding()
        {
            CreateEntityAbove(3f, false);

            Tick(Vector2.zero, MAXIMUM_FALL_TICKS);

            Assert.That(_storage.falls.values[0].speed, Is.EqualTo(0f));
            Assert.That(_landingRecords, Is.Empty);
        }

        /// <summary>
        /// 걸을 수 없이 가파른 긴 면을 미끄러지는 동안에는 낙하로 보는 속도가 되지 않는다.
        /// </summary>
        /// <param name="slopeDegrees">면의 경사 (도)</param>
        [TestCase(50f)]
        [TestCase(60f)]
        [TestCase(70f)]
        public void SlidingStaysBelowFallSpeed(float slopeDegrees)
        {
            CreateEntityAbove(0.1f);
            _floor.GetComponent<BoxCollider>().size = new Vector3(10f, 1f, 200f);
            Quaternion rotation = Quaternion.Euler(slopeDegrees, 0f, 0f);
            _floor.transform.SetPositionAndRotation(ORIGIN + rotation * new Vector3(0f, -1.5f, 0f), rotation);

            float highestSpeed = 0f;
            for (int tickIndex = 0; tickIndex < 150; tickIndex++)
            {
                Tick(Vector2.zero, 1);
                // 면에 닿기 전의 짧은 낙하는 뺀다
                if (tickIndex >= 50)
                {
                    highestSpeed = Mathf.Max(highestSpeed, _storage.falls.values[0].speed);
                }
            }

            Assert.That(highestSpeed, Is.GreaterThan(0f), "미끄러지지 않았다");
            Assert.That(highestSpeed, Is.LessThan(6f));
        }

        /// <summary>
        /// 높은 곳에서 떨어지다 땅 가까이에서 상자의 모서리에 스쳐도 착지로 남는다.
        /// </summary>
        [Test]
        public void HighFallGrazingCornerIsLanding()
        {
            CreateEntityAbove(5f);
            // 발 중심에서 0.2m 옆에 높이 1m의 상자가 있다. _floor의 자식이라 함께 지워진다
            GameObject box = new GameObject("Box");
            box.layer = TERRAIN_LAYER;
            box.transform.SetParent(_floor.transform);
            box.transform.position = ORIGIN + new Vector3(1.2f, -4.5f, 0f);
            box.AddComponent<BoxCollider>().size = new Vector3(2f, 1f, 10f);

            Tick(Vector2.zero, MAXIMUM_FALL_TICKS);

            Vector3 offset = _storage.positions.values[0].current - ORIGIN;
            Assert.That(offset.y, Is.EqualTo(-5f).Within(0.01f), "준비: 바닥에 서지 않았다");
            Assert.That(offset.x, Is.LessThan(-0.01f), "준비: 모서리에 스쳐 밀려나지 않았다");
            Assert.That(_landingRecords.Count, Is.EqualTo(1), "5m를 떨어지다 모서리에 스친 뒤 섰는데 착지 기록이 남지 않았다");
        }

        /// <summary>
        /// 높은 곳에서 가파른 면에 떨어져 길게 미끄러진 뒤 서도 착지로 남고, 가장 빨랐던 속도는 0으로 돌아간다.
        /// </summary>
        [Test]
        public void HighFallThenLongSlideIsLanding()
        {
            CreateEntityAbove(8f);
            // 3m 아래에서 만나 바닥까지 5m를 내려가는 60도 면. _floor의 자식이라 함께 지워진다
            GameObject slope = new GameObject("Slope");
            slope.layer = TERRAIN_LAYER;
            slope.transform.SetParent(_floor.transform);
            Quaternion rotation = Quaternion.Euler(60f, 0f, 0f);
            slope.transform.SetPositionAndRotation(ORIGIN + Vector3.down * 3f + rotation * new Vector3(0f, -0.5f, 0f), rotation);
            slope.AddComponent<BoxCollider>().size = new Vector3(10f, 1f, 20f);

            float speedBeforeLanding = 0f;
            for (int tickIndex = 0; tickIndex < MAXIMUM_FALL_TICKS && _landingRecords.Count == 0; tickIndex++)
            {
                speedBeforeLanding = _storage.falls.values[0].speed;
                Tick(Vector2.zero, 1);
            }

            Vector3 offset = _storage.positions.values[0].current - ORIGIN;
            Assert.That(offset.y, Is.EqualTo(-8f).Within(0.01f), "준비: 바닥에 서지 않았다");
            Assert.That(offset.z, Is.GreaterThan(2f), "준비: 길게 미끄러지지 않았다");
            Assert.That(speedBeforeLanding, Is.LessThan(6f), "준비: 서기 전에 느려지지 않았다");
            Assert.That(_landingRecords.Count, Is.EqualTo(1));
            Assert.That(_storage.moveLocks.values[0].remainingTicks, Is.EqualTo(LOCK_TICKS));
            Assert.That(_storage.falls.values[0].highestSpeed, Is.EqualTo(0f));
        }

        private void CreateEntityAbove(float height, bool hasLandingSetting = true)
        {
            _floor = new GameObject("LandingTests Terrain");
            _floor.hideFlags = HideFlags.HideAndDontSave;
            _floor.layer = TERRAIN_LAYER;
            _floor.transform.position = ORIGIN + Vector3.down * (height + 0.5f);
            _floor.AddComponent<BoxCollider>().size = new Vector3(40f, 1f, 40f);

            EntityTemplate template = new EntityTemplate
            {
                position = new PositionComponent { previous = ORIGIN, current = ORIGIN },
                velocity = new VelocityComponent(),
                moveSpeedSetting = new MoveSpeedSettingComponent { metersPerSecond = 3f },
                bodyShapeSetting = new BodyShapeSettingComponent { radius = 0.4f, height = 2f },
                walkableGroundSetting = new WalkableGroundSettingComponent { stepHeight = 0.45f, maximumSlopeDegrees = 45f },
                fallSetting = new FallSettingComponent { acceleration = 20f, maximumSpeed = 30f, slideSpeed = 5f },
                fall = new FallComponent(),
                moveLock = new MoveLockComponent(),
                inputReceiver = new InputReceiverComponent()
            };
            if (hasLandingSetting)
            {
                template.landingSetting = new LandingSettingComponent { minimumFallSpeed = 6f, moveLockTicks = LOCK_TICKS };
            }

            _storage = new EntityStorage();
            _storage.CreateEntity(in template);
        }

        private void Tick(Vector2 direction, int tickCount)
        {
            Physics.SyncTransforms();
            MoveCommand command = new MoveCommand { direction = direction };
            for (int tickIndex = 0; tickIndex < tickCount; tickIndex++)
            {
                SavePreviousPositionSystem.Tick(_storage.positions);
                MoveInputSystem.Tick(
                    in command,
                    _storage.inputReceivers,
                    _storage.moveSpeedSettings,
                    _storage.runSpeedSettings,
                    _storage.runSlopeSettings,
                    _storage.slopes,
                    _storage.moveLocks,
                    _storage.attacks,
                    _storage.attackMoveSettings,
                    _storage.runs,
                    _storage.velocities);
                MoveLockSystem.Tick(_storage.moveLocks);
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
    }
}
