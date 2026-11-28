using UnityEngine;

/// <summary>
/// 样例输入采样：把旧输入系统的 Horizontal 轴与空格键转成 PlayerMovement 的调用。
/// 演示框架移动组件只接收已采样的输入，输入方式由宿主项目决定。
/// </summary>
[RequireComponent(typeof(PlayerMovement))]
public sealed class SamplePlayerInput : MonoBehaviour
{
    [Tooltip("样例跳跃按键。")]
    [SerializeField] private KeyCode jumpKey = KeyCode.Space;

    private PlayerMovement movement;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        Debug.Assert(movement != null, nameof(movement), this);
    }

    private void Update()
    {
        movement.SetHorizontalInput(Input.GetAxisRaw("Horizontal"));

        if (Input.GetKeyDown(jumpKey))
            movement.ExecuteJump();
    }
}
