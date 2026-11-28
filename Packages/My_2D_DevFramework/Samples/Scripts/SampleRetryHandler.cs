using UnityEngine;

/// <summary>
/// 样例重试处理器：订阅 RetryButton 广播的重试事件，整组重载当前场景组。
/// 框架包不内置重试流程，宿主项目按同样方式接入即可。
/// </summary>
public class SampleRetryHandler : MonoBehaviour
{
    [Tooltip("RetryButton 广播的重试请求事件。")]
    [SerializeField] private VoidEventSO retryEventSO;

    private void Awake()
    {
        Debug.Assert(retryEventSO != null, nameof(retryEventSO), this);
    }

    private void OnEnable()
    {
        retryEventSO.VoidEvent += OnRetry;
    }

    private void OnDisable()
    {
        retryEventSO.VoidEvent -= OnRetry;
    }

    private void OnRetry()
    {
        SceneChanger.Instance.RequestSceneLoad(
            SceneChanger.Instance.GetCurrentScenes(), Vector3.zero, true);
    }
}
