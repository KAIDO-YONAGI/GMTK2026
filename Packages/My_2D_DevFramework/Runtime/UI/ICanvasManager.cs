using UnityEngine;

/// <summary>
/// 面板控制器接口：画布只负责自身显隐与状态上报，
/// 焦点栈、互斥、ESC 关闭规则和全局输入阻塞由 UIManager 统一决定。
/// </summary>
public interface ICanvasManager
{
    /// <summary>本面板订阅的开关事件资产（需同时登记到 UIManager 的 toggleCanvasEvents 列表）。</summary>
    ToggleCanvasEventSO ToggleCanvasEvent { get; }

    /// <summary>场景组加载完成事件；面板通常在加载完成后恢复为关闭状态。</summary>
    SceneLoadedEventSO SceneLoadedEvent { get; }

    /// <summary>当前面板位于顶层时，是否允许通过 ESC 键关闭。</summary>
    bool CloseOnEscape => true;

    /// <summary>
    /// 打开时是否阻塞全局面板输入：为 true 时 UIManager 吞掉其它面板的切换输入（含 ESC）。
    /// 互斥配置不在这里声明，由 UIManager 组件上的互斥面板列表统一配置。
    /// </summary>
    bool BlocksGlobalInput => false;

    /// <summary>同步更新画布的显示状态与排序优先级。</summary>
    public void ToggleCanvas(
        CanvasGroup canvasGroup,
        Canvas canvas,
        MyEnums.CanvasToToggle canvasToToggle,
        bool state)
    {
        SetCanvaState(canvasGroup, canvasToToggle, state);
        RefreshCanvaOrder(canvas, canvasToToggle, state);
    }

    /// <summary>将画布设为关闭状态。</summary>
    void SetCanvaInactive(
        CanvasGroup canva,
        MyEnums.CanvasToToggle canvasToToggle)
    {
        SetCanvaState(canva, canvasToToggle, false);
    }

    /// <summary>设置 CanvasGroup 的显示、交互和射线拦截状态，并向 UIManager 上报真实状态。</summary>
    void SetCanvaState(
        CanvasGroup canva,
        MyEnums.CanvasToToggle canvasToToggle,
        bool state)
    {
        canva.alpha = state ? 1 : 0;
        canva.blocksRaycasts = state;
        canva.interactable = state;

        UIManager.Report(canvasToToggle, state, CloseOnEscape, BlocksGlobalInput);
    }

    /// <summary>按焦点栈分配的层级刷新 sortingOrder；关闭时恢复默认层级。</summary>
    void RefreshCanvaOrder(
        Canvas canvas,
        MyEnums.CanvasToToggle canvasToToggle,
        bool state)
    {
        // 面板 Awake 可能早于 UIManager 完成注册，单例未就绪时退回默认层级。
        // 这是本框架唯一保留的单例判空，其余单例访问按必需依赖处理。
        int order = UIManager.Instance != null
            ? UIManager.Instance.GetCanvasOrder(canvasToToggle, state)
            : UIManager.DefaultOrder;

        canvas.sortingOrder = order;
    }
}
