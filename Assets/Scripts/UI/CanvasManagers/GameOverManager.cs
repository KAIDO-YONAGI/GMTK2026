using Managers;
using TMPro;
using UnityEngine;

namespace UI.CanvasManagers
{
    public class GameOverManager : MonoBehaviour, ICanvasManager
    {
        [SerializeField] private ToggleCanvasEventSO gameOverToggleEventSO;
        [SerializeField] private CanvasGroup gameOverGroup;
        [SerializeField] private TMP_Text deathText;

        [Header("场景加载完成事件")]
        [Tooltip("场景加载完成事件，加载完成后将游戏结束面板设为 inactive。")]
        [SerializeField] private SceneLoadedEventSO sceneLoadedEvent;

        [Header("死亡提示文本")]
        [Tooltip("老死时显示的提示文本。")]
        [TextArea] [SerializeField] private string peacefulDeathMessage = "Rest in peace...";
        [Tooltip("非正常死亡时显示的提示文本，例如被击杀或坠落。")]
        [TextArea] [SerializeField] private string brutalDeathMessage = "Slaughtered without mercy!";

        private Canvas gameOverCanvas;

        public ToggleCanvasEventSO ToggleCanvasEvent => gameOverToggleEventSO;
        public SceneLoadedEventSO SceneLoadedEvent => sceneLoadedEvent;

        [Tooltip("当前面板获得焦点时，是否允许通过 ESC 键关闭。")]
        [SerializeField] private bool closeOnEscape = false;

        [Tooltip("打开时阻塞全局面板输入：ESC 无法关闭本面板、也无法唤起/关闭其它面板。面板自身按钮不受影响。")]
        [SerializeField] private bool blocksGlobalInput = true;
        public bool CloseOnEscape => closeOnEscape;
        public bool BlocksGlobalInput => blocksGlobalInput;

        private void Awake()
        {
            gameOverCanvas = GetComponentInParent<Canvas>();
            Debug.Assert(gameOverCanvas != null, nameof(gameOverCanvas), this);
            Debug.Assert(gameOverToggleEventSO != null, nameof(gameOverToggleEventSO), this);
            Debug.Assert(gameOverGroup != null, nameof(gameOverGroup), this);
            Debug.Assert(deathText != null, nameof(deathText), this);
            Debug.Assert(sceneLoadedEvent != null, nameof(sceneLoadedEvent), this);
        }

        private void OnEnable()
        {
            gameOverToggleEventSO.toggleCanvasEvent += OnGameOver;
            gameOverToggleEventSO.focusEvent += OnFocus;
            sceneLoadedEvent.SceneLoadedEvent += OnSceneLoaded;
        }

        private void OnDisable()
        {
            gameOverToggleEventSO.toggleCanvasEvent -= OnGameOver;
            gameOverToggleEventSO.focusEvent -= OnFocus;
            sceneLoadedEvent.SceneLoadedEvent -= OnSceneLoaded;
        }

        private void OnSceneLoaded(GameSceneSO _)
        {
            ((ICanvasManager)this).SetCanvaInactive(
                gameOverGroup, MyEnums.CanvasToToggle.GameOver);
        }

        private void OnGameOver(bool state)
        {
            // 打开面板时，根据死亡类型切换 deathText 的提示词
            if (state)
            {
                deathText.text = DeathManager.Instance.LastDeathType == DeathType.OldDead
                    ? peacefulDeathMessage
                    : brutalDeathMessage;
            }

            ((ICanvasManager)this).ToggleCanvas(
                gameOverGroup, gameOverCanvas, MyEnums.CanvasToToggle.GameOver, state);
        }

        private void OnFocus()
        {
            ((ICanvasManager)this).RefreshCanvaOrder(
                gameOverCanvas, MyEnums.CanvasToToggle.GameOver, true);
        }
    }
}
