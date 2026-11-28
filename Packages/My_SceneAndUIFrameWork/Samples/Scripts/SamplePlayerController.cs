using UnityEngine;

/// <summary>
/// 样例玩家控制器：横版水平移动，只使用旧输入系统的 Horizontal 轴。
/// 不属于框架运行时，仅用于演示传送与场景组切换。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class SamplePlayerController : MonoBehaviour
{
    [Tooltip("水平移动速度。")]
    [SerializeField] private float moveSpeed = 5f;

    private Rigidbody2D body;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        Debug.Assert(body != null, nameof(body), this);
    }

    private void FixedUpdate()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        body.velocity = new Vector2(horizontal * moveSpeed, body.velocity.y);
    }
}
