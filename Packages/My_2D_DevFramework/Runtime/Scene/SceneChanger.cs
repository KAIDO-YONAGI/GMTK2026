using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 场景切换管理器：负责场景组的加载、卸载和过渡动画。
/// 切换的唯一入口是 <see cref="RequestSceneLoad"/>：先广播 loadEventSO，让订阅方在切换开始前同步收尾，
/// 再执行切换流程；先后顺序就是入口内两条语句的顺序。
/// 采用多场景加载：每次请求针对一个完整 Additive 场景组，整组卸载旧内容场景后按顺序加载；
/// PersistentSceneRegistry 注册的常驻场景不参与卸载。
/// </summary>
public class SceneChanger : YSingleton<SceneChanger>
{
    [Header("初始配置")]
    [Tooltip("启动时玩家的初始位置。游戏开始时传送到这里；后续换场景则使用请求位置或场景 SO 的出生点。")]
    [SerializeField] private Vector3 initialPosition = Vector3.zero;

    [Tooltip("启动时自动加载的初始场景组。按列表顺序以 Additive 模式加载，通常配置为菜单场景组。")]
    [SerializeField] private List<GameSceneSO> firstSceneToLoad = new List<GameSceneSO>();

    [Tooltip("场景切换后的玩家传送目标。框架不依赖具体玩家脚本；留空表示由宿主项目自行处理玩家落位。")]
    [SerializeField] private GameObject player;

    [Header("淡入淡出配置")]
    [Tooltip("场景过渡的淡入淡出时长（秒）。以真实时间计算，不受暂停影响。")]
    [SerializeField] private float fadeDuration = 1f;

    [Tooltip("过渡遮罩的画布组。未配置过渡动画控制器时，用它以代码改变透明度形成黑屏；淡入时阻挡输入。")]
    [SerializeField] private CanvasGroup fadeCanva;

    [Tooltip("过渡动画控制器数组。已配置时播放 FadeIn/FadeOut 动画；未配置时改用过渡遮罩的代码渐变，两者二选一。")]
    [SerializeField] private Animator[] transitionImagesDuringFade;

    [Header("事件")]
    [Tooltip("场景加载请求事件。切场必须经 RequestSceneLoad 调用，直接 Raise 只通知订阅方、不会切场景。")]
    [SerializeField] private SceneLoadEventSO loadEventSO;

    [Tooltip("整个场景组加载完成后广播，参数是本次场景组的首个场景。订阅方据此复位各自状态。")]
    [SerializeField] private SceneLoadedEventSO sceneLoadedEvent;

    /// <summary>当前已加载的内容场景组（不含常驻场景）</summary>
    private readonly List<GameSceneSO> currentScenes = new List<GameSceneSO>();

    /// <summary>已加载的场景对象</summary>
    private Scene loadedScene;

    private bool isInitialScene = true;

    /// <summary>切换执行期间保持置位，覆盖过渡、卸载、加载和完成处理，防止重复启动切换流程。</summary>
    private bool isLoading;

    /// <summary>获取当前活动场景</summary>
    public Scene GetCurrentScene()
    {
        return loadedScene.IsValid() && loadedScene.isLoaded
            ? loadedScene
            : SceneManager.GetActiveScene();
    }

    /// <summary>当前场景组的首个场景，供存档等系统回读。</summary>
    public GameSceneSO GetCurrentGameScene()
    {
        return currentScenes.Count > 0 ? currentScenes[0] : null;
    }

    /// <summary>
    /// 当前已加载的场景组副本（整组重载用；返回副本是因为本类加载流程中会 Clear 原列表）。
    /// </summary>
    public List<GameSceneSO> GetCurrentScenes()
    {
        return new List<GameSceneSO>(currentScenes);
    }

    protected override void OnSingletonInitialized()
    {
        Debug.Assert(loadEventSO != null, nameof(loadEventSO), this);
        Debug.Assert(sceneLoadedEvent != null, nameof(sceneLoadedEvent), this);
        Debug.Assert(fadeCanva != null, nameof(fadeCanva), this);
        Debug.Assert(firstSceneToLoad != null, nameof(firstSceneToLoad), this);
        SetPlayerPosition(initialPosition);
    }

