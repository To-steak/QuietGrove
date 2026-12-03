using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using QuietGrove.Presentation.ViewSystems;
using UnityEditor.Animations;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 속도와 달리는 상태가 애니메이터의 MoveBlend로 바뀌는지 확인한다.
    /// </summary>
    public class ModelAnimationViewSystemTests
    {
        private EntityStorage _storage;
        private ViewContext _viewContext;
        private GameObject _gameObject;
        private AnimatorController _controller;
        private const string MOVE_BLEND = "MoveBlend";
        private const float FRAME_SECONDS = 0.02f;
        private const int SETTLE_FRAMES = 100;
        private const float TOLERANCE = 0.01f;

        /// <summary>
        /// MoveBlend 파라미터만 있는 애니메이터를 붙인 모델을 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _storage = new EntityStorage();
            _viewContext = new ViewContext();
            _controller = new AnimatorController();
            _controller.AddLayer("Base Layer");
            _controller.AddParameter(MOVE_BLEND, AnimatorControllerParameterType.Float);
            _gameObject = new GameObject("Model");
            ModelView model = _gameObject.AddComponent<ModelView>();
            model.animator = _gameObject.AddComponent<Animator>();
            model.animator.runtimeAnimatorController = _controller;
            _viewContext.models.Add(0, model);
        }

        /// <summary>
        /// 만든 오브젝트를 없앤다.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
            Object.DestroyImmediate(_controller);
        }

        /// <summary>
        /// 멈추면 0, 걸으면 1, 달리면 2가 된다.
        /// </summary>
        /// <param name="speed">지금 속도의 크기 (m/s)</param>
        /// <param name="isRunning">달리는지</param>
        /// <param name="expected">기대하는 MoveBlend</param>
        [TestCase(0f, false, 0f)]
        [TestCase(3f, false, 1f)]
        [TestCase(6f, true, 2f)]
        public void SettlesAtBlendOfMovement(float speed, bool isRunning, float expected)
        {
            CreateEntity(speed, new RunComponent { isRunning = isRunning });

            Render(SETTLE_FRAMES);

            Assert.That(GetMoveBlend(), Is.EqualTo(expected).Within(TOLERANCE));
        }

        /// <summary>
        /// 달리는 상태가 없는 엔티티는 움직이면 걷기가 된다.
        /// </summary>
        [Test]
        public void EntityWithoutRunWalks()
        {
            CreateEntity(3f, null);

            Render(SETTLE_FRAMES);

            Assert.That(GetMoveBlend(), Is.EqualTo(1f).Within(TOLERANCE));
        }

        /// <summary>
        /// 값이 한 프레임에 튀지 않고 조금씩 바뀐다.
        /// </summary>
        [Test]
        public void ChangesGradually()
        {
            CreateEntity(6f, new RunComponent { isRunning = true });

            Render(1);

            Assert.That(GetMoveBlend(), Is.GreaterThan(0f).And.LessThan(1f));
        }

        private void CreateEntity(float speed, RunComponent? run)
        {
            _storage.CreateEntity(new EntityTemplate
            {
                velocity = new VelocityComponent { value = new Vector3(0f, 0f, speed) },
                run = run
            });
        }

        private void Render(int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                ModelAnimationViewSystem.Render(_storage.velocities, _storage.runs, FRAME_SECONDS, _viewContext);
            }
        }

        private float GetMoveBlend()
        {
            return _viewContext.models[0].animator.GetFloat(MOVE_BLEND);
        }
    }
}
