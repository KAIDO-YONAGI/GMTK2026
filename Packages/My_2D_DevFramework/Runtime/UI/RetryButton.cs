using UnityEngine;

/// <summary>
/// 重试按钮：隐藏自身画布、强制解除暂停并广播重试事件。
/// 重试的实际响应由宿主项目订阅 retryEventSO 完成，框架不内置重试流程。
/// </summary>
public class RetryButton : MonoBehaviour
{
    [Tooltip("按钮所在的画布组，点击后隐藏。")]
    [SerializeField] private CanvasGroup ButtonCanvas;

    [Tooltip("重试请求事件，由宿主项目订阅后重载当前场景组。")]
    [SerializeField] private VoidEventSO retryEventSO;

    private void Awake()
    {
        Debug.Assert(ButtonCanvas != null, nameof(ButtonCanvas), this);
        Debug.Assert(retryEventSO != null, nameof(retryEventSO), this);
    }

    public void HandleRetry()
    {
        ButtonCanvas.alpha = 0;
        ButtonCanvas.interactable = false;
        ButtonCanvas.blocksRaycasts = false;

        TimeManager.Instance.ForceResumeGame();
        retryEventSO.OnEventRaised();
    }
}