    /// <summary>
    /// 场景切换的唯一入口：先广播，后执行。
    /// Raise 同步调用所有订阅方的处理器并等它们全部返回，订阅方在切换开始前完成收尾；
    /// 随后才执行本类的切换流程。
    /// </summary>
    public void RequestSceneLoad(List<GameSceneSO> scenes, Vector3 position, bool isToFade)
    {
        loadEventSO.RaiseLoadRequestEvent(scenes, position, isToFade);
        OnLoadRequestEvent(scenes, position, isToFade);
    }

    /// <summary>加载 firstSceneToLoad 配置的初始场景组；供返回菜单等固定入口使用。</summary>
    public void RequestFirstSceneLoad(bool isToFade)
    {
        RequestSceneLoad(firstSceneToLoad, Vector3.zero, isToFade);
    }

    /// <summary>
    /// 首个场景组请求放在 Start：同批所有 Awake/OnEnable 已跑完，
    /// 各订阅方的事件订阅必然就绪，广播不漏听众。
    /// </summary>
    private void Start()
    {
        RequestFirstSceneLoad(false);
    }

    /// <summary>
    /// 播放过渡动画。配置了过渡动画控制器时播放 FadeIn/FadeOut；否则用代码渐变过渡遮罩的透明度。
    /// </summary>
    private void PlayLoadingAnimation(string name)
    {
        // 过渡动画控制器为可选配置：列表为空时退回代码渐变。
        if (transitionImagesDuringFade != null && transitionImagesDuringFade.Length > 0)
        {
            fadeCanva.alpha = 1;
            foreach (Animator transitionImage in transitionImagesDuringFade)
            {
                if (transitionImage != null)
                    transitionImage.Play(name);
            }

            return;
        }

        float target = name == "FadeIn" ? 1f : 0f;
        StartCoroutine(FadeRoutine(target));
    }

    /// <summary>透明度渐变协程，使用真实时间，不受 timeScale 影响。</summary>
    private IEnumerator FadeRoutine(float targetAlpha)
    {
        float startAlpha = fadeCanva.alpha;
        // 淡入开始时启用射线阻挡以拦截输入；淡出结束时关闭。
        fadeCanva.blocksRaycasts = true;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeCanva.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
            yield return null;
        }

        fadeCanva.alpha = targetAlpha;

