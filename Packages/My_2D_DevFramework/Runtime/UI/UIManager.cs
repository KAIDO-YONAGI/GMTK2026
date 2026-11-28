using System;
using System.Collections.Generic;
using MyEnums;
using UnityEngine;

/// <summary>
/// 全局 UI 输入与画布状态协调器：统一收集按键和外部切换请求，
/// 维护画布焦点栈、互斥关系、ESC 关闭顺序和排序层级。
/// 画布本身只负责显隐，谁在前、谁能被关闭、谁阻断输入都由这里决定。
/// </summary>
[DefaultExecutionOrder(-100)]
public class UIManager : YSingleton<UIManager>
{
    // 常量保留转发，避免破坏 ICanvasManager.RefreshCanvaOrder 对 UIManager.DefaultOrder 的引用。
    public const int FocusOrder = CanvasFocusStack.FocusOrder;
    public const int DefaultOrder = CanvasFocusStack.DefaultOrder;

    [Header("事件")]
    [Tooltip("场景加载请求事件：收到换场景请求时复位并关闭所有面板。")]
    [SerializeField] private SceneLoadEventSO loadEventSO;

    [Tooltip("界面管理器可驱动的面板开关事件列表。按键唤起、ESC 关闭和切场景复位都从这里发信号；面板的开关事件资产必须列在此处，否则无法由界面管理器唤起。")]
    [SerializeField] private List<ToggleCanvasEventSO> toggleCanvasEvents;

    [Header("输入绑定")]
    [Tooltip("按键绑定（旧输入系统）。每项对应一个面板和按键；ESC 走特殊通道：无面板打开时唤起 ESC 菜单，有面板时关闭最上层。")]
    [SerializeField] private List<CanvasInputBinding> inputBindings;

    [Header("互斥面板")]
    [Tooltip("互斥面板列表：列在此处的面板互相互斥——任一打开时自动关闭其它已打开的互斥面板；未列出的可与任意面板共存")]
    [SerializeField] private List<CanvasToToggle> mutexCanvases = new List<CanvasToToggle>();

    // 画布焦点栈：纯 C# 逻辑（打开顺序链表、焦点和排序优先级计算）。
    private readonly CanvasFocusStack focusStack = new CanvasFocusStack();

    // 各画布上报的阻塞声明（ReportCanvasState 时登记）
    private readonly Dictionary<CanvasToToggle, bool> canvasBlocksInput = new Dictionary<CanvasToToggle, bool>();
    private readonly Dictionary<CanvasToToggle, bool> canvasCloseOnEscape = new Dictionary<CanvasToToggle, bool>();

    // 外部（代码/按键）输入合并到这里
    private readonly Dictionary<CanvasToToggle, bool> inputState = new Dictionary<CanvasToToggle, bool>();

    protected override void OnSingletonInitialized()
    {
        Debug.Assert(loadEventSO != null, nameof(loadEventSO), this);
        Debug.Assert(toggleCanvasEvents != null, nameof(toggleCanvasEvents), this);
        Debug.Assert(inputBindings != null, nameof(inputBindings), this);
        Debug.Assert(mutexCanvases != null, nameof(mutexCanvases), this);
        for (int i = 0; i < toggleCanvasEvents.Count; i++)
            Debug.Assert(toggleCanvasEvents[i] != null, $"{nameof(toggleCanvasEvents)}[{i}]", this);

        foreach (CanvasToToggle canvas in Enum.GetValues(typeof(CanvasToToggle)))
        {
            inputState[canvas] = false;
        }

        // 接线：纯逻辑栈通过回调驱动 SO 事件，保持自身不依赖 ToggleCanvasEventSO。
        focusStack.OnCanvasToggleRequested = RaiseCanvasEvent;
        focusStack.OnFocusRefreshRequested = RaiseFocusEvent;
    }

    private void OnEnable()
    {
        loadEventSO.LoadRequestEvent += OnLoadScene;
    }

    private void OnDisable()
    {
        loadEventSO.LoadRequestEvent -= OnLoadScene;
    }

    // UIManager 作为跨场景持久单例，不会随场景卸载而失活，因此订阅场景加载请求主动复位画布状态。
    // 处理器在 SceneChanger 的广播段内同步执行，先于其异步卸载/加载流程，面板因此在过渡动画前关闭。
    private void OnLoadScene(List<GameSceneSO> arg0, Vector3 arg1, bool arg2)
    {
        ResetCanvases();
    }

