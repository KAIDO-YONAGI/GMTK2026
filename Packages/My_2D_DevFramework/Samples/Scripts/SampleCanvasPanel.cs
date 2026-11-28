using UnityEngine;

/// <summary>
/// 框架样例面板：通过开关事件接收指令，经 ICanvasManager 的默认实现
/// 同步 CanvasGroup 显隐、焦点栈层级与 UIManager 的互斥/阻塞声明。
/// 三个样例面板（Guide、Blocked Input 等）共用本组件，只改 Inspector 配置。
/// </summary>
public class SampleCanvasPanel : MonoBehaviour, ICanvasManager
{
    [Tooltip("当前面板对应的画布类型，必须与开关事件资产里的类型一致。")]
    [SerializeField] private MyEnums.CanvasToToggle canvasType = MyEnums.CanvasToToggle.Default;

    [Tooltip("面板开关事件，必须同时登记到 UIManager 的 Toggle Canvas Events。")]
    [SerializeField] private ToggleCanvasEventSO toggleCanvasEvent;

    [Tooltip("场景组加载完成事件；加载完成后面板自动关闭。")]
    [SerializeField] private SceneLoadedEventSO sceneLoadedEvent;

    [Tooltip("控制面板显隐和交互的画布组。")]
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("界面管理器集成")]
    [Tooltip("面板位于顶层时，是否允许通过 ESC 键关闭。")]
    [SerializeField] private bool closeOnEscape = true;

    [Tooltip("打开时是否阻塞全局面板输入。")]
    [SerializeField] private bool blocksGlobalInput = false;

    private Canvas targetCanvas;

    public ToggleCanvasEventSO ToggleCanvasEvent => toggleCanvasEvent;
    public SceneLoadedEventSO SceneLoadedEvent => sceneLoadedEvent;
    public bool CloseOnEscape => closeOnEscape;
    public bool BlocksGlobalInput => blocksGlobalInput;

    private void Awake()
    {
        targetCanvas = GetComponentInParent<Canvas>();
        Debug.Assert(targetCanvas != null, nameof(targetCanvas), this);
        Debug.Assert(canvasType != MyEnums.CanvasToToggle.Default, nameof(canvasType), this);
        Debug.Assert(toggleCanvasEvent != null, nameof(toggleCanvasEvent), this);
        Debug.Assert(sceneLoadedEvent != null, nameof(sceneLoadedEvent), this);
        Debug.Assert(canvasGroup != null, nameof(canvasGroup), this);

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void OnEnable()
    {
        toggleCanvasEvent.toggleCanvasEvent += OnToggleRequested;
        toggleCanvasEvent.focusEvent += OnFocusRequested;
        sceneLoadedEvent.SceneLoadedEvent += OnSceneLoaded;
    }

    private void OnDisable()
    {
        toggleCanvasEvent.toggleCanvasEvent -= OnToggleRequested;
        toggleCanvasEvent.focusEvent -= OnFocusRequested;
        sceneLoadedEvent.SceneLoadedEvent -= OnSceneLoaded;
    }

    private void OnSceneLoaded(GameSceneSO scene)
    {
        ((ICanvasManager)this).SetCanvaInactive(canvasGroup, canvasType);
    }

    private void OnToggleRequested(bool state)
    {
        ((ICanvasManager)this).ToggleCanvas(canvasGroup, targetCanvas, canvasType, state);
    }

    private void OnFocusRequested()
    {
        ((ICanvasManager)this).RefreshCanvaOrder(targetCanvas, canvasType, true);
    }

    /// <summary>面板内 Close 按钮的回调：显式关闭当前面板，不受 ESC 关闭规则限制。</summary>
    public void ClosePanel()
    {
        UIManager.Instance.RequestCanvasClose(canvasType);
    }
}
