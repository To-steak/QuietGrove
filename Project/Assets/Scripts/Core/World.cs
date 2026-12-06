using System.Collections.Generic;
using QuietGrove.Commands;
using QuietGrove.Components;
using QuietGrove.Definitions;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.ViewSystems;
using QuietGrove.Records;
using UnityEngine;
using UnityEngine.Serialization;

namespace QuietGrove.Core
{
    /// <summary>
    /// 게임에 필요한 데이터를 들고 System과 ViewSystem을 정해진 순서로 부른다. 데이터는 모두 이 파일에 둔다.
    /// </summary>
    public partial class World : MonoBehaviour
    {
        [Header("Terrain")]
        [FormerlySerializedAs("_terrainQuery")]
        [SerializeField] private TerrainLayerSingletonComponent _terrainLayer;
        [Header("Input")]
        [SerializeField] private Transform _cameraTransform;
        [Header("Camera")]
        [SerializeField] private Transform _cameraTarget;
        [SerializeField] private CameraDefinition _cameraDefinition;
        [Header("Footstep")]
        [SerializeField] private FootstepDefinition[] _footstepDefinitions = new FootstepDefinition[0];
        [SerializeField] private FootstepDefinition _defaultFootstepDefinition;
        private readonly EntityStorage _storage = new EntityStorage();
        private readonly List<LandingRecord> _landingRecords = new List<LandingRecord>();
        private readonly List<AttackStartRecord> _attackStartRecords = new List<AttackStartRecord>();
        private readonly ViewContext _viewContext = new ViewContext();
        private InputActions _inputActions;
        // 마우스가 가리키는 곳을 찾는 카메라. Camera Transform에 붙은 것을 쓴다
        private Camera _camera;
        private MoveCommand _moveCommand;
        private AttackCommand _attackCommand;
        private CameraTurnCommand _cameraTurnCommand;

        private void Start()
        {
            if (!HasRequiredReferences())
            {
                return;
            }

            _viewContext.cameraTarget = _cameraTarget;
            _camera = _cameraTransform.GetComponent<Camera>();
            _inputActions = new InputActions();
            _inputActions.General.Enable();
            CreatePlayers();
            WarnMissingFootstepSounds();
            // CinemachineBrain은 자기 Start에서 카메라 대상의 자리를 기억한다. 그 전에 맞춰 두어야 첫 화면에서 카메라가 미끄러지지 않는다
            CameraTargetMoveViewSystem.Render(_storage.inputReceivers, _storage.positions, 1f, _viewContext);
            App.Instance.Register(this);
        }

        private void OnDestroy()
        {
            if (App.Instance != null)
            {
                App.Instance.Unregister(this);
            }

            // 필요한 참조가 비어 시작하지 않았으면 만들어지지 않았다
            if (_inputActions != null)
            {
                _inputActions.General.Disable();
                _inputActions.Dispose();
            }
        }

        private bool HasRequiredReferences()
        {
            if (App.Instance == null)
            {
                Debug.LogError("App이 없어 World를 시작하지 않는다", this);
                return false;
            }

            if (_cameraTransform == null)
            {
                Debug.LogError("World의 Camera Transform이 비어 있어 시작하지 않는다", this);
                return false;
            }

            if (!_cameraTransform.TryGetComponent(out Camera _))
            {
                Debug.LogError("World의 Camera Transform에 Camera가 없어 시작하지 않는다. 마우스가 가리키는 곳을 찾을 수 없다", this);
                return false;
            }

            if (_cameraTarget == null)
            {
                Debug.LogError("World의 Camera Target이 비어 있어 시작하지 않는다", this);
                return false;
            }

            if (_cameraDefinition == null)
            {
                Debug.LogError("World의 Camera Definition이 비어 있어 시작하지 않는다", this);
                return false;
            }

            if (_terrainLayer.layers == 0)
            {
                Debug.LogError("World의 Terrain Layer가 비어 있어 시작하지 않는다", this);
                return false;
            }

            return true;
        }
    }
}