    private void Update()
    {
        ToggleCanvas();
    }

    /// <summary>拖拽类控件把焦点请求转给焦点栈，由焦点栈统一重排层级。</summary>
    public void HandleFocus(CanvasToToggle canvas)
    {
        focusStack.HandleFocus(canvas);
    }

    /// <summary>外部请求切换某画布；没有按键绑定的画布同样可经此入口切换。</summary>
    public void RequestCanvasToggle(CanvasToToggle canvas)
    {
        if (!inputState.ContainsKey(canvas))
            return;

        inputState[canvas] = true;
    }

    /// <summary>直接关闭指定画布，不依赖按键绑定，也不受 ESC 关闭规则限制。</summary>
    public void RequestCanvasClose(CanvasToToggle canvas)
    {
        focusStack.RequestClose(canvas);
    }

    /// <summary>
    /// 状态上报的安全入口：UIManager 尚未完成注册时（各单例 Awake 顺序无保证）静默跳过，
    /// 初始 false 上报无副作用。外部上报一律走这里，单例判空集中在这一处。
    /// </summary>
    public static void Report(
        CanvasToToggle canvas,
        bool state,
        bool closeOnEscape = true,
        bool blocksGlobalInput = false)
    {
        if (Instance != null)
            Instance.ReportCanvasState(canvas, state, closeOnEscape, blocksGlobalInput);
    }

    // 状态回调：画布报告真实的开启或关闭状态；互斥由 mutexCanvases 解析，阻塞声明由面板传入。
    private void ReportCanvasState(
        CanvasToToggle canvas,
        bool state,
        bool closeOnEscape = true,
        bool blocksGlobalInput = false)
    {
        if (canvas == CanvasToToggle.Default)
            return;

        canvasCloseOnEscape[canvas] = closeOnEscape;
        canvasBlocksInput[canvas] = blocksGlobalInput;

        // 互斥：开启时自动关闭其它已打开的互斥面板。
        if (state && IsMutexCanvas(canvas))
            CloseOtherMutexCanvases(canvas);

        focusStack.ReportState(canvas, state);
    }

    public bool IsCanvasFocused(CanvasToToggle canvas)
    {
        return focusStack.IsFocused(canvas);
    }

    /// <summary>按打开顺序链表计算排序优先级（转发给焦点栈），由 ICanvasManager.RefreshCanvaOrder 调用。</summary>
    public int GetCanvasOrder(CanvasToToggle canvas, bool state)
    {
        return focusStack.GetCanvasOrder(canvas, state);
    }

    private void CloseOtherMutexCanvases(CanvasToToggle opening)
    {
        // 遍历副本：RequestClose 会经由面板回调修改焦点栈。
        foreach (CanvasToToggle openCanvas in focusStack.GetOpenCanvases())
        {
            // 仅关闭可关闭面板：对“仅上报面板”发出无效关闭会导致焦点栈与真实显隐状态错位。
            if (openCanvas != opening && IsMutexCanvas(openCanvas) && IsClosableCanvas(openCanvas))
                focusStack.RequestClose(openCanvas);
        }
    }

    // 是否为互斥面板：列在 mutexCanvases 里即参与互斥，未列出则可与任意面板共存。
    private bool IsMutexCanvas(CanvasToToggle canvas)
    {
        return mutexCanvases.Contains(canvas);
    }

    // 是否为可关闭面板：开关事件在 toggleCanvasEvents 列表中，可被按键唤起、ESC 关闭、切场景复位和互斥关闭。
    // 不在列表中的面板即使上报状态（仅上报层级），UIManager 也不主动关闭它。
    private bool IsClosableCanvas(CanvasToToggle canvas)
    {
        foreach (ToggleCanvasEventSO eventSO in toggleCanvasEvents)
        {
            if (eventSO.canvasToToggle == canvas)
                return true;
        }

        return false;
    }

    // 是否有“阻塞全局输入”的画布处于打开状态（按焦点栈开放列表推导，避免计数漂移）。
    private bool IsGlobalInputBlocked()
    {
        foreach (CanvasToToggle openCanvas in focusStack.GetOpenCanvases())
        {
            if (canvasBlocksInput.TryGetValue(openCanvas, out bool blocks) && blocks)
                return true;
        }

        return false;
    }

