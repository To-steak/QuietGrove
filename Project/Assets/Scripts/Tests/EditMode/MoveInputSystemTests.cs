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

        private void Tick(Vector2 direction)
        {
            MoveCommand command = new MoveCommand { direction = direction };
            MoveInputSystem.Tick(in command, _storage.inputReceivers, _storage.moveSpeedSettings, _storage.velocities);
        }
    }
}
