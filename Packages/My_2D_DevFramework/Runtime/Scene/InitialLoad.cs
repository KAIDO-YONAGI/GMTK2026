using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 启动加载器：唤醒时登记常驻场景并以 Additive 模式逐个加载。
/// 常驻场景由 PersistentSceneRegistry 记录，SceneChanger 永不卸载它们。
/// </summary>
public class InitialLoad : MonoBehaviour
{
    [Tooltip("启动时以叠加模式加载并持续保留的场景。")]
    [SerializeField] private List<GameSceneSO> persistentScenes = new List<GameSceneSO>();

    private void Awake()
    {
        Debug.Assert(persistentScenes != null, nameof(persistentScenes), this);
        for (int i = 0; i < persistentScenes.Count; i++)
            Debug.Assert(persistentScenes[i] != null, $"{nameof(persistentScenes)}[{i}]", this);

        PersistentSceneRegistry.Register(persistentScenes);
        StartCoroutine(LoadPersistentScenes());
    }

    private IEnumerator LoadPersistentScenes()
    {
        foreach (GameSceneSO sceneReference in persistentScenes)
        {
            string sceneName = sceneReference.sceneName;
            if (string.IsNullOrWhiteSpace(sceneName))
            {
#if UNITY_EDITOR
                Debug.LogError($"[InitialLoad] 场景资源“{sceneReference.name}”未指定场景，无法加载。");
#endif
                continue;
            }

            Scene loadedScene = SceneManager.GetSceneByName(sceneName);
            if (loadedScene.IsValid() && loadedScene.isLoaded)
                continue;

            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
#if UNITY_EDITOR
                Debug.LogError($"[InitialLoad] 无法加载场景“{sceneName}”，请先在对应的 GameSceneSO 中指定场景。");
#endif
                continue;
            }

            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            while (loadOperation != null && !loadOperation.isDone)
                yield return null;
        }
    }
}