    private void ToggleCanvas()
    {
        CollectInputBindingRequests();

        // 阻塞面板（如 GameOver/结局）打开时，吞掉所有面板切换输入（含 ESC 与外部切换请求）。
        // RequestCanvasClose 不受影响，阻塞面板自身的关闭按钮仍可直接关闭它。
        if (IsGlobalInputBlocked())
        {
            ResetInputState();
            return;
        }

        // ESC 是独立语义：有可关闭的顶层画布时关闭它，否则打开 ESC 菜单。
        if (HandleEscapeRequest())
            return;

        // 普通按键请求和外部 RequestCanvasToggle 请求共用同一条焦点栈处理路径。
        HandleCanvasToggleRequest();
        ResetInputState();
    }

    /// <summary>把本帧 inputBindings 的按键状态合并到统一请求表；外部请求已提前写入，不会被覆盖。</summary>
    private void CollectInputBindingRequests()
    {
        foreach (CanvasInputBinding binding in inputBindings)
        {
            bool pressed = binding.key != KeyCode.None && Input.GetKeyDown(binding.key);
            inputState[binding.canvas] = inputState[binding.canvas] || pressed;
        }
    }

    /// <summary>处理 ESC 请求；返回 true 表示本帧已处理完毕。</summary>
    private bool HandleEscapeRequest()
    {
        if (!inputState[CanvasToToggle.ESC])
            return false;

        CanvasToToggle top = focusStack.LastOpenCanvas;
        bool canCloseTop =
            top != CanvasToToggle.Default &&
            IsClosableCanvas(top) &&
            (!canvasCloseOnEscape.TryGetValue(top, out bool closeOnEscape) || closeOnEscape);

        if (canCloseTop)
            focusStack.HandleESCOrCloseTop();
        else
            focusStack.HandleESCOrOpen();

        ResetInputState();
        return true;
    }

    /// <summary>处理普通画布切换请求，包含没有按键绑定的外部请求。</summary>
    private void HandleCanvasToggleRequest()
    {
        CanvasToToggle requested = FindRequestedCanvas();
        if (requested != CanvasToToggle.Default)
            focusStack.ApplyFocusChange(requested);
    }

    private CanvasToToggle FindRequestedCanvas()
    {
        // 有按键绑定的画布保持 Inspector 列表顺序，保证多个输入同帧触发时行为稳定。
        foreach (CanvasInputBinding binding in inputBindings)
        {
            if (binding.canvas == CanvasToToggle.ESC)
                continue;

            if (inputState[binding.canvas])
                return binding.canvas;
        }

        // 外部请求不要求存在按键绑定；按枚举顺序消费未绑定画布的第一个请求。
        foreach (CanvasToToggle canvas in Enum.GetValues(typeof(CanvasToToggle)))
        {
            if (canvas == CanvasToToggle.ESC || HasInputBinding(canvas))
                continue;

            if (inputState[canvas])
                return canvas;
        }

        return CanvasToToggle.Default;
    }

    private bool HasInputBinding(CanvasToToggle canvas)
    {
        foreach (CanvasInputBinding binding in inputBindings)
        {
            if (binding.canvas == canvas)
                return true;
        }

        return false;
    }

    private void RaiseCanvasEvent(CanvasToToggle target, bool state)
    {
        foreach (ToggleCanvasEventSO eventSO in toggleCanvasEvents)
        {
            if (eventSO.canvasToToggle == target)
            {
                eventSO.RaiseToggleCanvasEvent(state);
                return;
            }
        }
    }

    private void RaiseFocusEvent(CanvasToToggle target)
    {
        foreach (ToggleCanvasEventSO eventSO in toggleCanvasEvents)
        {
            if (eventSO.canvasToToggle == target)
            {
                eventSO.RaiseFocusEvent();
                return;
            }
        }
    }

    private void ResetInputState()
    {
        List<CanvasToToggle> keys = new List<CanvasToToggle>(inputState.Keys);
        foreach (CanvasToToggle key in keys)
        {
            inputState[key] = false;
        }
    }

    private void ResetCanvases()
    {
        focusStack.Clear();

        foreach (ToggleCanvasEventSO eventSO in toggleCanvasEvents)
        {
            eventSO.RaiseToggleCanvasEvent(false);
        }

        ResetInputState();
    }
}

[Serializable]
public class CanvasInputBinding
{
    [Tooltip("要切换的画布。")]
    public CanvasToToggle canvas;

    [Tooltip("触发切换的按键（旧输入系统）。")]
    public KeyCode key = KeyCode.None;
}
