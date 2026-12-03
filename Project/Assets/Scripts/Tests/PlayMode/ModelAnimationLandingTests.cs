#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using QuietGrove.Presentation.ViewSystems;
using QuietGrove.Records;
using QuietGrove.Systems;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TestTools;

namespace QuietGrove.Tests.PlayMode
{
    /// <summary>
    /// 떨어지다 착지할 때 착지 동작이 나오는지 확인한다. 낙하는 FallSystem으로 실제 지형 위에서 돌린다.
    /// </summary>
    public class ModelAnimationLandingTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();
        private readonly List<LandingRecord> _landingRecords = new List<LandingRecord>();
        private EntityStorage _storage;
        private ViewContext _viewContext;
        private Animator _animator;
        private TerrainLayerSingletonComponent _terrainLayer;
        // 다른 테스트의 물체와 겹치지 않는 자리
        private static readonly Vector3 ORIGIN = new Vector3(3000f, 500f, 3000f);
        private const int GROUND_LAYER = 6;
        // 15틱째에 낙하로 보는 속도가 되고 16틱째에 서는 높이 (m)
        private const float FALL_HEIGHT = 1.02f;
        // 두 번째로 떨어질 때 더하는 높이 (m). 낙하로 보는 속도로 여러 프레임을 떨어진다
        private const float SECOND_FALL_EXTRA_HEIGHT = 1f;
        private const float MINIMUM_FALL_SPEED = 5.9f;
        private const int MAXIMUM_FRAMES = 60;
        // 착지한 뒤 착지 동작을 기다리는 프레임 수
        private const int WAIT_FRAMES = 15;

        /// <summary>
        /// 실제 애니메이터와 같은 상태와 전환을 가진 모델, 땅, 그 위에 뜬 엔티티를 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            Time.captureDeltaTime = 1f / 30f;
            _landingRecords.Clear();
            _terrainLayer = new TerrainLayerSingletonComponent { layers = 1 << GROUND_LAYER };

            GameObject modelObject = Track(new GameObject("Model"));
            new GameObject("Bone").transform.SetParent(modelObject.transform);
            ModelView model = modelObject.AddComponent<ModelView>();
            _animator = modelObject.AddComponent<Animator>();
            model.animator = _animator;
            _animator.runtimeAnimatorController = CreateController();

            GameObject floor = Track(new GameObject("Floor"));
            floor.layer = GROUND_LAYER;
            floor.transform.position = ORIGIN + Vector3.down * (FALL_HEIGHT + 0.5f);
            floor.AddComponent<BoxCollider>().size = new Vector3(20f, 1f, 20f);
            Physics.SyncTransforms();

