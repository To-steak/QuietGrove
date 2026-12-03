using System;
using System.Collections.Generic;
using QuietGrove.Definitions;
using UnityEditor;
using UnityEngine;

namespace QuietGrove.Editor
{
    /// <summary>
    /// 프로젝트의 모든 Definition 에셋을 왼쪽에 종류별로 늘어놓고, 고른 에셋의 값을 가운데에서 고치며 오른쪽에서 미리 본다.
    /// </summary>
    public class DefinitionEditorWindow : EditorWindow
    {
        // 스크립트를 다시 컴파일해도 고른 에셋이 남게 직렬화한다
        [SerializeField] private ScriptableObject _selectedAsset;
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        private SerializedObject _selectedDefinition;
        private DefinitionPreview _preview;
        private Vector2 _listScrollPosition;
        private Vector2 _valueScrollPosition;
        private const string MENU_PATH = "QuietGrove/Definition Editor";
        private const string WINDOW_TITLE = "Definition Editor";
        private const string DEFINITION_SUFFIX = "Definition";
        // 스크립트 칸은 고칠 값이 아니라 그리지 않는다
        private const string SCRIPT_PROPERTY = "m_Script";
        // 왼쪽 목록의 너비 (픽셀)
        private const float LIST_WIDTH = 180f;
        // 값 이름의 너비 (픽셀)
        private const float LABEL_WIDTH = 180f;
        // 미리보기의 너비 (픽셀)
        private const float PREVIEW_WIDTH = 260f;

        [MenuItem(MENU_PATH)]
        private static void OpenWindow()
        {
            GetWindow<DefinitionEditorWindow>(WINDOW_TITLE);
        }

        private void OnEnable()
        {
            _preview = new DefinitionPreview();
            FindAssets();
        }

        // 치우지 않으면 컴파일할 때마다 미리보기의 무대가 남는다
        private void OnDisable()
        {
            _preview?.Cleanup();
            _preview = null;
            _selectedDefinition?.Dispose();
            _selectedDefinition = null;
        }

        // 다른 탭에 가려진 동안에는 OnProjectChange가 불리지 않아, 다시 보일 때 그동안 바뀐 에셋을 찾는다
        private void OnBecameVisible()
        {
            FindAssets();
        }

        // 창이 보이는 동안 에셋을 만들거나 지우거나 옮기면 불린다
        private void OnProjectChange()
        {
            FindAssets();
            Repaint();
        }

        private void OnGUI()
        {
            if (_assets.Count == 0)
            {
                EditorGUILayout.HelpBox("Definition 에셋이 없다", MessageType.Info);
                return;
            }

            EditorGUILayout.BeginHorizontal();
            DrawList();
            DrawValues();
            DrawPreview();
            EditorGUILayout.EndHorizontal();
        }

        private void FindAssets()
        {
            _assets.Clear();
            foreach (Type definitionType in TypeCache.GetTypesDerivedFrom<ScriptableObject>())
            {
                if (definitionType.Assembly != typeof(PlayerDefinition).Assembly)
                {
                    continue;
                }

                foreach (string assetGuid in AssetDatabase.FindAssets($"t:{definitionType.Name}"))
                {
                    ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(assetGuid));
                    // 상속한 타입이나 이름이 같은 다른 타입의 에셋도 검색에 나온다
                    if (asset != null && asset.GetType() == definitionType)
                    {
                        _assets.Add(asset);
                    }
                }
            }

            _assets.Sort(CompareAssets);
            if (!_assets.Contains(_selectedAsset))
            {
                _selectedAsset = _assets.Count > 0 ? _assets[0] : null;
            }

            SelectAsset(_selectedAsset);
        }

        private static int CompareAssets(ScriptableObject left, ScriptableObject right)
        {
            int typeOrder = string.CompareOrdinal(left.GetType().Name, right.GetType().Name);
            return typeOrder != 0 ? typeOrder : EditorUtility.NaturalCompare(left.name, right.name);
        }

        private void SelectAsset(ScriptableObject asset)
        {
            _selectedDefinition?.Dispose();
            _selectedAsset = asset;
            _selectedDefinition = asset != null ? new SerializedObject(asset) : null;
        }

