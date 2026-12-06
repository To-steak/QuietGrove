using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Systems;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 이동 방향으로 몸을 돌리는지 확인한다.
    /// </summary>
    public class TurnSystemTests
    {
        private EntityStorage _storage;
        private const float DEGREES_PER_SECOND = 720f;
        private const float TOLERANCE = 0.01f;

        /// <summary>
        /// +Z를 보는 엔티티 하나를 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _storage = new EntityStorage();
            _storage.CreateEntity(new EntityTemplate
            {
                velocity = new VelocityComponent(),
                facing = new FacingComponent(),
                turnSpeedSetting = new TurnSpeedSettingComponent { degreesPerSecond = DEGREES_PER_SECOND }
            });
        }

        /// <summary>
        /// 한 틱에는 정한 각도만큼만 돈다.
        /// </summary>
        [Test]
        public void TurnsLimitedAnglePerTick()
        {
            _storage.velocities.values[0].value = Vector3.right;

            Tick(1);

            Assert.That(_storage.facings.values[0].previousYaw, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(_storage.facings.values[0].currentYaw, Is.EqualTo(DEGREES_PER_SECOND * Time.fixedDeltaTime).Within(TOLERANCE));
        }

        /// <summary>
        /// 계속 움직이면 이동 방향을 바라본다.
        /// </summary>
        [Test]
        public void FacesMoveDirection()
        {
            _storage.velocities.values[0].value = Vector3.right;

            Tick(50);

            Assert.That(Mathf.DeltaAngle(_storage.facings.values[0].currentYaw, 90f), Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 멈추면 마지막 방향을 유지한다.
        /// </summary>
        [Test]
        public void KeepsDirectionWhenStopped()
        {
            _storage.velocities.values[0].value = Vector3.right;
            Tick(50);
            _storage.velocities.values[0].value = Vector3.zero;

            Tick(2);

            Assert.That(Mathf.DeltaAngle(_storage.facings.values[0].currentYaw, 90f), Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(_storage.facings.values[0].previousYaw, Is.EqualTo(_storage.facings.values[0].currentYaw));
        }

        /// <summary>
        /// 공격하는 동안에는 움직여도 이동 방향으로 돌지 않는다.
        /// </summary>
        [Test]
        public void DoesNotTurnWhileAttacking()
        {
            _storage.CreateEntity(new EntityTemplate
            {
                velocity = new VelocityComponent { value = Vector3.right },
                facing = new FacingComponent(),
                turnSpeedSetting = new TurnSpeedSettingComponent { degreesPerSecond = DEGREES_PER_SECOND },
                attack = new AttackComponent { stepIndex = 0 }
            });

            Tick(5);

            Assert.That(_storage.facings.values[1].currentYaw, Is.EqualTo(0f).Within(TOLERANCE));
        }

        /// <summary>
        /// 공격이 끝나면 다시 이동 방향으로 돈다.
        /// </summary>
        [Test]
        public void TurnsAgainAfterAttack()
        {
            _storage.CreateEntity(new EntityTemplate
            {
                velocity = new VelocityComponent { value = Vector3.right },
                facing = new FacingComponent(),
                turnSpeedSetting = new TurnSpeedSettingComponent { degreesPerSecond = DEGREES_PER_SECOND },
                attack = new AttackComponent { stepIndex = -1 }
            });

            Tick(1);

            Assert.That(_storage.facings.values[1].currentYaw, Is.EqualTo(DEGREES_PER_SECOND * Time.fixedDeltaTime).Within(TOLERANCE));
        }

        private void Tick(int tickCount)
        {
            for (int tickIndex = 0; tickIndex < tickCount; tickIndex++)
            {
                TurnSystem.Tick(_storage.velocities, _storage.turnSpeedSettings, _storage.attacks, _storage.facings);
            }
        }
    }
}