            _storage = new EntityStorage();
            _storage.CreateEntity(new EntityTemplate
            {
                position = new PositionComponent { previous = ORIGIN, current = ORIGIN },
                velocity = new VelocityComponent(),
                bodyShapeSetting = new BodyShapeSettingComponent { radius = 0.4f, height = 2f },
                walkableGroundSetting = new WalkableGroundSettingComponent { stepHeight = 0.45f, maximumSlopeDegrees = 45f },
                fallSetting = new FallSettingComponent { acceleration = 20f, maximumSpeed = 30f, slideSpeed = 5f },
                fall = new FallComponent(),
                landingSetting = new LandingSettingComponent { minimumFallSpeed = MINIMUM_FALL_SPEED, moveLockTicks = 30 },
                moveLock = new MoveLockComponent()
            });
            _viewContext = new ViewContext();
            _viewContext.models.Add(0, model);
        }

        /// <summary>
        /// 만든 것을 모두 없앤다.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            foreach (Object createdObject in _createdObjects)
            {
                Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        /// <summary>
        /// 대조: 틱마다 화면을 그리면 착지 동작이 나온다.
        /// </summary>
        /// <returns>프레임을 흘리는 코루틴</returns>
        [UnityTest]
        public IEnumerator PlaysLandingWhenFallingIsRendered()
        {
            yield return AssertLandingPlays(1);
        }

        /// <summary>
        /// 낙하 속도가 된 틱과 선 틱이 한 프레임에 들어도 착지 동작이 나온다.
        /// </summary>
        /// <returns>프레임을 흘리는 코루틴</returns>
        [UnityTest]
        public IEnumerator PlaysLandingWhenFallingIsNotRendered()
        {
            yield return AssertLandingPlays(2);
        }

        /// <summary>
        /// 착지 동작이 나오는 중에 다시 떨어지면 낙하 동작으로 바뀌고, 두 번째 착지의 착지 동작은 한 번만 나온다.
        /// </summary>
        /// <returns>프레임을 흘리는 코루틴</returns>
        [UnityTest]
        public IEnumerator PlaysLandingOnceAfterSecondFall()
        {
            yield return RenderUntilLanding(1);

            // 착지하자마자 더 높은 곳으로 옮겨, 첫 착지 동작이 나오는 중에 낙하가 그려지게 한다
            Vector3 position = ORIGIN + Vector3.up * SECOND_FALL_EXTRA_HEIGHT;
            _storage.positions.values[0] = new PositionComponent { previous = position, current = position };
            yield return RenderUntilLanding(2);

            Assert.That(
                _animator.GetCurrentAnimatorStateInfo(0).IsName("TopOfJump") || _animator.GetNextAnimatorStateInfo(0).IsName("TopOfJump"),
                Is.True,
                "착지 동작 중에 다시 떨어졌는데 낙하 동작으로 바뀌지 않았다");

            bool hasPlayed = false;
            bool hasLeft = false;
            bool hasReplayed = false;
            for (int frame = 0; frame < MAXIMUM_FRAMES; frame++)
            {
                yield return null;
                Render();
                bool isEntering = _animator.GetNextAnimatorStateInfo(0).IsName("TopToGround");
                hasPlayed |= isEntering || (!_animator.IsInTransition(0) && _animator.GetCurrentAnimatorStateInfo(0).IsName("TopToGround"));
                hasLeft |= _animator.GetCurrentAnimatorStateInfo(0).IsName("Move");
                hasReplayed |= hasLeft && isEntering;
            }

            Assert.That(hasPlayed, Is.True, "두 번째 착지의 착지 동작이 나오지 않았다");
            Assert.That(hasLeft, Is.True, "준비: 착지 동작이 끝나지 않았다");
            Assert.That(hasReplayed, Is.False, "착지 동작이 끝난 뒤 착지 동작이 또 나왔다");
        }

        private IEnumerator AssertLandingPlays(int ticksPerFrame)
        {
            yield return RenderUntilLanding(ticksPerFrame);

            bool hasPlayed = false;
            for (int frame = 0; frame < WAIT_FRAMES; frame++)
            {
                yield return null;
                Render();
                hasPlayed |= _animator.GetCurrentAnimatorStateInfo(0).IsName("TopToGround")
                    || _animator.GetNextAnimatorStateInfo(0).IsName("TopToGround");
            }

            Assert.That(hasPlayed, Is.True, $"한 프레임에 틱 {ticksPerFrame}번일 때, 이동은 잠겼는데 착지 동작이 나오지 않았다");
        }

        private IEnumerator RenderUntilLanding(int ticksPerFrame)
        {
            bool hasLanded = false;
            for (int frame = 0; frame < MAXIMUM_FRAMES && !hasLanded; frame++)
            {
                yield return null;
                for (int tickIndex = 0; tickIndex < ticksPerFrame; tickIndex++)
                {
                    Tick();
                }

                hasLanded = _landingRecords.Count > 0;
                Render();
            }

            Assert.That(hasLanded, Is.True, "준비: 착지 기록이 남지 않았다");
            Assert.That(_storage.moveLocks.values[0].remainingTicks, Is.EqualTo(30), "준비: 이동이 잠기지 않았다");
        }

        private void Tick()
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

        // World처럼 화면을 그린 뒤 기록을 비운다
        private void Render()
        {
            ModelAnimationViewSystem.Render(
                _storage.velocities,
                _storage.runs,
                _storage.falls,
                _storage.landingSettings,
                _landingRecords,
                Time.deltaTime,
                _viewContext);
            _landingRecords.Clear();
        }

        private AnimatorController CreateController()
        {
            AnimatorController controller = Track(new AnimatorController());
            controller.AddLayer("Base Layer");
            controller.AddParameter("MoveBlend", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsFalling", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Landing", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            AnimatorState move = stateMachine.AddState("Move");
            AnimatorState fall = stateMachine.AddState("TopOfJump");
            AnimatorState landing = stateMachine.AddState("TopToGround");
            move.motion = CreateClip(2f);
            fall.motion = CreateClip(0.0667f);
            landing.motion = CreateClip(1.5f);
            stateMachine.defaultState = move;

            AddTransition(move, fall, 0.1f).AddCondition(AnimatorConditionMode.If, 0f, "IsFalling");
            AnimatorStateTransition land = AddTransition(fall, landing, 0.05f);
            land.offset = 0.2f;
            land.AddCondition(AnimatorConditionMode.If, 0f, "Landing");
            // 낙하 동작이 그려지지 않은 착지는 이동 동작에서 바로 넘어간다
            AnimatorStateTransition landWithoutFall = AddTransition(move, landing, 0.05f);
            landWithoutFall.offset = 0.2f;
            landWithoutFall.AddCondition(AnimatorConditionMode.If, 0f, "Landing");
            AddTransition(fall, move, 0.1f).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsFalling");
            AddTransition(landing, fall, 0.1f).AddCondition(AnimatorConditionMode.If, 0f, "IsFalling");
            AnimatorStateTransition standUp = AddTransition(landing, move, 0.1f);
            standUp.hasExitTime = true;
            standUp.exitTime = 0.6f;
            return controller;
        }

        private static AnimatorStateTransition AddTransition(AnimatorState source, AnimatorState destination, float seconds)
        {
            AnimatorStateTransition transition = source.AddTransition(destination);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = seconds;
            return transition;
        }

        private AnimationClip CreateClip(float seconds)
        {
            AnimationClip clip = Track(new AnimationClip());
            clip.SetCurve("Bone", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, seconds, 1f));
            return clip;
        }

        private T Track<T>(T createdObject) where T : Object
        {
            _createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
#endif
