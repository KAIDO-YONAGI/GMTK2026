using Managers;
using UnityEngine;

namespace Player
{
    /// <summary>
    /// 玩家移动的玩法修正：把衰老、濒死与死亡状态换算成框架 PlayerMovement 的速度系数与移动闸门，
    /// 让框架移动组件保持与玩法无关。
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerMovementModifiers : MonoBehaviour
    {
        private PlayerMovement movement;

        private void Awake()
        {
            // 自身组件的一次性缓存，不跨层级查找。
            movement = GetComponent<PlayerMovement>();
            Debug.Assert(movement != null, nameof(movement), this);
        }

        private void Update()
        {
            // 衰老：年龄越大移速与跳跃力越弱，下限 0.4 防止彻底动不了。
            float agingRate = Mathf.Max(0.4f, Mathf.Sqrt(1f - AgeManager.Instance.AgeNormalized));
            // 濒死（血量归零待自救）时移速与跳跃力骤降。
            float dyingMultiplier = HealthManager.Instance.IsDying ? 0.1f : 1f;

            movement.SetSpeedMultiplier(agingRate * dyingMultiplier);
            movement.SetMovementBlocked(HealthManager.Instance.IsDead);
        }
    }
}
