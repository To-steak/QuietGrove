using System.Collections;
using NUnit.Framework;
using QuietGrove.Authoring;
using QuietGrove.Components;
using QuietGrove.Core;
using QuietGrove.Definitions;
using QuietGrove.Presentation.Views;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.TestTools;

namespace QuietGrove.Tests.PlayMode
{
    /// <summary>
    /// World가 시작할 때의 화면을 확인한다. 씬 파일 대신 World와 카메라를 만들어 한꺼번에 켠다.
    /// </summary>
    public class WorldTests
    {
        private GameObject _appObject;
        private GameObject _sceneRoot;
        private GameObject _modelPrefabHolder;
        private PlayerDefinition _definition;
        private CameraDefinition _cameraDefinition;
        private Transform _cameraTarget;
        private Transform _camera;
        private static readonly Vector3 CHARACTER_POSITION = new Vector3(30f, 2f, 20f);
        private static readonly Quaternion CAMERA_ROTATION = Quaternion.Euler(30f, 0f, 0f);
        private const float ARM_LENGTH = 1.5f;
        private const float CAMERA_DISTANCE = 10f;
        private const float TOLERANCE = 0.1f;
        private const int MAXIMUM_WAIT_FRAMES = 30;

        /// <summary>
        /// 프레임 시간을 60분의 1초로 고정한다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            Time.captureDeltaTime = 1f / 60f;
        }

        /// <summary>
        /// 만든 오브젝트를 모두 없앤다.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(_sceneRoot);
            Object.Destroy(_appObject);
            Object.Destroy(_modelPrefabHolder);
            Object.Destroy(_definition);
            Object.Destroy(_cameraDefinition);
            foreach (ModelView model in Object.FindObjectsByType<ModelView>(FindObjectsSortMode.None))
            {
                Object.Destroy(model.gameObject);
            }
        }

        /// <summary>
        /// 카메라 대상이 캐릭터와 떨어져 놓여 있어도, 첫 화면부터 카메라가 캐릭터를 비춘다.
        /// </summary>
        /// <returns>프레임을 흘리는 코루틴</returns>
        [UnityTest]
        public IEnumerator CameraStartsAtCharacterWhenTargetIsPlacedElsewhere()
        {
            yield return StartWorld(new Vector3(0f, 2f, 0f));

            AssertCameraAtCharacter();
        }

        /// <summary>
        /// 대조: 카메라 대상이 캐릭터 자리에 놓여 있으면 첫 화면부터 카메라가 캐릭터를 비춘다.
        /// </summary>
        /// <returns>프레임을 흘리는 코루틴</returns>
        [UnityTest]
        public IEnumerator CameraStartsAtCharacterWhenTargetIsPlacedAtCharacter()
        {
            yield return StartWorld(CHARACTER_POSITION);

            AssertCameraAtCharacter();
        }

        // 켠 뒤, 카메라 대상이 캐릭터에 간 첫 프레임까지 기다린다
        private IEnumerator StartWorld(Vector3 cameraTargetPosition)
        {
            CreateScene(cameraTargetPosition);
            _appObject = new GameObject("App", typeof(App));
            _appObject.AddComponent<EndOfFrameActivator>().target = _sceneRoot;

            // 모델이 생긴 프레임이 World가 그린 첫 화면이다
            for (int frameIndex = 0; frameIndex < MAXIMUM_WAIT_FRAMES; frameIndex++)
            {
                yield return null;
                if (Object.FindAnyObjectByType<ModelView>() != null)
                {
                    break;
                }
            }

            Assert.That(
                Vector3.Distance(_cameraTarget.position, CHARACTER_POSITION),
                Is.LessThan(TOLERANCE),
                "준비 실패: World가 시작하지 않았거나 카메라 대상이 캐릭터에 가지 않았다");
        }

        private void CreateScene(Vector3 cameraTargetPosition)
        {
            _sceneRoot = new GameObject("SceneRoot");
            _sceneRoot.SetActive(false);

            World world = CreateChild("World", Vector3.zero).AddComponent<World>();

            GameObject ground = CreateChild("Ground", CHARACTER_POSITION + Vector3.down * 0.5f);
            ground.AddComponent<BoxCollider>().size = new Vector3(10f, 1f, 10f);

            _cameraTarget = CreateChild("CameraTarget", cameraTargetPosition).transform;
            _cameraTarget.rotation = CAMERA_ROTATION;

            GameObject cameraObject = CreateChild("Main Camera", Vector3.zero);
            cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<CinemachineBrain>();
            _camera = cameraObject.transform;

            // Sample 씬의 CM_Shoulder와 같은 값. 장애물 회피는 이 확인과 상관없어 끈다
            GameObject followCameraObject = CreateChild("CM_Shoulder", Vector3.zero);
            followCameraObject.AddComponent<CinemachineCamera>().Follow = _cameraTarget;
            CinemachineThirdPersonFollow follow = followCameraObject.AddComponent<CinemachineThirdPersonFollow>();
            follow.Damping = new Vector3(0.1f, 0.5f, 0.3f);
            follow.ShoulderOffset = Vector3.zero;
            follow.VerticalArmLength = ARM_LENGTH;
            follow.CameraDistance = CAMERA_DISTANCE;
            follow.AvoidObstacles.Enabled = false;

            _modelPrefabHolder = new GameObject("ModelPrefabHolder");
            _modelPrefabHolder.SetActive(false);
            GameObject modelPrefab = new GameObject("Model");
            modelPrefab.transform.SetParent(_modelPrefabHolder.transform);
            modelPrefab.AddComponent<ModelView>().animator = modelPrefab.AddComponent<Animator>();
            _definition = ScriptableObject.CreateInstance<PlayerDefinition>();
            _definition.modelPrefab = modelPrefab;
            CreateChild("PlayerAuthoring", CHARACTER_POSITION).AddComponent<PlayerAuthoring>().definition = _definition;

            _cameraDefinition = ScriptableObject.CreateInstance<CameraDefinition>();

            PrivateFieldAccess.Set(world, "_terrainLayer", new TerrainLayerSingletonComponent { layers = 1 << ground.layer });
            PrivateFieldAccess.Set(world, "_cameraTransform", _camera);
            PrivateFieldAccess.Set(world, "_cameraTarget", _cameraTarget);
            PrivateFieldAccess.Set(world, "_cameraDefinition", _cameraDefinition);
        }

        private GameObject CreateChild(string childName, Vector3 position)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(_sceneRoot.transform);
            child.transform.position = position;
            return child;
        }

        private void AssertCameraAtCharacter()
        {
            // CinemachineThirdPersonFollow의 VerticalArmLength는 카메라 대상의 피치만큼 함께 기운다
            Vector3 expected = CHARACTER_POSITION + CAMERA_ROTATION * new Vector3(0f, ARM_LENGTH, -CAMERA_DISTANCE);
            float distance = Vector3.Distance(_camera.position, expected);
            Assert.That(
                distance,
                Is.LessThan(TOLERANCE),
                $"첫 화면에서 카메라가 캐릭터를 비추는 자리에서 {distance:F2}m 떨어져 있다. 카메라 {_camera.position}, 맞는 자리 {expected}");
        }
    }
}
