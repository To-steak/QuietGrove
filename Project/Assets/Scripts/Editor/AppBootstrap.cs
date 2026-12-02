using QuietGrove.Core;
using UnityEditor;
using UnityEngine;

namespace QuietGrove.Editor
{
    /// <summary>
    /// 에디터에서 App이 없는 씬부터 플레이하면 App 프리팹을 찾아 만든다.
    /// </summary>
    public static class AppBootstrap
    {
        private const string APP_PREFAB_FILTER = "App t:Prefab";

        // 씬의 Awake 뒤, Start 앞에 불린다. World가 Start에서 App에 등록할 수 있다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateAppIfMissing()
        {
            if (App.Instance != null || Object.FindAnyObjectByType<World>() == null)
            {
                return;
            }

            foreach (string assetGuid in AssetDatabase.FindAssets(APP_PREFAB_FILTER))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(assetGuid));
                if (prefab.TryGetComponent(out App app))
                {
                    Object.Instantiate(app);
                    return;
                }
            }

            Debug.LogError("App 컴포넌트가 붙은 App 프리팹을 찾지 못했다");
        }
    }
}
