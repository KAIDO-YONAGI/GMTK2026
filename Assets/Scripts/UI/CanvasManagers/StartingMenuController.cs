using Managers;
using UnityEngine;

namespace UI.CanvasManagers
{
    /// <summary>
    /// 开始菜单控制器：根据本次运行是否已通关（GoalTrigger.CompletedThisSession）
    /// 决定是否显示 “Again and Again...” 文本。整个运行时保留。
    /// 挂在 MenuCanvas 上。
    ///
    /// 注意：菜单画布本身为场景驱动（随 StartingMenu 场景加载而可见），
    /// 不参与 UIManager 的开关和焦点栈，避免 ESC 误关菜单；
    /// 此处仅声明菜单互斥组并暴露 ToggleCanvasEvent，供后续需要时接入。
    /// </summary>
    public class StartingMenuController : MonoBehaviour, ICanvasManager
    {
        [Tooltip("通关后再次进入菜单时显示的文本对象。")]
        [SerializeField] private GameObject againText;

        [Tooltip("菜单开关事件（可选；当前菜单显隐由场景加载驱动，接入后才参与开关上报）。")]
        [SerializeField] private ToggleCanvasEventSO menuToggleEvent;

        [Tooltip("场景加载完成事件。仅当菜单接入 ToggleCanvasEventSO 时参与 inactive 重置。")]
        [SerializeField] private SceneLoadedEventSO sceneLoadedEvent;

        [Tooltip("菜单画布组（可选；场景驱动的开始菜单不需要填写，接入 ToggleCanvasEventSO 后再填写）。")]
        [SerializeField] private CanvasGroup menuCanvasGroup;

        public ToggleCanvasEventSO ToggleCanvasEvent => menuToggleEvent;
        public SceneLoadedEventSO SceneLoadedEvent => sceneLoadedEvent;

        [Tooltip("当前面板获得焦点时，是否允许通过 ESC 键关闭。")]
        [SerializeField] private bool closeOnEscape = false;

        [Tooltip("打开时阻塞全局面板输入：ESC 无法关闭本面板、也无法唤起/关闭其它面板。面板自身按钮不受影响。")]
        [SerializeField] private bool blocksGlobalInput = false;
        public bool CloseOnEscape => closeOnEscape;
        public bool BlocksGlobalInput => blocksGlobalInput;

        private void Awake()
        {
            Debug.Assert(againText != null, nameof(againText), this);
            Debug.Assert(sceneLoadedEvent != null, nameof(sceneLoadedEvent), this);
        }

        private void OnEnable()
        {
            RefreshAgainText();
            sceneLoadedEvent.SceneLoadedEvent += OnSceneLoaded;
        }

        private void OnDisable()
        {
            sceneLoadedEvent.SceneLoadedEvent -= OnSceneLoaded;
        }

        private void OnSceneLoaded(GameSceneSO _)
        {
            // 开始菜单当前由场景驱动显示。menuToggleEvent 与 menuCanvasGroup 是设计上允许缺省的可选依赖，
            // 只有两者都接入后才执行统一 inactive 重置，这是本组件唯一的可选依赖判断点。
            if (menuToggleEvent == null || menuCanvasGroup == null)
                return;

            ((ICanvasManager)this).SetCanvaInactive(
                menuCanvasGroup, MyEnums.CanvasToToggle.Menu);
        }

        /// <summary>每次 MenuCanvas 启用时刷新 AgainText 显隐，覆盖从 Ending 回到菜单后再次进入的情况。</summary>
        private void RefreshAgainText()
        {
            againText.SetActive(GoalTrigger.CompletedThisSession);
        }
    }
}
