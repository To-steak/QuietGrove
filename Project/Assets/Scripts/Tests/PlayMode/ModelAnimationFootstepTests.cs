#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Definitions;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using QuietGrove.Presentation.ViewSystems;
using QuietGrove.Records;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.TestTools;

namespace QuietGrove.Tests.PlayMode
{
    /// <summary>
    /// MoveBlend로 동작이 섞이는 동안의 발자국 소리를 확인한다. ModelAnimationViewSystem과 FootstepSoundViewSystem을 World의 순서대로 부른다.
    /// </summary>
    public class ModelAnimationFootstepTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();
        private readonly List<LandingRecord> _landingRecords = new List<LandingRecord>();
        private EntityStorage _storage;
        private ViewContext _viewContext;
        private ModelView _model;
        private FootstepDefinition _default;
        private const float FRAME_SECONDS = 1f / 60f;
        // 걷기와 달리기에서 같은 순간에 같은 발이 닿게 하는, 달리기 클립의 Cycle Offset. 실제 클립의 값과 같아야 한다
        private const float RUN_CYCLE_OFFSET = 0.208f;
        // 동작이 다 섞일 때까지 움직이는 프레임 수
        private const int SETTLE_FRAMES = 60;
        // 멈추는 시점을 동작의 한 바퀴에 걸쳐 옮겨 본다
        private const int PHASE_COUNT = 18;
        private const int PHASE_STEP_FRAMES = 4;
        private const int STOP_FRAMES = 40;
        // 걷기와 달리기를 바꾼 뒤 소리를 듣는 프레임 수
        private const int CHANGE_FRAMES = 90;
        // 소리 간격은 걷기 0.6초, 달리기 0.4초다. 두 동작의 발이 닿는 시점이 어긋나면, 바뀔 때는 걸음마다 한 번씩 나도 간격이 변한다
        // 걷다가 달릴 때 이보다 짧으면 한 걸음에 두 번 난 것이다 (초)
        private const float SHORTEST_INTERVAL = 0.3f;
        // 달리다가 걸을 때 이보다 길면 한 걸음의 소리가 빠진 것이다 (초)
        private const float LONGEST_INTERVAL = 0.75f;

        /// <summary>
        /// 실제 클립과 길이, 이벤트 시점, Cycle Offset이 같은 블렌드 트리를 가진 모델을 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            Time.captureDeltaTime = FRAME_SECONDS;

            BlendTree blendTree = Track(new BlendTree());
            blendTree.blendParameter = "MoveBlend";
            blendTree.useAutomaticThresholds = false;
            blendTree.AddChild(CreateClip(2f, 0f), 0f);
            blendTree.AddChild(CreateClip(1.2f, 0f, 0.2f, 0.8f), 1f);
            blendTree.AddChild(CreateClip(0.8f, RUN_CYCLE_OFFSET, 0.3f, 0.7f), 2f);

            AnimatorController controller = Track(new AnimatorController());
            controller.AddLayer("Base Layer");
            controller.AddParameter("MoveBlend", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsFalling", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Landing", AnimatorControllerParameterType.Trigger);
            controller.layers[0].stateMachine.AddState("Move").motion = blendTree;

            GameObject modelObject = Track(new GameObject("Model"));
            new GameObject("Bone").transform.SetParent(modelObject.transform);
            _model = modelObject.AddComponent<ModelView>();
            _model.audioSource = modelObject.AddComponent<AudioSource>();
            _model.animator = modelObject.AddComponent<Animator>();
            _model.animator.runtimeAnimatorController = controller;

            _default = Track(ScriptableObject.CreateInstance<FootstepDefinition>());
            _default.sound = Track(AudioClip.Create("Footstep", 4800, 1, 48000, false));
            _default.runSound = Track(AudioClip.Create("RunFootstep", 4800, 1, 48000, false));

