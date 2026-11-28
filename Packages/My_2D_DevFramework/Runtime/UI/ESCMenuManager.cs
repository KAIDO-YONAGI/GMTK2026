using UnityEngine;

/// <summary>
/// ESC 暂停面板管理器：通过 ToggleCanvasEventSO(ESC) 接收开关指令，
/// 由 UIManager 的焦点栈统一调度；菜单场景不响应暂停。
/// </summary>
public class ESCMenuManager : MonoBehaviour, ICanvasManager
{
    [Tooltip("ESC 面板的画布组。")]
    [SerializeField] private CanvasGroup ESCGroup;

    [Tooltip("ESC 面板的开关事件，必须同时登记到 UIManager 的 Toggle Canvas Events。")]
    [SerializeField] private ToggleCanvasEventSO toggleESCEvent;

    [Tooltip("场景组加载完成事件：缓存当前场景，并在切场后关闭面板。")]
    [SerializeField] private SceneLoadedEventSO sceneLoadedEvent;

    [Header("界面管理器集成")]
    [Tooltip("当前面板获得焦点时，是否允许通过 ESC 键关闭。")]
    [SerializeField] private bool closeOnEscape = true;

    [Tooltip("打开时阻塞全局面板输入：ESC 无法关闭本面板、也无法唤起/关闭其它面板。面板自身按钮不受影响。")]
    [SerializeField] private bool blocksGlobalInput = false;

    private Canvas escCanvas;
    private GameSceneSO currentScene;

    public ToggleCanvasEventSO ToggleCanvasEvent => toggleESCEvent;
    public SceneLoadedEventSO SceneLoadedEvent => sceneLoadedEvent;
    public bool CloseOnEscape => closeOnEscape;
    public bool BlocksGlobalInput => blocksGlobalInput;

    private void Awake()
    {
        escCanvas = GetComponentInParent<Canvas>();
        Debug.Assert(escCanvas != null, nameof(escCanvas), this);
        Debug.Assert(ESCGroup != null, nameof(ESCGroup), this);
        Debug.Assert(toggleESCEvent != null, nameof(toggleESCEvent), this);
        Debug.Assert(sceneLoadedEvent != null, nameof(sceneLoadedEvent), this);
    }

    private void OnEnable()
    {
        toggleESCEvent.toggleCanvasEvent += OnESC;
        toggleESCEvent.focusEvent += OnFocus;
        sceneLoadedEvent.SceneLoadedEvent += OnSceneLoaded;
    }

    private void OnDisable()
    {
        toggleESCEvent.toggleCanvasEvent -= OnESC;
        toggleESCEvent.focusEvent -= OnFocus;
        sceneLoadedEvent.SceneLoadedEvent -= OnSceneLoaded;
    }

    private void OnSceneLoaded(GameSceneSO scene)
    {
        currentScene = scene;
        ((ICanvasManager)this).SetCanvaInactive(ESCGroup, MyEnums.CanvasToToggle.ESC);
    }

    private void OnESC(bool state)
    {
        // 首个场景组加载完成前 currentScene 为 null，此时允许 ESC；菜单场景没有暂停语义。
        if (currentScene != null && currentScene.sceneType == MyEnums.SceneType.Menu)
            return;

        if (state)
            TimeManager.Instance.PauseGame();
        else
            TimeManager.Instance.ResumeGame();

        ((ICanvasManager)this).ToggleCanvas(
            ESCGroup, escCanvas, MyEnums.CanvasToToggle.ESC, state);
    }

    private void OnFocus()
    {
        ((ICanvasManager)this).RefreshCanvaOrder(
            escCanvas, MyEnums.CanvasToToggle.ESC, true);
    }

    /// <summary>继续按钮的回调：请求 UIManager 关闭 ESC 面板。</summary>
    public void OnContinueButton()
    {
        UIManager.Instance.RequestCanvasClose(MyEnums.CanvasToToggle.ESC);
    }

    /// <summary>菜单按钮的回调：关闭面板并加载初始场景组（通常是主菜单）。</summary>
    public void OnReturnToMenuButton()
    {
        UIManager.Instance.RequestCanvasClose(MyEnums.CanvasToToggle.ESC);
        SceneChanger.Instance.RequestFirstSceneLoad(true);
    }
}
