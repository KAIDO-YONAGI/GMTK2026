using UnityEngine;

/// <summary>
/// GameOver 画布管理器：通过 ToggleCanvasEventSO(GameOver) 接收开关指令，
/// 由 UIManager 的画布调度统一触发，不依赖外部直接引用。
/// 声明为不可 ESC 关闭、打开时阻塞全局面板输入，玩家必须走重试流程。
/// </summary>
public class GameOverCanvasManager : MonoBehaviour, ICanvasManager
{
    [Tooltip("GameOver 面板的画布组。")]
    [SerializeField] private CanvasGroup gameOverGroup;

    [Tooltip("GameOver 面板的开关事件，必须同时登记到 UIManager 的 Toggle Canvas Events。")]
    [SerializeField] private ToggleCanvasEventSO toggleGameOverEvent;

    [Tooltip("场景组加载完成事件，加载完成后关闭面板。")]
    [SerializeField] private SceneLoadedEventSO sceneLoadedEvent;

    public ToggleCanvasEventSO ToggleCanvasEvent => toggleGameOverEvent;
    public SceneLoadedEventSO SceneLoadedEvent => sceneLoadedEvent;

    public bool CloseOnEscape => false;
    public bool BlocksGlobalInput => true;

    private Canvas gameOverCanvas;

    private void Awake()
    {
        gameOverCanvas = GetComponentInParent<Canvas>();
        Debug.Assert(gameOverCanvas != null, nameof(gameOverCanvas), this);
        Debug.Assert(gameOverGroup != null, nameof(gameOverGroup), this);
        Debug.Assert(toggleGameOverEvent != null, nameof(toggleGameOverEvent), this);
        Debug.Assert(sceneLoadedEvent != null, nameof(sceneLoadedEvent), this);
    }

    private void OnEnable()
    {
        toggleGameOverEvent.toggleCanvasEvent += OnGameOver;
        toggleGameOverEvent.focusEvent += OnFocus;
        sceneLoadedEvent.SceneLoadedEvent += OnSceneLoaded;
    }

    private void OnDisable()
    {
        toggleGameOverEvent.toggleCanvasEvent -= OnGameOver;
        toggleGameOverEvent.focusEvent -= OnFocus;
        sceneLoadedEvent.SceneLoadedEvent -= OnSceneLoaded;
    }

    private void OnSceneLoaded(GameSceneSO scene)
    {
        OnGameOver(false);
    }

    private void OnGameOver(bool state)
    {
        if (state)
            TimeManager.Instance.PauseGame();
        else
            TimeManager.Instance.ResumeGame();

        ((ICanvasManager)this).ToggleCanvas(
            gameOverGroup, gameOverCanvas, MyEnums.CanvasToToggle.GameOver, state);
    }

    private void OnFocus()
    {
        ((ICanvasManager)this).RefreshCanvaOrder(
            gameOverCanvas, MyEnums.CanvasToToggle.GameOver, true);
    }
}
