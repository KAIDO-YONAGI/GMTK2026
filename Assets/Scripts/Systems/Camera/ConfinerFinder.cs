using UnityEngine;
using Cinemachine;

/// <summary>
/// 把当前关卡中 tagged 为 Confiner 的碰撞体交给相机约束。
/// 只响应场景组加载完成事件，此时 SceneChanger 已记录目标场景，可按场景类型区分处理：
/// 菜单场景本来就没有关卡边界，静默清空；关卡场景缺边界才告警。
/// </summary>
public class ConfinerFinder : MonoBehaviour
{
    [Tooltip("场景组加载完成事件。加载结束后按当前场景类型查找边界。")]
    [SerializeField] private VoidEventSO sceneLoadedEvent;

    private CinemachineConfiner2D confiner;

    void Awake()
    {
        confiner = GetComponent<CinemachineConfiner2D>();
    }

    void OnEnable()
    {
        if (sceneLoadedEvent != null)
            sceneLoadedEvent.VoidEvent += OnSceneLoaded;
    }

    void OnDisable()
    {
        if (sceneLoadedEvent != null)
            sceneLoadedEvent.VoidEvent -= OnSceneLoaded;
    }

    private void OnSceneLoaded()
    {
        GameSceneSO currentScene = SceneChanger.Instance != null
            ? SceneChanger.Instance.GetCurrentGameScene()
            : null;

        // 菜单场景没有关卡边界，清掉上一关的引用即可。
        if (currentScene == null || currentScene.sceneType == MyEnums.SceneType.Menu)
        {
            ClearConfiner();
            return;
        }

        GameObject obj = GameObject.FindGameObjectWithTag("Confiner");

        if (obj == null)
        {
            ClearConfiner();
#if UNITY_EDITOR
            Debug.LogWarning($"Can't find Confiner in scene '{currentScene.sceneName}'");
#endif
            return;
        }

        Collider2D col = obj.GetComponent<Collider2D>();

        if (col == null)
        {
            Debug.LogWarning($"No Confiner Collider2D on '{obj.name}'");
            return;
        }

        confiner.m_BoundingShape2D = col;

        // ⭐ 必须刷新
        confiner.InvalidateCache();
    }

    // 清空旧边界：上一关卸载后其碰撞体已销毁，避免相机继续持有失效引用。
    private void ClearConfiner()
    {
        if (confiner == null || confiner.m_BoundingShape2D == null)
            return;

        confiner.m_BoundingShape2D = null;
        confiner.InvalidateCache();
    }
}
