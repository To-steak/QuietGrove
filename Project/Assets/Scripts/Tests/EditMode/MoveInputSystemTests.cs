using NUnit.Framework;
using QuietGrove.Commands;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Systems;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 이동 명령이 속도로 바뀌는지 확인한다.
    /// </summary>
    public class MoveInputSystemTests
    {
        private EntityStorage _storage;
        private const float SPEED = 5f;
        private const float RUN_SPEED = 8f;
        private const float ATTACK_SPEED_SCALE = 0.5f;
        private const float TOLERANCE = 0.0001f;

        /// <summary>
        /// 입력을 받는 엔티티 하나를 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _storage = new EntityStorage();
            _storage.CreateEntity(new EntityTemplate
            {
                velocity = new VelocityComponent(),
                moveSpeedSetting = new MoveSpeedSettingComponent { metersPerSecond = SPEED },
                runSpeedSetting = new RunSpeedSettingComponent { metersPerSecond = RUN_SPEED },
                run = new RunComponent(),
                runSlopeSetting = new RunSlopeSettingComponent { blockSlopeDegrees = 25f, releaseSlopeDegrees = 22f },
                slope = new SlopeComponent(),
                moveLock = new MoveLockComponent(),
                inputReceiver = new InputReceiverComponent()
            });
        }

        /// <summary>
        /// 명령의 방향이 XZ 평면의 속도가 된다.
        /// </summary>
        [Test]
        public void DirectionBecomesHorizontalVelocity()
        {
            Tick(new Vector2(0f, 1f));

            Assert.That(Vector3.Distance(_storage.velocities.values[0].value, new Vector3(0f, 0f, SPEED)), Is.LessThan(TOLERANCE));
        }

        /// <summary>
        /// 대각선으로 움직여도 속도가 같다.
        /// </summary>
        [Test]
        public void DiagonalHasSameSpeed()
        {
            Tick(new Vector2(1f, 1f));

            Assert.That(_storage.velocities.values[0].value.magnitude, Is.EqualTo(SPEED).Within(TOLERANCE));
        }

        /// <summary>
        /// 입력을 놓으면 바로 멈춘다.
        /// </summary>
        [Test]
        public void ReleaseStopsImmediately()
        {
            Tick(new Vector2(1f, 0f));
            Tick(Vector2.zero);

            Assert.That(_storage.velocities.values[0].value, Is.EqualTo(Vector3.zero));
        }

        /// <summary>
        /// 입력을 받지 않는 엔티티의 속도는 바뀌지 않는다.
        /// </summary>
        [Test]
        public void EntityWithoutReceiverIsUnchanged()
        {
            _storage.CreateEntity(new EntityTemplate
            {
                velocity = new VelocityComponent(),
                moveSpeedSetting = new MoveSpeedSettingComponent { metersPerSecond = SPEED }
            });

            Tick(new Vector2(1f, 0f));

            Assert.That(_storage.velocities.values[1].value, Is.EqualTo(Vector3.zero));
        }

        /// <summary>
        /// 달리기 키를 누른 채 움직이면 달리기 속도가 되고, 달리는 상태가 된다.
        /// </summary>
        [Test]
        public void HoldingRunMovesAtRunSpeed()
        {
            Tick(new Vector2(0f, 1f), true);

            Assert.That(Vector3.Distance(_storage.velocities.values[0].value, new Vector3(0f, 0f, RUN_SPEED)), Is.LessThan(TOLERANCE));
            Assert.That(_storage.runs.values[0].isRunning, Is.True);
        }

        /// <summary>
        /// 달리기 키를 놓으면 바로 이동 속도로 돌아온다.
        /// </summary>
        [Test]
        public void ReleasingRunReturnsToMoveSpeed()
        {
            Tick(new Vector2(0f, 1f), true);
            Assert.That(_storage.runs.values[0].isRunning, Is.True);

            Tick(new Vector2(0f, 1f));

            Assert.That(_storage.velocities.values[0].value.magnitude, Is.EqualTo(SPEED).Within(TOLERANCE));
            Assert.That(_storage.runs.values[0].isRunning, Is.False);
        }

        /// <summary>
        /// 달리다가 이동 입력을 놓으면, 달리기 키를 누르고 있어도 멈추고 달리는 상태가 아니다.
        /// </summary>
        [Test]
        public void HoldingRunWithoutDirectionIsNotRunning()
        {
            Tick(new Vector2(0f, 1f), true);
            Assert.That(_storage.runs.values[0].isRunning, Is.True);

            Tick(Vector2.zero, true);

            Assert.That(_storage.velocities.values[0].value, Is.EqualTo(Vector3.zero));
            Assert.That(_storage.runs.values[0].isRunning, Is.False);
        }

        /// <summary>
        /// 달리기 속도 설정이 없는 엔티티는 달리기 키를 눌러도 이동 속도로 움직인다.
        /// </summary>
        [Test]
        public void EntityWithoutRunSpeedMovesAtMoveSpeed()
        {
            _storage.CreateEntity(new EntityTemplate
            {
                velocity = new VelocityComponent(),
                moveSpeedSetting = new MoveSpeedSettingComponent { metersPerSecond = SPEED },
                inputReceiver = new InputReceiverComponent()
            });

            Tick(new Vector2(0f, 1f), true);

            Assert.That(_storage.velocities.values[1].value.magnitude, Is.EqualTo(SPEED).Within(TOLERANCE));
        }

        /// <summary>
        /// 이동이 잠긴 동안에는 달리기 키와 이동 키를 눌러도 멈춰 있고 달리는 상태가 아니다.
        /// </summary>
        [Test]
        public void MoveLockStopsMovementAndRun()
        {
            _storage.moveLocks.values[0].remainingTicks = 1;

            Tick(new Vector2(0f, 1f), true);

            Assert.That(_storage.velocities.values[0].value, Is.EqualTo(Vector3.zero));
            Assert.That(_storage.runs.values[0].isRunning, Is.False);
        }

        /// <summary>
        /// 막는 경사 이하에서는 달린다.
        /// </summary>
        [Test]
        public void RunsUpToBlockSlope()
        {
            _storage.slopes.values[0].degrees = 25f;

            Tick(new Vector2(0f, 1f), true);

            Assert.That(_storage.runs.values[0].isRunning, Is.True);
            Assert.That(_storage.velocities.values[0].value.magnitude, Is.EqualTo(RUN_SPEED).Within(TOLERANCE));
        }

        /// <summary>
        /// 막는 경사를 넘으면 달리기 키를 눌러도 이동 속도로 걷는다.
        /// </summary>
        [Test]
        public void WalksBeyondBlockSlope()
        {
            // 경사는 움직이는 동안에만 재므로, 한 틱 전에 움직이고 있었던 것으로 둔다
            _storage.velocities.values[0].value = new Vector3(0f, 0f, SPEED);
            _storage.slopes.values[0].degrees = 25.5f;

            Tick(new Vector2(0f, 1f), true);

            Assert.That(_storage.runs.values[0].isRunning, Is.False);
            Assert.That(_storage.velocities.values[0].value.magnitude, Is.EqualTo(SPEED).Within(TOLERANCE));
        }

        /// <summary>
        /// 가파른 내리막에서도 달리기를 막는다.
        /// </summary>
        [Test]
        public void WalksBeyondBlockSlopeDownhill()
        {
            // 경사는 움직이는 동안에만 재므로, 한 틱 전에 움직이고 있었던 것으로 둔다
            _storage.velocities.values[0].value = new Vector3(0f, 0f, SPEED);
            _storage.slopes.values[0].degrees = -25.5f;

            Tick(new Vector2(0f, 1f), true);

            Assert.That(_storage.runs.values[0].isRunning, Is.False);
        }

        /// <summary>
        /// 한 번 막히면 푸는 경사보다 가파른 동안에는 막는 경사 이하로 내려와도 계속 걷는다.
        /// </summary>
        [Test]
        public void StaysBlockedAboveReleaseSlope()
        {
            // 경사는 움직이는 동안에만 재므로, 한 틱 전에 움직이고 있었던 것으로 둔다
            _storage.velocities.values[0].value = new Vector3(0f, 0f, SPEED);
            _storage.slopes.values[0].degrees = 26f;
            Tick(new Vector2(0f, 1f), true);

            _storage.slopes.values[0].degrees = 23f;
            Tick(new Vector2(0f, 1f), true);

            Assert.That(_storage.runs.values[0].isRunning, Is.False);
        }

        /// <summary>
        /// 막힌 뒤 푸는 경사 이하가 되면 다시 달린다.
        /// </summary>
        [Test]
        public void RunsAgainAtReleaseSlope()
        {
            _storage.slopes.values[0].degrees = 26f;
            Tick(new Vector2(0f, 1f), true);

            _storage.slopes.values[0].degrees = 22f;
            Tick(new Vector2(0f, 1f), true);

            Assert.That(_storage.runs.values[0].isRunning, Is.True);
        }

        /// <summary>
        /// 달리기 경사 설정이 없는 엔티티는 가파른 경사에서도 달린다.
        /// </summary>
        [Test]
        public void RunsOnSteepSlopeWithoutRunSlopeSetting()
        {
            _storage.CreateEntity(new EntityTemplate
            {
                velocity = new VelocityComponent(),
                moveSpeedSetting = new MoveSpeedSettingComponent { metersPerSecond = SPEED },
                runSpeedSetting = new RunSpeedSettingComponent { metersPerSecond = RUN_SPEED },
                run = new RunComponent(),
                slope = new SlopeComponent { degrees = 40f },
                inputReceiver = new InputReceiverComponent()
            });

            Tick(new Vector2(0f, 1f), true);

            Assert.That(_storage.runs.values[1].isRunning, Is.True);
        }

        /// <summary>
        /// 공격하는 동안에는 걷기 속도에 공격 이동 비율을 곱한다.
        /// </summary>
        [Test]
        public void AttackingSlowsMove()
        {
            AddAttack(0);

            Tick(new Vector2(0f, 1f));

            Assert.That(_storage.velocities.values[0].value.magnitude, Is.EqualTo(SPEED * ATTACK_SPEED_SCALE).Within(TOLERANCE));
        }

        /// <summary>
        /// 공격하는 동안에는 달리기 키를 누르고 있어도 달리지 않고, 느려진 걷기 속도로 움직인다.
        /// </summary>
        [Test]
        public void AttackingCancelsRun()
        {
            AddAttack(0);

            Tick(new Vector2(0f, 1f), true);

            Assert.That(_storage.runs.values[0].isRunning, Is.False);
            Assert.That(_storage.velocities.values[0].value.magnitude, Is.EqualTo(SPEED * ATTACK_SPEED_SCALE).Within(TOLERANCE));
        }

        /// <summary>
        /// 공격이 끝났을 때 달리기 키를 누르고 있으면 다시 달린다.
        /// </summary>
        [Test]
        public void RunsAgainAfterAttack()
        {
            AddAttack(0);
            Tick(new Vector2(0f, 1f), true);
            _storage.attacks.values[0].stepIndex = -1;

            Tick(new Vector2(0f, 1f), true);

            Assert.That(_storage.runs.values[0].isRunning, Is.True);
            Assert.That(_storage.velocities.values[0].value.magnitude, Is.EqualTo(RUN_SPEED).Within(TOLERANCE));
        }

        /// <summary>
        /// 공격 이동 설정이 없으면 공격하는 동안에도 느려지지 않고, 달리지만 않는다.
        /// </summary>
        [Test]
        public void AttackingWithoutMoveSettingKeepsMoveSpeed()
        {
            _storage.CreateEntity(new EntityTemplate
            {
                velocity = new VelocityComponent(),
                moveSpeedSetting = new MoveSpeedSettingComponent { metersPerSecond = SPEED },
                runSpeedSetting = new RunSpeedSettingComponent { metersPerSecond = RUN_SPEED },
                run = new RunComponent(),
                attack = new AttackComponent { stepIndex = 0 },
                inputReceiver = new InputReceiverComponent()
            });

            Tick(new Vector2(0f, 1f), true);

            Assert.That(_storage.runs.values[1].isRunning, Is.False);
            Assert.That(_storage.velocities.values[1].value.magnitude, Is.EqualTo(SPEED).Within(TOLERANCE));
        }

        // 첫 엔티티는 공격 컴포넌트 없이 만들었으므로, 같은 값에 공격을 더한 엔티티로 바꿔 만든다
        private void AddAttack(int stepIndex)
        {
            _storage = new EntityStorage();
            _storage.CreateEntity(new EntityTemplate
            {
                velocity = new VelocityComponent(),
                moveSpeedSetting = new MoveSpeedSettingComponent { metersPerSecond = SPEED },
                runSpeedSetting = new RunSpeedSettingComponent { metersPerSecond = RUN_SPEED },
                run = new RunComponent(),
                runSlopeSetting = new RunSlopeSettingComponent { blockSlopeDegrees = 25f, releaseSlopeDegrees = 22f },
                slope = new SlopeComponent(),
                moveLock = new MoveLockComponent(),
                attackMoveSetting = new AttackMoveSettingComponent { speedScale = ATTACK_SPEED_SCALE },
                attack = new AttackComponent { stepIndex = stepIndex },
                inputReceiver = new InputReceiverComponent()
            });
        }

        private void Tick(Vector2 direction, bool isRunHeld = false)
        {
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
        }
    }
}
