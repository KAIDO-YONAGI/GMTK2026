using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 二维玩家移动组件：只负责水平速度、跳跃冲量、地面检测与速度系数。
/// 输入由外部采样（键盘、摇杆或网络输入）后调用 <see cref="SetHorizontalInput"/> / <see cref="ExecuteJump"/>；
/// 衰老、濒死、死亡等玩法状态由宿主项目通过 <see cref="SetSpeedMultiplier"/> 与
/// <see cref="SetMovementBlocked"/> 换算进来，框架本身不依赖任何玩法类型。
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerMovement : MonoBehaviour
{
    [Header("移动")]
    [Tooltip("基础水平移动速度。")]
    [SerializeField] private float moveSpeed = 5f;

    [Tooltip("基础跳跃冲量。")]
    [SerializeField] private float jumpForce = 12f;

    [Tooltip("玩家刚体。")]
    [SerializeField] private Rigidbody2D rb;

    [Header("地面检测")]
    [Tooltip("视为地面的层遮罩。")]
    [SerializeField] private LayerMask groundLayer;

    [Tooltip("地面检测点，通常放在玩家脚底。")]
    [SerializeField] private Transform groundCheck;

    [Tooltip("地面检测半径。")]
    [SerializeField] private float groundCheckRadius = 0.1f;

    [Header("事件")]
    [Tooltip("场景组加载完成事件：切场后清空输入、速度与加速状态，避免残留上一局状态。")]
    [SerializeField] private SceneLoadedEventSO sceneLoadedEvent;

    [Tooltip("加速触发事件（可选）：收到后开始一段临时加速。")]
    [SerializeField] private VoidEventSO speedBoostEvent;

    [Header("加速")]
    [Tooltip("加速期间的移动速度乘数（下限 1）。")]
    [FormerlySerializedAs("rewindSpeedMultiplier")]
    [SerializeField] private float speedBoostMultiplier = 1.5f;

    [Tooltip("加速持续时间（秒）。")]
    [FormerlySerializedAs("rewindSpeedBoostDuration")]
    [SerializeField] private float speedBoostDuration = 2f;

    // 由输入采样方每帧写入，物理与表现组件统一读这一份。
    private float horizontalInput;

    // 外部换算进来的速度系数（衰老、濒死等玩法修正），默认为 1。
    private float speedMultiplier = 1f;

    private bool isGrounded;
    private bool wasGrounded;

    // 输入开关：回溯冻结等逻辑关闭后清空缓存输入。
    private bool inputEnabled = true;

    // 外部移动闸门：死亡等状态下禁止移动。
    private bool movementBlocked;

    // 加速截止时间。
    private float speedBoostEndTime;

    /// <summary>本帧是否处于接地状态。</summary>
    public bool IsGrounded => isGrounded;

    /// <summary>缓存的本帧水平输入，范围 -1 到 1。</summary>
    public float HorizontalInput => horizontalInput;

    /// <summary>输入开关是否打开。</summary>
    public bool IsInputEnabled => inputEnabled;

    /// <summary>当前是否允许移动：输入开关打开且未被外部闸门阻塞。</summary>
    public bool CanMove => inputEnabled && !movementBlocked;

    /// <summary>临时加速是否生效。</summary>
    public bool IsSpeedBoostActive => Time.time < speedBoostEndTime;

    /// <summary>临时加速剩余秒数。</summary>
    public float SpeedBoostRemaining => Mathf.Max(0f, speedBoostEndTime - Time.time);

    /// <summary>当前速度系数（衰老、濒死等玩法修正的合并结果）。</summary>
    public float SpeedMultiplier => speedMultiplier;

    /// <summary>当前实际移速，包含速度系数与临时加速。</summary>
    public float CurrentMoveSpeed => moveSpeed * speedMultiplier *
                                     (IsSpeedBoostActive ? Mathf.Max(1f, speedBoostMultiplier) : 1f);

    /// <summary>地面检测点位置，供落地粒子等表现使用。</summary>
    public Vector3 GroundPosition => groundCheck.position;

    /// <summary>落地瞬间触发一次。</summary>
    public event Action Landed;

    /// <summary>临时加速开始时触发一次。</summary>
    public event Action SpeedBoostStarted;

    /// <summary>状态被场景加载复位时触发。</summary>
    public event Action StateReset;

    private void Awake()
    {
        Debug.Assert(rb != null, nameof(rb), this);
        Debug.Assert(groundCheck != null, nameof(groundCheck), this);
        Debug.Assert(sceneLoadedEvent != null, nameof(sceneLoadedEvent), this);

        RefreshGroundedState();
        wasGrounded = isGrounded;
    }

    private void OnEnable()
    {
        sceneLoadedEvent.SceneLoadedEvent += OnSceneLoaded;

        // 加速事件是可选配置：没有接入加速玩法的工程留空即可。
        if (speedBoostEvent != null)
            speedBoostEvent.VoidEvent += OnSpeedBoostTriggered;
    }

    private void OnDisable()
    {
        sceneLoadedEvent.SceneLoadedEvent -= OnSceneLoaded;

        if (speedBoostEvent != null)
            speedBoostEvent.VoidEvent -= OnSpeedBoostTriggered;

        horizontalInput = 0f;
        StateReset?.Invoke();
    }

    /// <summary>每帧刷新地面状态，并用接地边沿触发落地事件。</summary>
    private void Update()
    {
        RefreshGroundedState();

        // 用上一帧接地状态做边沿判断，只在「离地→落地」瞬间触发一次。
        if (CanMove && isGrounded && !wasGrounded)
            Landed?.Invoke();

        wasGrounded = isGrounded;
    }

    /// <summary>物理帧只写水平速度并保留垂直速度，跳跃与下落交给重力。</summary>
    private void FixedUpdate()
    {
        float targetVelocityX = CanMove ? horizontalInput * CurrentMoveSpeed : 0f;
        rb.velocity = new Vector2(targetVelocityX, rb.velocity.y);
    }

    /// <summary>接收外部采样的水平输入；不可移动时钳为 0，防止残留输入驱动角色。</summary>
    public void SetHorizontalInput(float value)
    {
        horizontalInput = CanMove ? Mathf.Clamp(value, -1f, 1f) : 0f;
    }

    /// <summary>输入开关（冻结/解冻用）；关闭时同步清空缓存输入。</summary>
    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;
        if (!enabled)
            horizontalInput = 0f;
    }

    /// <summary>外部移动闸门（死亡等状态）；关闭时同步清空缓存输入。</summary>
    public void SetMovementBlocked(bool blocked)
    {
        movementBlocked = blocked;
        if (blocked)
            horizontalInput = 0f;
    }

    /// <summary>设置速度系数（衰老、濒死等玩法修正），由宿主项目每帧换算后写入。</summary>
    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = Mathf.Max(0f, multiplier);
    }

    /// <summary>施加跳跃冲量；不可移动或未接地时返回 false，交由调用方处理。</summary>
    public bool ExecuteJump()
    {
        if (!CanMove || !isGrounded)
            return false;

        Vector2 velocity = rb.velocity;
        velocity.y = jumpForce * speedMultiplier;
        rb.velocity = velocity;
        isGrounded = false;
        return true;
    }

    /// <summary>以地面检测点为圆心做重叠检测刷新接地状态。</summary>
    private void RefreshGroundedState()
    {
        isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer) != null;
    }

    /// <summary>场景加载完成：清空输入、速度与加速状态，防止 retry 后残留上一局状态。</summary>
    private void OnSceneLoaded(GameSceneSO _)
    {
        horizontalInput = 0f;
        speedBoostEndTime = 0f;
        speedMultiplier = 1f;
        rb.velocity = Vector2.zero;
        RefreshGroundedState();
        wasGrounded = isGrounded;
        StateReset?.Invoke();
    }

    /// <summary>加速触发：已处于加速中时重复触发不叠加。</summary>
    private void OnSpeedBoostTriggered()
    {
        if (IsSpeedBoostActive)
            return;

        speedBoostEndTime = Time.time + speedBoostDuration;
        SpeedBoostStarted?.Invoke();
    }

    private void OnDrawGizmosSelected()
    {
        // 编辑模式下 Awake 尚未执行，未接线时跳过 gizmo 绘制。
        if (groundCheck == null)
            return;

        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
