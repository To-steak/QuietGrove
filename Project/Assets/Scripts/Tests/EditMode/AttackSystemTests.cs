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
    /// 공격 입력으로 콤보의 단이 시작되고, 시전·판정·마무리를 틱으로 세어 다음 단으로 이어지는지 확인한다.
    /// </summary>
    public class AttackSystemTests
    {
        private EntityStorage _storage;
        private AttackCommand _attackCommand;
        private readonly List<AttackStartRecord> _attackStartRecords = new List<AttackStartRecord>();
        private ref AttackComponent Attack => ref _storage.attacks.values[0];
        private ref FacingComponent Facing => ref _storage.facings.values[0];
        // 모든 단이 같다. 0~2틱 시전, 3틱 판정, 4~7틱 마무리, 8틱에 끝난다
        private const int HIT_TICKS = 3;
        private const int END_TICKS = 8;
        private const int STEP_COUNT = 3;
        private const float TOLERANCE = 0.01f;
        // 다음 단 입력이 늦게 열리는 단에서, 입력이 열리는 틱
        private const int LATE_NEXT_STEP_INPUT_TICKS = 6;
        // 늦게 기억하기 시작하는 단에서, 기억하기 시작하는 틱
        private const int LATE_BUFFER_TICKS = 2;

        /// <summary>
        /// 원점에서 +Z를 보는, 입력을 받는 엔티티 하나를 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _storage = new EntityStorage();
            _attackCommand = new AttackCommand { aimPoint = new Vector2(0f, 1f) };
            _attackStartRecords.Clear();
            ComboStepEntry[] steps = new ComboStepEntry[STEP_COUNT];
            for (int stepIndex = 0; stepIndex < STEP_COUNT; stepIndex++)
            {
                steps[stepIndex] = new ComboStepEntry { hitTicks = HIT_TICKS, nextStepInputTicks = HIT_TICKS + 1, endTicks = END_TICKS };
            }

            _storage.CreateEntity(new EntityTemplate
            {
                position = new PositionComponent(),
                facing = new FacingComponent(),
                fall = new FallComponent(),
                moveLock = new MoveLockComponent(),
                attackComboSetting = new AttackComboSettingComponent { steps = steps },
                attack = new AttackComponent { stepIndex = -1 },
                inputReceiver = new InputReceiverComponent()
            });
        }

        /// <summary>
        /// 공격하지 않을 때 누르면 그 틱에 첫 단을 시작하고, 시작 기록을 남긴다.
        /// </summary>
        [Test]
        public void PressStartsFirstStep()
        {
            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(0));
            Assert.That(Attack.elapsedTicks, Is.EqualTo(0));
            Assert.That(_attackStartRecords.Count, Is.EqualTo(1));
            Assert.That(_attackStartRecords[0].entity.index, Is.EqualTo(0));
            Assert.That(_attackStartRecords[0].stepIndex, Is.EqualTo(0));
        }

        /// <summary>
        /// 처리한 입력은 지워져, 다음 틱에 다시 눌린 것으로 보지 않는다.
        /// </summary>
        [Test]
        public void PressIsClearedAfterTick()
        {
            Press();
            Tick();

            Assert.That(_attackCommand.isPressed, Is.False);
        }

        /// <summary>
        /// 누르지 않으면 공격하지 않는다.
        /// </summary>
        [Test]
        public void NoPressDoesNotAttack()
        {
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(-1));
            Assert.That(_attackStartRecords, Is.Empty);
        }

        /// <summary>
        /// 공격 중에는 틱마다 지난 틱이 1씩 늘고, 끝나는 틱에 공격을 끝낸다.
        /// </summary>
        [Test]
        public void EndsAtEndTicks()
        {
            Press();
            Tick();
            Tick(END_TICKS - 1);

            Assert.That(Attack.stepIndex, Is.EqualTo(0));
            Assert.That(Attack.elapsedTicks, Is.EqualTo(END_TICKS - 1));

            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(-1));
        }

        /// <summary>
        /// 마무리 구간에 누르면 그 틱에 바로 다음 단을 시작한다.
        /// </summary>
        [Test]
        public void PressDuringRecoveryStartsNextStepImmediately()
        {
            StartFirstStepAndWaitUntil(HIT_TICKS + 1);

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(1));
            Assert.That(Attack.elapsedTicks, Is.EqualTo(0));
            Assert.That(_attackStartRecords[_attackStartRecords.Count - 1].stepIndex, Is.EqualTo(1));
        }

        /// <summary>
        /// 마무리가 시작되는 틱에 누르면 그 틱에 다음 단을 시작한다.
        /// </summary>
        [Test]
        public void PressAtFirstRecoveryTickStartsNextStep()
        {
            StartFirstStepAndWaitUntil(HIT_TICKS);

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(1));
        }

        /// <summary>
        /// 마무리의 마지막 틱에 눌러도 다음 단으로 이어진다.
        /// </summary>
        [Test]
        public void PressAtLastRecoveryTickStartsNextStep()
        {
            StartFirstStepAndWaitUntil(END_TICKS - 2);

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(1));
        }

        /// <summary>
        /// 시전 중에 누르면 바로 이어지지 않고 기억했다가, 마무리가 시작되는 틱에 다음 단을 시작한다.
        /// </summary>
        [Test]
        public void PressDuringCastIsBufferedUntilRecovery()
        {
            StartFirstStepAndWaitUntil(1);

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(0));
            Assert.That(Attack.isNextBuffered, Is.True);

            // 지금 2틱째다. 판정 틱까지는 첫 단에 머문다
            Tick(HIT_TICKS - 2);

            Assert.That(Attack.stepIndex, Is.EqualTo(0));

            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(1));
            Assert.That(Attack.elapsedTicks, Is.EqualTo(0));
            Assert.That(Attack.isNextBuffered, Is.False);
        }

        /// <summary>
        /// 판정 틱에 누른 입력도 기억했다가 마무리가 시작되는 틱에 다음 단을 시작한다.
        /// </summary>
        [Test]
        public void PressDuringHitIsBufferedUntilRecovery()
        {
            StartFirstStepAndWaitUntil(HIT_TICKS - 1);

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(0));
            Assert.That(Attack.isNextBuffered, Is.True);

            Tick(1);

            Assert.That(Attack.stepIndex, Is.EqualTo(1));
        }

        /// <summary>
        /// 다음 단 입력이 판정보다 늦게 열리면, 판정 뒤 열리기 전에 누른 입력은 기억했다가 열리는 틱에 다음 단을 시작한다.
        /// </summary>
        [Test]
        public void PressBeforeLateInputOpensIsBuffered()
        {
            _storage.attackComboSettings.values[0].steps[0].nextStepInputTicks = LATE_NEXT_STEP_INPUT_TICKS;
            StartFirstStepAndWaitUntil(HIT_TICKS + 1);

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(0));
            Assert.That(Attack.isNextBuffered, Is.True);

            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(1));
            Assert.That(Attack.elapsedTicks, Is.EqualTo(0));
        }

        /// <summary>
        /// 다음 단 입력이 늦게 열리면, 열리는 틱에 누를 때 그 틱에 다음 단을 시작한다.
        /// </summary>
        [Test]
        public void PressWhenLateInputOpensStartsNextStep()
        {
            _storage.attackComboSettings.values[0].steps[0].nextStepInputTicks = LATE_NEXT_STEP_INPUT_TICKS;
            StartFirstStepAndWaitUntil(LATE_NEXT_STEP_INPUT_TICKS - 1);

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(1));
        }

        /// <summary>
        /// 기억하기 시작하는 틱보다 일찍 누른 입력은 버려, 다음 단 입력이 열려도 이어지지 않는다.
        /// </summary>
        [Test]
        public void PressBeforeBufferStartIsDropped()
        {
            _storage.attackComboSettings.values[0].steps[0].bufferTicks = LATE_BUFFER_TICKS;
            StartFirstStepAndWaitUntil(LATE_BUFFER_TICKS - 2);

            Press();
            Tick();

            Assert.That(Attack.isNextBuffered, Is.False);

            StartWaitUntil(HIT_TICKS + 1);

            Assert.That(Attack.stepIndex, Is.EqualTo(0));
        }

        /// <summary>
        /// 기억하기 시작하는 틱에 누른 입력은 기억했다가, 다음 단 입력이 열리는 틱에 다음 단을 시작한다.
        /// </summary>
        [Test]
        public void PressAtBufferStartIsBuffered()
        {
            _storage.attackComboSettings.values[0].steps[0].bufferTicks = LATE_BUFFER_TICKS;
            StartFirstStepAndWaitUntil(LATE_BUFFER_TICKS - 1);

            Press();
            Tick();

            Assert.That(Attack.isNextBuffered, Is.True);

            StartWaitUntil(HIT_TICKS + 1);

            Assert.That(Attack.stepIndex, Is.EqualTo(1));
        }

        /// <summary>
        /// 마무리 동안 누르지 않으면 공격이 끝나고, 다음에 누르면 첫 단부터 시작한다.
        /// </summary>
        [Test]
        public void PressAfterEndRestartsFromFirstStep()
        {
            StartFirstStepAndWaitUntil(END_TICKS);
            Assert.That(Attack.stepIndex, Is.EqualTo(-1));

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(0));
        }

        /// <summary>
        /// 마지막 단에서는 마무리 구간에 눌러도 이어지지 않고, 끝날 때까지 기다린다.
        /// </summary>
        [Test]
        public void LastStepDoesNotContinue()
        {
            ReachLastStep();
            StartWaitUntil(HIT_TICKS + 1);

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(STEP_COUNT - 1));
            Assert.That(Attack.isNextBuffered, Is.False);
        }

        /// <summary>
        /// 마지막 단 중에 누른 입력은 기억하지 않아, 끝난 뒤 저절로 첫 단이 나가지 않는다.
        /// </summary>
        [Test]
        public void PressDuringLastStepIsDropped()
        {
            ReachLastStep();
            Press();
            Tick();

            StartWaitUntil(END_TICKS);

            Assert.That(Attack.stepIndex, Is.EqualTo(-1));
            Assert.That(Attack.isNextBuffered, Is.False);

            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(-1));
        }

        /// <summary>
        /// 단을 시작하는 틱에 마우스 쪽으로 바로 돈다.
        /// </summary>
        [Test]
        public void StartTurnsToAim()
        {
            _attackCommand.aimPoint = new Vector2(3f, 0f);

            Press();
            Tick();

            Assert.That(Mathf.DeltaAngle(Facing.currentYaw, 90f), Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(Facing.previousYaw, Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 단이 끝날 때까지 마우스를 옮겨도 방향이 바뀌지 않고, 다음 단을 시작할 때 다시 마우스 쪽으로 돈다.
        /// </summary>
        [Test]
        public void FacingIsFixedDuringStep()
        {
            _attackCommand.aimPoint = new Vector2(3f, 0f);
            Press();
            Tick();
            _attackCommand.aimPoint = new Vector2(-3f, 0f);
            Tick(HIT_TICKS + 1);

            Assert.That(Mathf.DeltaAngle(Facing.currentYaw, 90f), Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(Mathf.DeltaAngle(Facing.previousYaw, 90f), Is.EqualTo(0f).Within(TOLERANCE));

            Press();
            Tick();

            Assert.That(Mathf.DeltaAngle(Facing.currentYaw, -90f), Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 마우스가 발밑을 가리키면 방향을 바꾸지 않는다.
        /// </summary>
        [Test]
        public void AimAtPositionKeepsFacing()
        {
            _storage.facings.values[0] = new FacingComponent { previousYaw = 45f, currentYaw = 45f };
            _attackCommand.aimPoint = Vector2.zero;

            Press();
            Tick();

            Assert.That(Facing.currentYaw, Is.EqualTo(45f).Within(TOLERANCE));
        }

        /// <summary>
        /// 떨어지는 중에는 공격을 시작하지 않는다.
        /// </summary>
        [Test]
        public void CannotStartWhileFalling()
        {
            _storage.falls.values[0].speed = 1f;

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(-1));
            Assert.That(_attackStartRecords, Is.Empty);
        }

        /// <summary>
        /// 공격 중에 떨어지기 시작하면, 다음 단 입력이 열린 뒤 눌러도 다음 단으로 이어지지 않는다.
        /// </summary>
        [Test]
        public void CannotContinueWhileFalling()
        {
            StartFirstStepAndWaitUntil(HIT_TICKS);
            _storage.falls.values[0].speed = 1f;

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.Not.EqualTo(1), "떨어지는 중인데 다음 단이 시작됐다");
        }

        /// <summary>
        /// 공격 중에 떨어지기 시작하면 그 틱에 공격을 끊고, 기억한 입력도 버린다.
        /// </summary>
        [Test]
        public void FallingCancelsAttack()
        {
            StartFirstStepAndWaitUntil(1);
            Press();
            Tick();
            _storage.falls.values[0].speed = 1f;

            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(-1));
            Assert.That(Attack.isNextBuffered, Is.False);
        }

        /// <summary>
        /// 공격 중에 이동이 잠기면, 다음 단 입력이 열린 뒤 눌러도 다음 단으로 이어지지 않는다.
        /// </summary>
        [Test]
        public void CannotContinueWhileMoveLocked()
        {
            StartFirstStepAndWaitUntil(HIT_TICKS);
            _storage.moveLocks.values[0].remainingTicks = 3;

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.Not.EqualTo(1), "이동이 잠긴 동안인데 다음 단이 시작됐다");
        }

        /// <summary>
        /// 이동이 잠긴 동안에는 공격을 시작하지 않는다.
        /// </summary>
        [Test]
        public void CannotStartWhileMoveLocked()
        {
            _storage.moveLocks.values[0].remainingTicks = 3;

            Press();
            Tick();

            Assert.That(Attack.stepIndex, Is.EqualTo(-1));
        }

        /// <summary>
        /// 입력을 받지 않는 엔티티는 눌러도 공격하지 않는다.
        /// </summary>
        [Test]
        public void EntityWithoutReceiverDoesNotAttack()
        {
            _storage.CreateEntity(new EntityTemplate
            {
                position = new PositionComponent(),
                facing = new FacingComponent(),
                attackComboSetting = _storage.attackComboSettings.values[0],
                attack = new AttackComponent { stepIndex = -1 }
            });

            Press();
            Tick();

            Assert.That(_storage.attacks.values[1].stepIndex, Is.EqualTo(-1));
        }

        private void Press()
        {
            _attackCommand.isPressed = true;
        }

        // 첫 단을 시작한 뒤, 지난 틱이 elapsedTicks가 될 때까지 틱을 돌린다
        private void StartFirstStepAndWaitUntil(int elapsedTicks)
        {
            Press();
            Tick();
            Tick(elapsedTicks);
        }

        // 지금 단을 막 시작한 상태에서, 지난 틱이 elapsedTicks가 될 때까지 틱을 돌린다
        private void StartWaitUntil(int elapsedTicks)
        {
            Tick(elapsedTicks - Attack.elapsedTicks);
        }

        // 마무리 구간마다 눌러 마지막 단을 막 시작한 상태로 만든다
        private void ReachLastStep()
        {
            Press();
            Tick();
            for (int stepIndex = 1; stepIndex < STEP_COUNT; stepIndex++)
            {
                Tick(HIT_TICKS - Attack.elapsedTicks);
                Press();
                Tick();
            }

            Assert.That(Attack.stepIndex, Is.EqualTo(STEP_COUNT - 1));
            Assert.That(Attack.elapsedTicks, Is.EqualTo(0));
        }

        private void Tick(int count = 1)
        {
            for (int tick = 0; tick < count; tick++)
            {
                AttackSystem.Tick(
                    ref _attackCommand,
                    _storage.inputReceivers,
                    _storage.attackComboSettings,
                    _storage.positions,
                    _storage.falls,
                    _storage.moveLocks,
                    _storage.Generations,
                    _storage.attacks,
                    _storage.facings,
                    _attackStartRecords);
            }
        }
    }
}
