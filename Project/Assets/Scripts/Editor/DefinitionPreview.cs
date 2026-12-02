using QuietGrove.Components;
using QuietGrove.Definitions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace QuietGrove.Editor
{
    /// <summary>
    /// Definition의 모델과 몸 모양을 열린 씬과 따로 둔 무대에 겹쳐 그린다. 끌면 돌고, 휠을 굴리면 확대한다.
    /// </summary>
    public class DefinitionPreview
    {
        private readonly PreviewRenderUtility _stage = new PreviewRenderUtility();
        private GameObject _prefab;
        private GameObject _model;
        // 카메라가 바라보는 높이 (m)
        private float _centerHeight = DEFAULT_HEIGHT * 0.5f;
        // 확대하지 않았을 때 화면에 다 들어와야 하는 반지름 (m)
        private float _viewRadius = DEFAULT_HEIGHT * 0.5f;
        private float _yaw = 150f;
        private float _pitch = 10f;
        private float _zoom = 1f;
        // Definition의 타입이 달라도 이름이 같은 필드를 찾아 그린다
        private const string MODEL_PREFAB = nameof(PlayerDefinition.modelPrefab);
        private const string BODY_RADIUS = nameof(PlayerDefinition.bodyShape) + "." + nameof(BodyShapeSettingComponent.radius);
        private const string BODY_HEIGHT = nameof(PlayerDefinition.bodyShape) + "." + nameof(BodyShapeSettingComponent.height);
        private const string STEP_HEIGHT = nameof(PlayerDefinition.walkableGround) + "." + nameof(WalkableGroundSettingComponent.stepHeight);
        // 모델이 비어 있을 때 화면에 맞추는 높이 (m)
        private const float DEFAULT_HEIGHT = 2f;
        // 좁은 쪽의 시야각 (도)
        private const float FIELD_OF_VIEW = 30f;
        // 모델 둘레에 남기는 여백의 비율
        private const float VIEW_MARGIN = 1.2f;
        // 1픽셀 끌 때 도는 각도 (도)
        private const float DEGREES_PER_PIXEL = 0.5f;
        // 휠 한 단위에 바뀌는 거리의 비율
        private const float ZOOM_PER_SCROLL = 0.05f;
        private const float MINIMUM_ZOOM = 0.3f;
        private const float MAXIMUM_ZOOM = 4f;
        private const float MAXIMUM_PITCH = 85f;

        /// <summary>
        /// 무대를 만들고 조명을 놓는다.
        /// </summary>
        public DefinitionPreview()
        {
            _stage.ambientColor = Color.gray;
            _stage.lights[0].intensity = 1f;
            _stage.lights[0].transform.rotation = Quaternion.Euler(40f, 180f, 0f);
            _stage.lights[1].intensity = 0.5f;
        }

        /// <summary>
        /// 모델 칸이 있어 미리 볼 수 있는 Definition인지 알려 준다.
        /// </summary>
        /// <param name="definition">고른 Definition. 읽기만 한다</param>
        /// <returns>모델 칸이 있으면 true. 칸이 비어 있어도 true다</returns>
        public static bool CanDraw(SerializedObject definition)
        {
            return definition.FindProperty(MODEL_PREFAB) != null;
        }

        /// <summary>
        /// 모델과 몸 모양을 그리고 마우스 입력을 받는다.
        /// </summary>
        /// <param name="area">그릴 자리 (픽셀)</param>
        /// <param name="definition">고른 Definition. 읽기만 한다</param>
        public void Draw(Rect area, SerializedObject definition)
        {
            ReadMouse(area);
            if (Event.current.type != EventType.Repaint || area.width <= 1f || area.height <= 1f)
            {
                return;
            }

            UpdateModel(definition.FindProperty(MODEL_PREFAB).objectReferenceValue as GameObject);
            _stage.BeginPreview(area, GUIStyle.none);
            SetCamera(area.width / area.height);
            // 시야각을 직접 정해야 모델과 선이 같은 화면에 겹친다
            _stage.Render(true, false);
            DrawBodyShape(definition);
            _stage.EndAndDrawPreview(area);
        }

        /// <summary>
        /// 무대와 모델을 치운다. 치운 뒤에는 쓸 수 없다.
        /// </summary>
        public void Cleanup()
        {
            RemoveModel();
            _stage.Cleanup();
        }

        private void ReadMouse(Rect area)
        {
            Event current = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            switch (current.GetTypeForControl(control))
            {
                case EventType.MouseDown when area.Contains(current.mousePosition):
                    GUIUtility.hotControl = control;
                    current.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == control:
                    _yaw += current.delta.x * DEGREES_PER_PIXEL;
                    _pitch = Mathf.Clamp(_pitch + current.delta.y * DEGREES_PER_PIXEL, -MAXIMUM_PITCH, MAXIMUM_PITCH);
                    current.Use();
                    HandleUtility.Repaint();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == control:
                    GUIUtility.hotControl = 0;
                    current.Use();
                    break;
                case EventType.ScrollWheel when area.Contains(current.mousePosition):
                    _zoom = Mathf.Clamp(_zoom * (1f + current.delta.y * ZOOM_PER_SCROLL), MINIMUM_ZOOM, MAXIMUM_ZOOM);
                    current.Use();
                    HandleUtility.Repaint();
                    break;
            }
        }

        // 프리팹이 같으면 화면 크기를 다시 맞추지 않아, 에셋을 바꿔 골라도 몸 크기를 비교할 수 있다
        private void UpdateModel(GameObject prefab)
        {
            if (prefab == _prefab && (prefab == null || _model != null))
            {
                return;
            }

            RemoveModel();
            _prefab = prefab;
            _centerHeight = DEFAULT_HEIGHT * 0.5f;
            _viewRadius = DEFAULT_HEIGHT * 0.5f;
            if (prefab == null)
            {
                return;
            }

            _model = _stage.InstantiatePrefabInScene(prefab);
            // 게임처럼 발바닥 위치에 그대로 놓는다
            _model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Renderer[] renderers = _model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            _centerHeight = bounds.center.y;
            _viewRadius = Mathf.Max(bounds.extents.magnitude, 0.1f);
        }

        private void RemoveModel()
        {
            if (_model != null)
            {
                Object.DestroyImmediate(_model);
            }

            _model = null;
        }

        private void SetCamera(float aspect)
        {
            float halfAngle = FIELD_OF_VIEW * 0.5f * Mathf.Deg2Rad;
            float distance = _viewRadius * VIEW_MARGIN / Mathf.Sin(halfAngle);
            float cameraDistance = distance * _zoom;
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Camera camera = _stage.camera;
            camera.aspect = aspect;
            // 세로로 긴 칸에서는 좁은 가로에 시야각을 맞춘다
            camera.fieldOfView = 2f * Mathf.Atan(Mathf.Tan(halfAngle) / Mathf.Min(aspect, 1f)) * Mathf.Rad2Deg;
            camera.nearClipPlane = cameraDistance * 0.01f;
            camera.farClipPlane = cameraDistance + distance * 2f;
            camera.transform.SetPositionAndRotation(
                Vector3.up * _centerHeight - rotation * Vector3.forward * cameraDistance,
                rotation);
        }

        private void DrawBodyShape(SerializedObject definition)
        {
            SerializedProperty radius = definition.FindProperty(BODY_RADIUS);
            SerializedProperty height = definition.FindProperty(BODY_HEIGHT);
            if (radius == null || height == null)
            {
                return;
            }

            BodyShapeSettingComponent bodyShape = new BodyShapeSettingComponent { radius = radius.floatValue, height = height.floatValue };
            // URP가 그린 뒤에는 그리는 대상이 바뀌어 있을 수 있다
            RenderTexture.active = _stage.camera.targetTexture;
            CompareFunction previousDepthTest = Handles.zTest;
            // 인자 없이 만들면 원래 값을 저장하지 않아, 끝날 때 변환이 0이 되고 다음 선이 사라진다
            using (new Handles.DrawingScope(Matrix4x4.identity))
            {
                // 다른 창이 남긴 설정과 상관없이, 선이 모델에 가려지지 않게 한다
                Handles.zTest = CompareFunction.Always;
                Handles.SetCamera(_stage.camera);
                BodyShapeGizmo.DrawBody(Vector3.zero, in bodyShape);
                SerializedProperty stepHeight = definition.FindProperty(STEP_HEIGHT);
                if (stepHeight != null)
                {
                    WalkableGroundSettingComponent walkableGround = new WalkableGroundSettingComponent { stepHeight = stepHeight.floatValue };
                    BodyShapeGizmo.DrawObstaclePart(Vector3.zero, in bodyShape, in walkableGround);
                }
            }

            Handles.zTest = previousDepthTest;
        }
    }
}
