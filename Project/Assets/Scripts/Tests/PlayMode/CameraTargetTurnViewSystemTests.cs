using NUnit.Framework;
using QuietGrove.Commands;
using QuietGrove.Components;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.ViewSystems;
using UnityEngine;

namespace QuietGrove.Tests.PlayMode
{
    /// <summary>
    /// 카메라 대상이 회전 입력대로 도는지 확인한다.
    /// </summary>
    public class CameraTargetTurnViewSystemTests
    {
        private ViewContext _viewContext;
        private GameObject _cameraTargetObject;
        private static readonly Vector3 START_POSITION = new Vector3(7f, 8f, 9f);
        private const float PITCH = 30f;
        private const float DEGREES_PER_SECOND = 120f;
        private const float TOLERANCE = 0.1f;

        /// <summary>
        /// 기울어진 카메라 대상을 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _cameraTargetObject = new GameObject("CameraTarget");
            _cameraTargetObject.transform.SetPositionAndRotation(START_POSITION, Quaternion.Euler(PITCH, 0f, 0f));
            _viewContext = new ViewContext { cameraTarget = _cameraTargetObject.transform };
        }

        /// <summary>
        /// 만든 카메라 대상을 없앤다.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_cameraTargetObject);
        }

        /// <summary>
        /// 입력이 양수면 시야가 오른쪽으로, 음수면 왼쪽으로 돈다. 기울기는 그대로다.
        /// </summary>
        /// <param name="direction">회전 입력</param>
        /// <param name="expectedYaw">0.5초 뒤의 Y축 회전 (도)</param>
        [TestCase(1f, 60f)]
        [TestCase(-1f, -60f)]
        public void TurnsTowardInputAndKeepsPitch(float direction, float expectedYaw)
        {
            Render(direction, 0.5f);

            AssertRotation(expectedYaw);
        }

        /// <summary>
        /// 같은 시간이면 프레임을 나눠도 같은 각도만큼 돈다.
        /// </summary>
        [Test]
        public void TurnsSameAngleWhenFramesAreSplit()
        {
            for (int frameIndex = 0; frameIndex < 50; frameIndex++)
            {
                Render(1f, 0.01f);
            }

            AssertRotation(60f);
        }

        /// <summary>
        /// 입력이 없으면 돌지 않는다.
        /// </summary>
        [Test]
        public void StaysWithoutInput()
        {
            Render(0f, 0.5f);

            AssertRotation(0f);
        }

        /// <summary>
        /// 돌아도 위치는 그대로 둔다.
        /// </summary>
        [Test]
        public void KeepsPosition()
        {
            Render(1f, 0.5f);

            Assert.That(Vector3.Distance(_cameraTargetObject.transform.position, START_POSITION), Is.LessThan(0.001f));
        }

        private void Render(float direction, float deltaTime)
        {
            CameraTurnCommand cameraTurnCommand = new CameraTurnCommand { direction = direction };
            TurnSpeedSettingComponent turnSpeed = new TurnSpeedSettingComponent { degreesPerSecond = DEGREES_PER_SECOND };
            CameraTargetTurnViewSystem.Render(in cameraTurnCommand, in turnSpeed, deltaTime, _viewContext);
        }

        private void AssertRotation(float expectedYaw)
        {
            Quaternion expected = Quaternion.Euler(PITCH, expectedYaw, 0f);
            Assert.That(Quaternion.Angle(_cameraTargetObject.transform.rotation, expected), Is.LessThan(TOLERANCE));
        }
    }
}
