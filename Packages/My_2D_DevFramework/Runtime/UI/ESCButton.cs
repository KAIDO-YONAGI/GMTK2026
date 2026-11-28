using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 显式关闭按钮：点击后请求 UIManager 关闭指定面板，不受 Close On Escape 限制。
/// </summary>
public class ESCButton : MonoBehaviour
{
    [Tooltip("点击后请求关闭指定面板的按钮。")]
    [SerializeField] private Button escButton;

    [Tooltip("该按钮要关闭的面板类型。显式关闭不受 Close On Escape 限制。")]
    [SerializeField] private MyEnums.CanvasToToggle canvasToESC;

    private void Awake()
    {
        Debug.Assert(escButton != null, nameof(escButton), this);
    }

    private void OnEnable()
    {
        escButton.onClick.AddListener(OnESC);
    }

    private void OnDisable()
    {
        escButton.onClick.RemoveListener(OnESC);
    }

    private void OnESC()
    {
        UIManager.Instance.RequestCanvasClose(canvasToESC);
    }
}