            _storage = new EntityStorage();
            _storage.CreateEntity(new EntityTemplate
            {
                position = new PositionComponent(),
                velocity = new VelocityComponent(),
                run = new RunComponent(),
                fall = new FallComponent()
            });
            _viewContext = new ViewContext();
            _viewContext.models.Add(_storage.positions.GetEntity(0), _model);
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
        /// 달리다 멈추면, 멈춘 뒤에 발자국 소리가 나지 않는다.
        /// </summary>
        /// <returns>프레임을 흘리는 코루틴</returns>
        [UnityTest]
        public IEnumerator StaysSilentAfterStoppingFromRun()
        {
            yield return AssertSilentAfterStopping(6f, true, "달리다");
        }

        /// <summary>
        /// 걷다 멈추면, 멈춘 뒤에 발자국 소리가 나지 않는다.
        /// </summary>
        /// <returns>프레임을 흘리는 코루틴</returns>
        [UnityTest]
        public IEnumerator StaysSilentAfterStoppingFromWalk()
        {
            yield return AssertSilentAfterStopping(3f, false, "걷다");
        }

        /// <summary>
        /// 대조: 걷는 동안에는 발자국 소리가 난다.
        /// </summary>
        /// <returns>프레임을 흘리는 코루틴</returns>
        [UnityTest]
        public IEnumerator PlaysSoundWhileWalking()
        {
            SetMovement(3f, false);
            yield return Advance(SETTLE_FRAMES);
            _model.audioSource.resource = null;

            yield return Advance(SETTLE_FRAMES + SETTLE_FRAMES);

            Assert.That(_model.audioSource.resource != null, Is.True, "걷는 동안 발자국 소리가 나지 않았다");
        }

        /// <summary>
        /// 달리는 동안에는 달리는 발자국 소리가 난다.
        /// </summary>
        /// <returns>프레임을 흘리는 코루틴</returns>
        [UnityTest]
        public IEnumerator PlaysRunSoundWhileRunning()
        {
            SetMovement(6f, true);
            yield return Advance(SETTLE_FRAMES);
            _model.audioSource.resource = null;

            yield return Advance(SETTLE_FRAMES + SETTLE_FRAMES);

            Assert.That(_model.audioSource.resource, Is.SameAs(_default.runSound), "달리는 동안 달리는 발자국 소리가 나지 않았다");
        }

        /// <summary>
        /// 걷다가 달리기 시작할 때, 한 걸음에 발자국 소리가 두 번 나지 않는다.
        /// </summary>
        /// <returns>프레임을 흘리는 코루틴</returns>
        [UnityTest]
        public IEnumerator DoesNotDoubleSoundWhenStartingToRun()
        {
            yield return AssertIntervalsAfterChange(false, true, SHORTEST_INTERVAL, float.MaxValue);
        }

        /// <summary>
        /// 달리다가 걷기 시작할 때, 발자국 소리가 빠지지 않는다.
        /// </summary>
        /// <returns>프레임을 흘리는 코루틴</returns>
        [UnityTest]
        public IEnumerator DoesNotSkipSoundWhenSlowingToWalk()
        {
            yield return AssertIntervalsAfterChange(true, false, 0f, LONGEST_INTERVAL);
        }

        /// <summary>
        /// 대조: 걷기나 달리기를 바꾸지 않으면 발자국 소리의 간격이 고르다.
        /// </summary>
        /// <param name="isRunning">달리는지</param>
        /// <returns>프레임을 흘리는 코루틴</returns>
        [UnityTest]
        public IEnumerator KeepsIntervalWithoutChange([Values(false, true)] bool isRunning)
        {
            yield return AssertIntervalsAfterChange(isRunning, isRunning, SHORTEST_INTERVAL, LONGEST_INTERVAL);
        }

