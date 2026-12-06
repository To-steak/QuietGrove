using System.Collections.Generic;
using NUnit.Framework;
using QuietGrove.Commands;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Systems;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 가파른 경사에서 달리기가 막힌 상태가 이어지는지 확인한다. 이동 입력과 경사 재기를 World의 순서대로 돌린다.
    /// 열려 있는 씬의 콜라이더와 겹치지 않게, 먼 곳에 테스트용 레이어로 지형을 만든다.
    /// </summary>
    public class SlopeRunBlockTests
    {
        private readonly List<GameObject> _terrainObjects = new List<GameObject>();
        private EntityStorage _storage;
        private TerrainLayerSingletonComponent _terrainLayer;
        private static readonly Vector3 ORIGIN = new Vector3(4500f, 500f, 4500f);
        private const int TERRAIN_LAYER = 31;

        /// <summary>
        /// 30° 오르막 위에 선 엔티티 하나를 만든다. 달리기는 25°를 넘으면 막고 22° 이하에서 푼다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _terrainLayer = new TerrainLayerSingletonComponent { layers = 1 << TERRAIN_LAYER };
            Quaternion rotation = Quaternion.Euler(0f, 0f, 30f);
            GameObject slope = new GameObject("SlopeRunBlockTests Terrain");
            slope.layer = TERRAIN_LAYER;
            slope.transform.SetPositionAndRotation(ORIGIN + rotation * new Vector3(0f, -0.5f, 0f), rotation);
            slope.AddComponent<BoxCollider>().size = new Vector3(10f, 1f, 10f);
            _terrainObjects.Add(slope);

            _storage = new EntityStorage();
            _storage.CreateEntity(new EntityTemplate
            {
                position = new PositionComponent { previous = ORIGIN, current = ORIGIN },
                velocity = new VelocityComponent(),
                moveSpeedSetting = new MoveSpeedSettingComponent { metersPerSecond = 2f },
                runSpeedSetting = new RunSpeedSettingComponent { metersPerSecond = 6f },
                run = new RunComponent(),
                runSlopeSetting = new RunSlopeSettingComponent { blockSlopeDegrees = 25f, releaseSlopeDegrees = 22f },
                slope = new SlopeComponent(),
                walkableGroundSetting = new WalkableGroundSettingComponent { stepHeight = 0.3f, maximumSlopeDegrees = 45f },
                fall = new FallComponent(),
                moveLock = new MoveLockComponent(),
                inputReceiver = new InputReceiverComponent()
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
        /// 가파른 오르막에서 달리기가 막힌 뒤 한 틱 멈췄다 다시 가도 달리지 않는다.
        /// </summary>
        [Test]
        public void StaysBlockedAfterStoppingOnSteepSlope()
        {
            Tick(Vector2.right, true);
            Tick(Vector2.right, true);
            Assert.That(_storage.runs.values[0].isBlockedBySlope, Is.True, "준비: 30° 오르막에서 달리기가 막히지 않았다");

            Tick(Vector2.zero, true);
            Tick(Vector2.right, true);

            Assert.That(_storage.runs.values[0].isRunning, Is.False, "30° 오르막에서 한 틱 멈췄다 다시 가자 막힘이 풀려 달렸다");
        }

        /// <summary>
        /// 멈추지 않고 계속 오르면 달리기가 막힌 채다.
        /// </summary>
        [Test]
        public void StaysBlockedWhileClimbing()
        {
            Tick(Vector2.right, true);
            Tick(Vector2.right, true);
            Tick(Vector2.right, true);
            Tick(Vector2.right, true);

            Assert.That(_storage.runs.values[0].isRunning, Is.False);
        }

        private void Tick(Vector2 direction, bool isRunHeld)
        {
            Physics.SyncTransforms();
            MoveCommand command = new MoveCommand { direction = direction, isRunHeld = isRunHeld };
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
            SlopeSystem.Tick(
                _storage.positions,
                _storage.velocities,
                _storage.walkableGroundSettings,
                _storage.falls,
                in _terrainLayer,
                _storage.slopes);
        }
    }
}
