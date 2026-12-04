using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace QuietGrove.Editor
{
    /// <summary>
    /// 고른 모델 아래에 있는 유니티짱 스프링 본(SpringBone, SpringCollider, SpringManager)의 거리 값을 한 배율로 곱한다.
    /// 스프링 본은 반지름과 힘을 실제 거리(m)로 써서 모델의 크기를 따라가지 않으므로, 모델의 크기를 바꾼 만큼 이 값도 곱해야 한다.
    /// </summary>
    public class SpringBoneScaleWindow : EditorWindow
    {
        // 스크립트를 다시 컴파일해도 고른 모델과 배율이 남게 직렬화한다
        [SerializeField] private GameObject _model;
        [SerializeField] private float _multiplier = 2f;
        private readonly List<MonoBehaviour> _springBones = new List<MonoBehaviour>();
        private readonly List<MonoBehaviour> _springColliders = new List<MonoBehaviour>();
        private readonly List<MonoBehaviour> _springManagers = new List<MonoBehaviour>();
        private const string MENU_PATH = "QuietGrove/Spring Bone Scale";
        private const string WINDOW_TITLE = "Spring Bone Scale";
        private const string UNDO_NAME = "Spring Bone Scale";
        // 유니티짱 스크립트는 git이 무시하는 폴더에 있어, 어셈블리를 참조하지 않고 타입 이름으로 찾는다
        private const string SPRING_BONE_TYPE = "UnityChan.SpringBone";
        private const string SPRING_COLLIDER_TYPE = "UnityChan.SpringCollider";
        private const string SPRING_MANAGER_TYPE = "UnityChan.SpringManager";
        // 곱하는 값의 직렬화 이름. 끌림(dragForce)은 비율이라 크기와 상관없어 곱하지 않는다
        private const string RADIUS_PROPERTY = "radius";
        private const string STIFFNESS_FORCE_PROPERTY = "stiffnessForce";
        private const string SPRING_FORCE_PROPERTY = "springForce";
        // 개별 설정을 끈 SpringBone은 SpringManager의 이 값을 받아 쓴다
        private const string BASE_STIFFNESS_FORCE_PROPERTY = "m_baseStiffnessForce";

        [MenuItem(MENU_PATH)]
        private static void OpenWindow()
        {
            SpringBoneScaleWindow window = GetWindow<SpringBoneScaleWindow>(WINDOW_TITLE);
            if (window._model == null && Selection.activeGameObject != null)
            {
                window._model = Selection.activeGameObject;
            }
        }

        private void OnGUI()
        {
            _model = (GameObject)EditorGUILayout.ObjectField("모델", _model, typeof(GameObject), true);
            _multiplier = EditorGUILayout.FloatField("배율", _multiplier);

            if (_model == null)
            {
                EditorGUILayout.HelpBox("프리팹 모드의 루트나 프로젝트의 프리팹을 넣는다", MessageType.Info);
                return;
            }

            FindSpringComponents();
            EditorGUILayout.LabelField("SpringBone", _springBones.Count.ToString());
            EditorGUILayout.LabelField("SpringCollider", _springColliders.Count.ToString());
            EditorGUILayout.LabelField("SpringManager", _springManagers.Count.ToString());

            EditorGUILayout.HelpBox(
                "반지름(radius), 되돌아오는 힘(stiffnessForce, m_baseStiffnessForce), 당기는 힘(springForce)을 배율로 곱한다.\n"
                + "누를 때마다 곱하므로 두 번 누르면 두 번 곱해진다. 되돌리려면 Ctrl+Z를 누른다.",
                MessageType.None);

            bool hasSpringComponent = _springBones.Count + _springColliders.Count + _springManagers.Count > 0;
            using (new EditorGUI.DisabledScope(!hasSpringComponent || _multiplier <= 0f))
            {
                if (GUILayout.Button("곱하기"))
                {
                    MultiplyValues();
                }
            }
        }

        private void FindSpringComponents()
        {
            _springBones.Clear();
            _springColliders.Clear();
            _springManagers.Clear();
            foreach (MonoBehaviour component in _model.GetComponentsInChildren<MonoBehaviour>(true))
            {
                // 스크립트를 잃은 컴포넌트는 null로 들어온다
                if (component == null)
                {
                    continue;
                }

                string typeName = component.GetType().FullName;
                if (typeName == SPRING_BONE_TYPE)
                {
                    _springBones.Add(component);
                }
                else if (typeName == SPRING_COLLIDER_TYPE)
                {
                    _springColliders.Add(component);
                }
                else if (typeName == SPRING_MANAGER_TYPE)
                {
                    _springManagers.Add(component);
                }
            }
        }

        private void MultiplyValues()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(UNDO_NAME);
            int undoGroup = Undo.GetCurrentGroup();

            foreach (MonoBehaviour springBone in _springBones)
            {
                SerializedObject serializedBone = new SerializedObject(springBone);
                MultiplyFloat(serializedBone, RADIUS_PROPERTY);
                MultiplyFloat(serializedBone, STIFFNESS_FORCE_PROPERTY);
                MultiplyVector(serializedBone, SPRING_FORCE_PROPERTY);
                serializedBone.ApplyModifiedProperties();
            }

            foreach (MonoBehaviour springCollider in _springColliders)
            {
                SerializedObject serializedCollider = new SerializedObject(springCollider);
                MultiplyFloat(serializedCollider, RADIUS_PROPERTY);
                serializedCollider.ApplyModifiedProperties();
            }

            foreach (MonoBehaviour springManager in _springManagers)
            {
                SerializedObject serializedManager = new SerializedObject(springManager);
                MultiplyFloat(serializedManager, BASE_STIFFNESS_FORCE_PROPERTY);
                serializedManager.ApplyModifiedProperties();
            }

            Undo.CollapseUndoOperations(undoGroup);

            // 프로젝트의 프리팹을 바로 고쳤으면 파일에 쓴다. 프리팹 모드에서는 사용자가 저장한다
            if (EditorUtility.IsPersistent(_model))
            {
                AssetDatabase.SaveAssetIfDirty(_model);
            }

            Debug.Log(
                $"{_model.name}의 스프링 값을 {_multiplier}배로 곱했다 "
                + $"(SpringBone {_springBones.Count}, SpringCollider {_springColliders.Count}, SpringManager {_springManagers.Count})",
                _model);
        }

        private void MultiplyFloat(SerializedObject serializedObject, string propertyName)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning($"{serializedObject.targetObject.name}에 {propertyName} 값이 없어 곱하지 않았다", serializedObject.targetObject);
                return;
            }

            property.floatValue *= _multiplier;
        }

        private void MultiplyVector(SerializedObject serializedObject, string propertyName)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning($"{serializedObject.targetObject.name}에 {propertyName} 값이 없어 곱하지 않았다", serializedObject.targetObject);
                return;
            }

            property.vector3Value *= _multiplier;
        }
    }
}