        private IEnumerator AssertIntervalsAfterChange(bool isRunningBefore, bool isRunningAfter, float shortest, float longest)
        {
            int shortCount = 0;
            int longCount = 0;
            List<float> soundTimes = new List<float>();
            for (int phase = 0; phase < PHASE_COUNT; phase++)
            {
                SetMovement(isRunningBefore ? 6f : 3f, isRunningBefore);
                yield return Advance(SETTLE_FRAMES);

                soundTimes.Clear();
                yield return RecordSounds(SETTLE_FRAMES + phase * PHASE_STEP_FRAMES, soundTimes);
                SetMovement(isRunningAfter ? 6f : 3f, isRunningAfter);
                yield return RecordSounds(CHANGE_FRAMES, soundTimes);

                Assert.That(soundTimes.Count, Is.GreaterThan(2), "발자국 소리가 나지 않아 간격을 잴 수 없다");
                bool hasShort = false;
                bool hasLong = false;
                for (int soundIndex = 1; soundIndex < soundTimes.Count; soundIndex++)
                {
                    float interval = soundTimes[soundIndex] - soundTimes[soundIndex - 1];
                    hasShort |= interval < shortest;
                    hasLong |= interval > longest;
                }

                shortCount += hasShort ? 1 : 0;
                longCount += hasLong ? 1 : 0;
            }

            Assert.That(
                new[] { shortCount, longCount },
                Is.EqualTo(new[] { 0, 0 }),
                $"{PHASE_COUNT}번 가운데 한 걸음에 발자국 소리가 두 번 난 횟수 {shortCount}, 한 걸음의 소리가 빠진 횟수 {longCount}");
        }

        private IEnumerator RecordSounds(int frames, List<float> soundTimes)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                yield return null;
                _model.audioSource.resource = null;
                RenderFrame();
                if (_model.audioSource.resource != null)
                {
                    soundTimes.Add(Time.time);
                }
            }
        }

        private IEnumerator AssertSilentAfterStopping(float speed, bool isRunning, string movement)
        {
            int soundCount = 0;
            for (int phase = 0; phase < PHASE_COUNT; phase++)
            {
                SetMovement(speed, isRunning);
                yield return Advance(SETTLE_FRAMES + phase * PHASE_STEP_FRAMES);

                SetMovement(0f, false);
                // 멈추기 전에 남은 표시가 소리를 내는 것은 세지 않는다
                yield return Advance(1);
                _model.audioSource.resource = null;
                yield return Advance(STOP_FRAMES);
                if (_model.audioSource.resource != null)
                {
                    soundCount++;
                }
            }

            Assert.That(soundCount, Is.EqualTo(0), $"{movement} 멈춘 {PHASE_COUNT}번 가운데, 멈춘 뒤에 발자국 소리가 난 횟수");
        }

        private IEnumerator Advance(int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                yield return null;
                RenderFrame();
            }
        }

        private void RenderFrame()
        {
            ModelAnimationViewSystem.Render(
                _storage.velocities,
                _storage.runs,
                _storage.falls,
                _storage.landingSettings,
                _landingRecords,
                Time.deltaTime,
                _viewContext);
            TerrainLayerSingletonComponent terrainLayer = new TerrainLayerSingletonComponent();
            FootstepSoundViewSystem.Render(
                _storage.positions,
                _storage.velocities,
                _storage.runs,
                _storage.falls,
                in terrainLayer,
                new FootstepDefinition[0],
                _default,
                _viewContext);
        }

        private void SetMovement(float speed, bool isRunning)
        {
            _storage.velocities.values[0].value = new Vector3(0f, 0f, speed);
            _storage.runs.values[0].isRunning = isRunning;
        }

        private AnimationClip CreateClip(float seconds, float cycleOffset, params float[] footstepSeconds)
        {
            AnimationClip clip = Track(new AnimationClip());
            clip.SetCurve("Bone", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0f, 0f, seconds, 1f));
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.cycleOffset = cycleOffset;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AnimationEvent[] events = new AnimationEvent[footstepSeconds.Length];
            for (int eventIndex = 0; eventIndex < events.Length; eventIndex++)
            {
                events[eventIndex] = new AnimationEvent { functionName = "OnFootstep", time = footstepSeconds[eventIndex] };
            }

            AnimationUtility.SetAnimationEvents(clip, events);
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
