using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.ViewSystems;
using UnityEngine;

namespace QuietGrove.Tests.PlayMode
{
    /// <summary>
    /// 카메라 대상이 입력을 받는 엔티티를 따라가는지 확인한다.
    /// </summary>
    public class CameraTargetMoveViewSystemTests
    {
        private EntityStorage _storage;
        private ViewContext _viewContext;
        private GameObject _cameraTargetObject;
        private const float TOLERANCE = 0.001f;

        /// <summary>
        /// 기울어진 카메라 대상을 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _storage = new EntityStorage();
            _cameraTargetObject = new GameObject("CameraTarget");
            _cameraTargetObject.transform.SetPositionAndRotation(new Vector3(7f, 8f, 9f), Quaternion.Euler(30f, 0f, 0f));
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
        /// 이전 틱과 지금 틱 사이를 보간한 위치로 옮긴다.
        /// </summary>
        [Test]
        public void MovesToInterpolatedPosition()
        {
            CreateEntity(new Vector3(0f, 0f, 0f), new Vector3(4f, 2f, 8f), true);

            Render(0.25f);

            AssertCameraTargetPosition(new Vector3(1f, 0.5f, 2f));
        }

        /// <summary>
        /// 입력을 받지 않는 엔티티는 따라가지 않는다.
        /// </summary>
        [Test]
        public void IgnoresEntityWithoutInputReceiver()
        {
            CreateEntity(Vector3.one, Vector3.one, false);
            CreateEntity(new Vector3(5f, 0f, 5f), new Vector3(5f, 0f, 5f), true);

            Render(1f);

            AssertCameraTargetPosition(new Vector3(5f, 0f, 5f));
        }

        /// <summary>
        /// 엔티티가 돌아도 카메라 대상의 회전은 그대로 둔다.
        /// </summary>
        [Test]
        public void KeepsRotation()
        {
            CreateEntity(Vector3.zero, Vector3.one, true);
            _storage.facings.values[0] = new FacingComponent { previousYaw = 90f, currentYaw = 90f };

            Render(1f);

            Assert.That(Quaternion.Angle(_cameraTargetObject.transform.rotation, Quaternion.Euler(30f, 0f, 0f)), Is.LessThan(0.1f));
        }

        /// <summary>
        /// 입력을 받는 엔티티가 없으면 움직이지 않는다.
        /// </summary>
        [Test]
        public void StaysWithoutInputReceiver()
        {
            Render(1f);

            AssertCameraTargetPosition(new Vector3(7f, 8f, 9f));
        }

        private void CreateEntity(Vector3 previous, Vector3 current, bool hasInputReceiver)
        {
            EntityTemplate template = new EntityTemplate
            {
                position = new PositionComponent { previous = previous, current = current },
                facing = new FacingComponent()
            };
            if (hasInputReceiver)
            {
                template.inputReceiver = new InputReceiverComponent();
            }

            _storage.CreateEntity(in template);
        }

        private void Render(float interpolation)
        {
            CameraTargetMoveViewSystem.Render(_storage.inputReceivers, _storage.positions, interpolation, _viewContext);
        }

        private void AssertCameraTargetPosition(Vector3 expected)
        {
            Assert.That(Vector3.Distance(_cameraTargetObject.transform.position, expected), Is.LessThan(TOLERANCE));
        }
    }
}
