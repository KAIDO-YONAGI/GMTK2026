using Managers;
using Player;
using UnityEngine;

namespace Rewind
{
    /// <summary>
    /// 玩家回溯目标适配器。
    /// 封装玩家状态抓取/还原，以及回溯期间的输入和刚体冻结。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerRewindTarget : MonoBehaviour
    {
        [Header("移动事件")]
        [SerializeField] private VoidEventSO movementBegEvent;
        [SerializeField] private VoidEventSO movementEndEvent;

        // 玩家组件引用全部由 Inspector 接线；不做运行时层级查找，也不假设本组件挂在玩家层级下。
        [Header("玩家引用")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Rigidbody2D playerRigidbody;
        [SerializeField] private PlayerActionController playerActionController;
        [SerializeField] private PlayerMovementFeedback playerMovementFeedback;

        private RigidbodyType2D bodyTypeBeforeRewind;
        private bool isFrozen;

        public bool IsFrozen => isFrozen;

        private void Awake()
        {
            Debug.Assert(movementBegEvent != null, nameof(movementBegEvent), this);
            Debug.Assert(movementEndEvent != null, nameof(movementEndEvent), this);
            Debug.Assert(playerTransform != null, nameof(playerTransform), this);
            Debug.Assert(playerRigidbody != null, nameof(playerRigidbody), this);
            Debug.Assert(playerActionController != null, nameof(playerActionController), this);
            Debug.Assert(playerMovementFeedback != null, nameof(playerMovementFeedback), this);
        }

        private void OnDisable()
        {
            Unfreeze();
        }

        /// <summary>抓取一帧回溯快照：位置、血量、动作状态与朝向。</summary>
        public PlayerRewindSnapshot CaptureSnapshot(float time)
        {
            return new PlayerRewindSnapshot
            {
                time = time,
                position = playerTransform.position,
                health = HealthManager.Instance.CurrentHealth,
                actionState = playerActionController.CurrentActionState,
                facingLeft = playerMovementFeedback.IsFacingLeft
            };
        }

        /// <summary>恢复快照：位置经刚体写入避免与物理竞争；动作状态与朝向只恢复表现，不触发物理。</summary>
        public void ApplySnapshot(PlayerRewindSnapshot snapshot)
        {
            playerRigidbody.position = new Vector2(snapshot.position.x, snapshot.position.y);
            HealthManager.Instance.SetHealthForReincarnation(snapshot.health);
            playerActionController.ApplyRewindActionState(snapshot.actionState);
            playerMovementFeedback.RestoreFacing(snapshot.facingLeft);
        }

        /// <summary>回溯开始：关闭输入、刚体改 Kinematic 并清空速度，防止倒放期间受物理干扰。</summary>
        public void Freeze()
        {
            if (isFrozen)
                return;

            isFrozen = true;
            movementBegEvent.OnEventRaised();

            bodyTypeBeforeRewind = playerRigidbody.bodyType;
            playerRigidbody.velocity = Vector2.zero;
            playerRigidbody.angularVelocity = 0f;
            playerRigidbody.bodyType = RigidbodyType2D.Kinematic;
        }

        /// <summary>回溯结束：恢复刚体类型与输入；旧速度不属于当前时刻，清零处理。</summary>
        public void Unfreeze()
        {
            if (!isFrozen)
                return;

            playerRigidbody.bodyType = bodyTypeBeforeRewind;
            // 回溯位置与回溯前速度不属于同一时刻，解冻时必须清空旧速度。
            playerRigidbody.velocity = Vector2.zero;
            playerRigidbody.angularVelocity = 0f;

            isFrozen = false;
            movementEndEvent.OnEventRaised();
        }
    }
}