        private void DrawList()
        {
            _listScrollPosition = EditorGUILayout.BeginScrollView(_listScrollPosition, EditorStyles.helpBox, GUILayout.Width(LIST_WIDTH));
            // 최소 너비를 0으로 두어, 이름이 길어도 가로 스크롤 없이 목록 너비에 맞춘다
            Type previousType = null;
            foreach (ScriptableObject asset in _assets)
            {
                // 에셋을 지운 직후에는 목록을 다시 찾기 전에 그릴 수 있다
                if (asset == null)
                {
                    continue;
                }

                if (asset.GetType() != previousType)
                {
                    previousType = asset.GetType();
                    GUILayout.Label(GetTypeLabel(previousType), EditorStyles.boldLabel, GUILayout.MinWidth(0f));
                }

                bool isSelected = asset == _selectedAsset;
                if (GUILayout.Toggle(isSelected, asset.name, EditorStyles.miniButton, GUILayout.MinWidth(0f)) && !isSelected)
                {
                    // 입력하던 칸의 글자가 새로 고른 에셋의 칸에 남지 않게 한다
                    GUIUtility.keyboardControl = 0;
                    SelectAsset(asset);
                    _valueScrollPosition = Vector2.zero;
                    Repaint();
                    // 이번 이벤트의 배치는 이전 에셋에 맞춰져 있어 여기서 그리기를 끝낸다
                    GUIUtility.ExitGUI();
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private static string GetTypeLabel(Type definitionType)
        {
            string typeName = definitionType.Name;
            if (typeName.EndsWith(DEFINITION_SUFFIX, StringComparison.Ordinal))
            {
                typeName = typeName.Substring(0, typeName.Length - DEFINITION_SUFFIX.Length);
            }

            return ObjectNames.NicifyVariableName(typeName);
        }

        private void DrawValues()
        {
            _valueScrollPosition = EditorGUILayout.BeginScrollView(_valueScrollPosition);
            if (_selectedDefinition != null && _selectedDefinition.targetObject != null)
            {
                EditorGUIUtility.labelWidth = LABEL_WIDTH;
                // 다른 곳(인스펙터, 되돌리기)에서 바꾼 값을 가져온다
                _selectedDefinition.Update();
                EditorGUILayout.LabelField(_selectedAsset.name, EditorStyles.largeLabel);
                SerializedProperty property = _selectedDefinition.GetIterator();
                for (bool hasNext = property.NextVisible(true); hasNext; hasNext = property.NextVisible(false))
                {
                    if (property.propertyPath != SCRIPT_PROPERTY)
                    {
                        DrawProperty(property);
                    }
                }

                _selectedDefinition.ApplyModifiedProperties();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawPreview()
        {
            if (_selectedDefinition == null || _selectedDefinition.targetObject == null || !DefinitionPreview.CanDraw(_selectedDefinition))
            {
                return;
            }

            // 왼쪽 목록과 같은 테두리를 두르고, 테두리를 덮지 않게 안쪽에 그린다
            Rect frame = GUILayoutUtility.GetRect(
                GUIContent.none, EditorStyles.helpBox, GUILayout.Width(PREVIEW_WIDTH), GUILayout.ExpandHeight(true));
            GUI.Box(frame, GUIContent.none, EditorStyles.helpBox);
            _preview.Draw(EditorStyles.helpBox.padding.Remove(frame), _selectedDefinition);
        }

        // 컴포넌트는 접지 않고, 이름을 제목으로 두고 값을 아래에 늘어놓는다
        private static void DrawProperty(SerializedProperty property)
        {
            if (property.propertyType != SerializedPropertyType.Generic || property.isArray)
            {
                EditorGUILayout.PropertyField(property, true);
                return;
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(property.displayName, EditorStyles.boldLabel);
            EditorGUI.indentLevel++;
            SerializedProperty child = property.Copy();
            for (bool hasNext = child.NextVisible(true); hasNext && child.depth > property.depth; hasNext = child.NextVisible(false))
            {
                EditorGUILayout.PropertyField(child, true);
            }

            EditorGUI.indentLevel--;
        }
    }
}
