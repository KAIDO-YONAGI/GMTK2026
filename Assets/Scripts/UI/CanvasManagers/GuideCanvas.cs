using System.Collections;
using UnityEngine;

namespace UI.CanvasManagers
{
    /// <summary>
    /// 回溯导引画布：监听两个 VoidEventSO（显示与退出）控制显隐。
    /// 使用 CanvasGroup 的透明度执行淡入淡出，R 键动画由 Animator 驱动。
    /// 通过透明度和射线阻挡控制可见性，不调用 SetActive，以免停掉 Animator。
    /// 玩法事件负责业务侧显隐，ToggleCanvasEventSO 负责 UIManager 的互斥关闭与焦点刷新。
    /// </summary>
    public class GuideCanvas : MonoBehaviour, ICanvasManager
    {
        [Header("事件")]
        [Tooltip("触发后淡入显示导引。")]
        [SerializeField] private VoidEventSO showEvent;

        [Tooltip("触发后淡出隐藏导引。")]
        [SerializeField] private VoidEventSO exitEvent;

        [Tooltip("供界面管理器执行互斥关闭和焦点刷新的导引面板事件。")]
        [SerializeField] private ToggleCanvasEventSO guideToggleEvent;

        [Tooltip("场景组加载完成事件，加载完成后将导引面板设为 inactive。")]
        [SerializeField] private SceneLoadedEventSO sceneLoadedEvent;

        [Header("画布组")]
        [Tooltip("导引的画布组，控制透明度淡入淡出。")]
        [SerializeField] private CanvasGroup guideCanvasGroup;

        [Header("淡入淡出")]
        [Tooltip("淡入淡出时长（秒）。0 = 瞬间切换。")]
        [SerializeField] private float fadeDuration = 0.3f;

        [Header("动画")]
        [Tooltip("按下 R 键时使用的动画控制器（由场景内动画驱动，本组件只持有引用）。")]
        [SerializeField] private Animator keyAnimator;

        [Header("界面管理器集成")]
        [Tooltip("当前面板获得焦点时，是否允许通过 ESC 键关闭。")]
        [SerializeField] private bool closeOnEscape = false;

        [Tooltip("面板打开时，是否阻塞 ESC 键及其他全局面板输入。")]
        [SerializeField] private bool blocksGlobalInput = false;

        // 淡入淡出协程句柄
        private Coroutine fadeRoutine;
        private Canvas guideCanvas;

        public ToggleCanvasEventSO ToggleCanvasEvent => guideToggleEvent;
        public SceneLoadedEventSO SceneLoadedEvent => sceneLoadedEvent;
        public bool CloseOnEscape => closeOnEscape;
        public bool BlocksGlobalInput => blocksGlobalInput;

        private void Awake()
        {
            guideCanvas = GetComponentInParent<Canvas>();
            Debug.Assert(guideCanvas != null, nameof(guideCanvas), this);
            Debug.Assert(showEvent != null, nameof(showEvent), this);
            Debug.Assert(exitEvent != null, nameof(exitEvent), this);
            Debug.Assert(guideToggleEvent != null, nameof(guideToggleEvent), this);
            Debug.Assert(sceneLoadedEvent != null, nameof(sceneLoadedEvent), this);
            Debug.Assert(guideCanvasGroup != null, nameof(guideCanvasGroup), this);
        }

        private void OnEnable()
        {
            showEvent.VoidEvent += OnShow;
            exitEvent.VoidEvent += OnHide;
            guideToggleEvent.toggleCanvasEvent += OnToggleRequested;
            guideToggleEvent.focusEvent += OnFocus;
            sceneLoadedEvent.SceneLoadedEvent += OnSceneLoaded;
        }

        private void OnDisable()
        {
            showEvent.VoidEvent -= OnShow;
            exitEvent.VoidEvent -= OnHide;
            guideToggleEvent.toggleCanvasEvent -= OnToggleRequested;
            guideToggleEvent.focusEvent -= OnFocus;
            sceneLoadedEvent.SceneLoadedEvent -= OnSceneLoaded;
        }

        private void OnSceneLoaded(GameSceneSO scene)
        {
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
            }

            ((ICanvasManager)this).SetCanvaInactive(
                guideCanvasGroup, MyEnums.CanvasToToggle.Guide);
        }

        private void OnToggleRequested(bool state)
        {
            if (state)
                OnShow();
            else
                OnHide();
        }

        private void OnFocus()
        {
            ((ICanvasManager)this).RefreshCanvaOrder(
                guideCanvas, MyEnums.CanvasToToggle.Guide, true);
        }

        private void OnShow()
        {
            if (fadeRoutine != null)
                StopCoroutine(fadeRoutine);

            UIManager.Report(
                MyEnums.CanvasToToggle.Guide, true, CloseOnEscape, BlocksGlobalInput);
            ((ICanvasManager)this).RefreshCanvaOrder(
                guideCanvas, MyEnums.CanvasToToggle.Guide, true);
            fadeRoutine = StartCoroutine(FadeRoutine(1f));
        }

        private void OnHide()
        {
            // 淡出到完全透明，结束后禁用交互和射线阻挡。
            if (fadeRoutine != null)
                StopCoroutine(fadeRoutine);

            fadeRoutine = StartCoroutine(FadeRoutine(0f));
        }

        /// <summary>
        /// 将 CanvasGroup 的透明度渐变到目标值：1 时启用射线阻挡和交互，0 时禁用。
        /// Animator 不受影响，GameObject 始终保持激活。
        /// </summary>
        private IEnumerator FadeRoutine(float targetAlpha)
        {
            float startAlpha = guideCanvasGroup.alpha;
            float elapsed = 0f;

            // 时长为 0 时立即切换。
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                guideCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
                yield return null;
            }

            guideCanvasGroup.alpha = targetAlpha;

            guideCanvasGroup.blocksRaycasts = targetAlpha > 0f;
            guideCanvasGroup.interactable = targetAlpha > 0f;

            if (targetAlpha <= 0f)
            {
                UIManager.Report(
                    MyEnums.CanvasToToggle.Guide, false, CloseOnEscape, BlocksGlobalInput);
            }

            fadeRoutine = null;
        }
    }
}