        if (targetAlpha == 0f)
            fadeCanva.blocksRaycasts = false;
    }

    /// <summary>
    /// 设置玩家位置。player 是可选引用：框架宿主可能没有独立玩家对象，留空时跳过落位。
    /// </summary>
    private void SetPlayerPosition(Vector3 position)
    {
        if (player == null)
            return;

        player.transform.position = position;
    }

    /// <summary>
    /// 加载请求的执行段，由 RequestSceneLoad 在广播完成后调用。
    /// </summary>
    private void OnLoadRequestEvent(List<GameSceneSO> scenes, Vector3 newPosition, bool isToFade)
    {
        if (scenes == null || scenes.Count == 0)
        {
#if UNITY_EDITOR
            Debug.LogWarning("[SceneChanger] 收到空场景组加载请求，已忽略。");
#endif
            return;
        }

        // 加载窗口内拒绝新请求，避免同一时间启动多条卸载/加载协程。
        if (isLoading)
        {
#if UNITY_EDITOR
            Debug.LogWarning($"[SceneChanger] 加载进行中，忽略新的加载请求: {scenes[0].name}");
#endif
            return;
        }

        isLoading = true;

        ForbidInput();
        TimeManager.Instance.PauseGame();

        Vector3 targetPosition = newPosition == Vector3.zero ? GetInitialPosition(scenes) : newPosition;
        if (isToFade && !isInitialScene)
        {
            PlayLoadingAnimation("FadeIn");
        }

        StartCoroutine(ChangeScenesRoutine(scenes, targetPosition, isToFade));
    }

    /// <summary>场景组的默认出生点：取首个有效场景 SO 的初始位置。</summary>
    private Vector3 GetInitialPosition(List<GameSceneSO> scenes)
    {
        foreach (GameSceneSO scene in scenes)
        {
            if (scene != null)
                return scene.initialPosition;
        }

        return Vector3.zero;
    }

    /// <summary>切场总流程：先等旧场景组卸载完，再加载目标场景组。</summary>
    private IEnumerator ChangeScenesRoutine(
        List<GameSceneSO> targetScenes,
        Vector3 targetPosition,
        bool targetFade)
    {
        yield return UnloadCurrentScenes(targetFade);
        yield return LoadScenesRoutine(targetScenes, targetPosition, targetFade);
    }

    /// <summary>卸载当前内容场景组，保留注册的常驻场景。</summary>
    private IEnumerator UnloadCurrentScenes(bool targetFade)
    {
        float time = Time.realtimeSinceStartup;
        for (int i = currentScenes.Count - 1; i >= 0; i--)
        {
            GameSceneSO scene = currentScenes[i];
            if (string.IsNullOrEmpty(scene.sceneName))
                continue;

            if (PersistentSceneRegistry.IsPersistent(scene))
            {
#if UNITY_EDITOR
                Debug.LogWarning($"[SceneChanger] 已跳过卸载注册的常驻场景“{scene.sceneName}”。");
#endif
                continue;
            }

            Scene loaded = SceneManager.GetSceneByName(scene.sceneName);
            if (loaded.IsValid() && loaded.isLoaded)
                yield return SceneManager.UnloadSceneAsync(loaded);
        }

        float subTime = Time.realtimeSinceStartup - time;

        // 无过渡的请求（首次加载）不需要把卸载段补足到过渡时长。
        if (targetFade)
            yield return new WaitForSecondsRealtime(fadeDuration - subTime > 0 ? fadeDuration - subTime : 0);

        currentScenes.Clear();
    }

    /// <summary>按列表顺序以 Additive 模式加载场景组，全部完成后进入完成阶段。</summary>
    private IEnumerator LoadScenesRoutine(
        List<GameSceneSO> targetScenes,
        Vector3 targetPosition,
        bool targetFade)
    {
        GameSceneSO firstLoaded = null;
        foreach (GameSceneSO scene in targetScenes)
        {
            if (scene == null || string.IsNullOrEmpty(scene.sceneName))
                continue;

            if (!Application.CanStreamedLevelBeLoaded(scene.sceneName))
            {
#if UNITY_EDITOR
                Debug.LogError(
                    $"[SceneChanger] 场景“{scene.sceneName}”（{scene.name}）不在构建设置中，" +
                    "已跳过；请先在“文件 > 构建设置”中添加。");
#endif
                continue;
            }

            AsyncOperation loadOperation = SceneManager.LoadSceneAsync(scene.sceneName, LoadSceneMode.Additive);
            while (loadOperation != null && !loadOperation.isDone)
                yield return null;

            // 场景组按顺序加载，等待完成后按配置名称取得场景。
            Scene loaded = SceneManager.GetSceneByName(scene.sceneName);
            if (!loaded.IsValid() || !loaded.isLoaded)
            {
#if UNITY_EDITOR
                Debug.LogError($"[SceneChanger] 场景“{scene.sceneName}”未能完成加载。");
#endif
                continue;
            }

            if (firstLoaded == null)
            {
                firstLoaded = scene;
                loadedScene = loaded;
            }

            currentScenes.Add(scene);
        }

        SetPlayerPosition(targetPosition);
        OnLoadCompleted(firstLoaded, targetFade);
    }

    /// <summary>场景组加载完成后播放淡出、广播完成事件，并恢复输入与时间。</summary>
    private void OnLoadCompleted(GameSceneSO loadedTarget, bool targetFade)
    {
        // 广播前已更新场景组与主场景引用，订阅方可直接回读当前场景。
        if (targetFade && !isInitialScene)
        {
            PlayLoadingAnimation("FadeOut");
        }

        isInitialScene = false;
        sceneLoadedEvent.RaiseSceneLoadedEvent(loadedTarget);
        AllowInput();
        TimeManager.Instance.ForceResumeGame();
        isLoading = false;
    }

    /// <summary>切场开始前的玩法侧钩子：框架不依赖具体玩法，宿主项目按需重写。</summary>
    protected virtual void ForbidInput() { }

    /// <summary>切场完成后的玩法侧钩子：框架不依赖具体玩法，宿主项目按需重写。</summary>
    protected virtual void AllowInput() { }
}
