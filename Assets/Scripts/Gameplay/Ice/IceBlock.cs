using System.Collections.Generic;
using Rewind;
using SO.Events;
using Systems.Audio;
using Systems.Camera;
using Systems.Pooling;
using UnityEngine;

namespace Gameplay.Ice
{
    /// <summary>
    /// 独立可击破冰块：地图可摆放的机关，不依赖水流结冰机制。
    ///
    /// 状态：完整（Intact，带碰撞阻挡） ↔ 碎裂（Broken，禁用碰撞可通行）。
    /// 被 FlyingSpike/PickupSpike 击中时，Ice.Break() 触发 OnBroken → 本组件切碎裂状态。
    ///
    /// 回溯：继承 RewindableBase，状态随回溯还原（完整↔碎裂）。
    /// 采用差异快照：只在完整/碎裂状态变化时追加记录，
    /// 连续相同状态直接丢弃，避免静态冰块产生重复快照。
    /// </summary>
    [RequireComponent(typeof(Ice))]
    public class IceBlock : RewindableBase
    {
        [Header("视觉效果")]
        [Tooltip("完整冰块的精灵渲染器，碎裂时隐藏。")]
        [SerializeField] private SpriteRenderer intactRenderer;

        [Tooltip("碎裂冰块的精灵渲染器，完整时隐藏。可不配置；未配置时碎裂只隐藏完整贴图。")]
        [SerializeField] private SpriteRenderer brokenRenderer;

        [Header("粒子事件")]
        [Tooltip("冰粒子的生成请求事件，由中央粒子管理器统一池化播放。")]
        // 可选：未配置时不播放冰粒子。
        [SerializeField] private SpawnParticleEventSO spawnParticleEvent;

        [Header("回溯")]
        [Tooltip("回溯播放倍速。1 = 1:1 实时倒放。")]
        [SerializeField] private float rewindSpeed = 1f;

        [Tooltip("回溯结束后恢复记录前的冷却秒数。")]
        [SerializeField] private float rewindCooldownSeconds = 1f;

        [Header("回溯事件")]
        [SerializeField] private VoidEventSO reincarnationBegEvent;
        [SerializeField] private VoidEventSO reincarnationEndEvent;
    
        [Header("震动事件")]
        [SerializeField] private ShakeEventSO shakeEvent;
        [SerializeField] private CameraShake.ShakeParameters hitShakeParams = new CameraShake.ShakeParameters
        {
            intensity = 5f,
            duration = 0.2f,
            frequency = 0.1f
        };

        private BoxCollider2D blockCollider;
        private Ice ice;
        private bool isBroken;

        private const float TransitionBoundaryOffset = 0.0001f;

        // ===== 快照结构（只保留状态变化）=====
        private struct IceBlockSnapshot : IRewindSnapshot
        {
            public float time;
            public bool isBroken;

            public float Time => time;
        }

        private readonly List<IceBlockSnapshot> snapshots = new List<IceBlockSnapshot>();

        // 倒放数组对象池：复用 StartRewind 时由列表转出的数组，消除每次回溯的分配
        private readonly ArrayPool<IceBlockSnapshot> snapshotArrayPool = new ArrayPool<IceBlockSnapshot>();
        private IceBlockSnapshot[] borrowedPlaybackArray;

        private void Awake()
        {
            ice = GetComponent<Ice>();
            blockCollider = GetComponent<BoxCollider2D>();

            Debug.Assert(blockCollider != null, nameof(blockCollider), this);
            Debug.Assert(intactRenderer != null, nameof(intactRenderer), this);
            Debug.Assert(reincarnationBegEvent != null, nameof(reincarnationBegEvent), this);
            Debug.Assert(reincarnationEndEvent != null, nameof(reincarnationEndEvent), this);
            Debug.Assert(shakeEvent != null, nameof(shakeEvent), this);
        }

        private void OnEnable()
        {
            ice.OnBroken += OnIceBroken;
            reincarnationBegEvent.VoidEvent += OnReincarnationBeg;
            reincarnationEndEvent.VoidEvent += OnReincarnationEnd;

            // 在首次物理帧前保留初始状态，避免冰块生成后立即被击碎时缺少完整快照。
            RecordSnapshot();
        }

        private void OnDisable()
        {
            ice.OnBroken -= OnIceBroken;
            reincarnationBegEvent.VoidEvent -= OnReincarnationBeg;
            reincarnationEndEvent.VoidEvent -= OnReincarnationEnd;
        }

        private void FixedUpdate()
        {
            if (IsRewindOperationLocked) return;
            RecordSnapshot();
        }

        /// <summary>Ice.Break() 触发：切碎裂状态并立即补记状态变化。</summary>
        private void OnIceBroken(GameObject _)
        {
            SetBroken(true);
            RecordSnapshot();
            if (!IsRewindOperationLocked)
            {
                PlayIceParticle();
                AudioManager.Instance.PlaySFX(SFXType.IceBroken);
            }
            shakeEvent.RaiseShakeEvent(hitShakeParams);
        }

        /// <summary>切换碎裂/完整状态（视觉 + 碰撞）。</summary>
        private void SetBroken(bool broken)
        {
            isBroken = broken;
            blockCollider.enabled = !broken; // 碎裂时关闭碰撞（可通行）
            intactRenderer.gameObject.SetActive(!broken);
            if (brokenRenderer != null) brokenRenderer.gameObject.SetActive(broken); // 可选：未配置时只隐藏完整贴图
        }

        /// <summary>向中央粒子管理器请求在本冰块位置播放冰粒子。</summary>
        private void PlayIceParticle()
        {
            spawnParticleEvent?.RaiseSpawnParticleEvent(transform.position, ParticleType.Ice);
        }

        // ===== 事件 =====
        private void OnReincarnationBeg() => StartRewind();

        private void OnReincarnationEnd()
        {
            StopAllCoroutines();
            OnUnfreeze();
            if (this == null) return;
            ClearSnapshots();
            isRewinding = false;
            isRewindCoolingDown = false;
        }

        // ===== RewindableBase 实现 =====
        public override int SnapshotCount => snapshots.Count;

        /// <summary>状态未变化时丢弃本次记录；变化时追加差异快照。</summary>
        public override void RecordSnapshot()
        {
            if (IsRewindOperationLocked) return;

            float now = Time.time;
            TrimExpiredSnapshots(now, GetRewindableSeconds());

            if (snapshots.Count == 0)
            {
                snapshots.Add(new IceBlockSnapshot { time = now, isBroken = isBroken });
                return;
            }

            int lastIndex = snapshots.Count - 1;
            IceBlockSnapshot previous = snapshots[lastIndex];
            if (previous.isBroken == isBroken) return;

            // 把旧状态贴到切换边界前，供基类倒放算法准确跨回变化前状态。
            previous.time = Mathf.Max(previous.time, now - TransitionBoundaryOffset);
            snapshots[lastIndex] = previous;
            snapshots.Add(new IceBlockSnapshot { time = now, isBroken = isBroken });
        }

        public override void StartRewind()
        {
            if (IsRewindOperationLocked) return;
            if (snapshots.Count == 0) return;

            float now = Time.time;
            TrimExpiredSnapshots(now, GetRewindableSeconds());

            // 倒放数组从池中借出（数组长度可能大于实际数），CopyTo 填入；协程内部使用 count 而非数组长度。
            int count = snapshots.Count;
            borrowedPlaybackArray = snapshotArrayPool.Get(count);
            snapshots.CopyTo(borrowedPlaybackArray, 0);

            // 关键行为：倒放起点的最后一帧时间戳改成 now，保证从当前时刻开始倒退
            int lastIndex = count - 1;
            IceBlockSnapshot current = borrowedPlaybackArray[lastIndex];
            current.time = now;
            borrowedPlaybackArray[lastIndex] = current;

            StartCoroutine(RewindBackwards(borrowedPlaybackArray, count, ApplySnapshot, rewindSpeed,
                GetRewindableSeconds, rewindCooldownSeconds));
        }

        /// <summary>裁剪过期变化，仅保留窗口内记录及其前一个边界状态。</summary>
        private void TrimExpiredSnapshots(float now, float rewindableSeconds)
        {
            if (snapshots.Count <= 1) return;

            float expireBefore = now - Mathf.Max(0f, rewindableSeconds);
            int firstRecentIndex = -1;
            for (int i = 0; i < snapshots.Count; i++)
            {
                if (snapshots[i].time >= expireBefore)
                {
                    firstRecentIndex = i;
                    break;
                }
            }

            if (firstRecentIndex < 0)
            {
                IceBlockSnapshot current = snapshots[snapshots.Count - 1];
                snapshots.Clear();
                snapshots.Add(current);
                return;
            }

            int removeCount = Mathf.Max(0, firstRecentIndex - 1);
            if (removeCount > 0)
                snapshots.RemoveRange(0, removeCount);
        }

        private void ApplySnapshot(IceBlockSnapshot snap)
        {
            // 还原碎裂状态：状态不同才切（避免重复 SetActive）
            if (snap.isBroken != isBroken)
            {
                SetBroken(snap.isBroken);
                // 同步 Ice 的 isBroken 标志，保持一致
                if (snap.isBroken) ice.Break();     // 已碎则幂等
                else
                {
                    ice.Restore();
                    AudioManager.Instance.PlaySFX(SFXType.IceFreeze);
                    PlayIceParticle();
                }
            }
        }

        private float GetRewindableSeconds()
        {
            return ReincarnationManager.Instance.CurrentRewindableSeconds;
        }

        protected override bool ShouldContinueRewind() => Input.GetKey(KeyCode.R);

        protected override void OnFreeze() { /* 静态冰块无需冻结特殊处理 */ }

        protected override void OnUnfreeze() { /* 无需解冻处理 */ }

        protected override void ClearSnapshots()
        {
            snapshots.Clear();
            // 归还倒放数组到池（与 StartRewind 的借出配对）
            if (borrowedPlaybackArray != null)
            {
                snapshotArrayPool.Return(borrowedPlaybackArray);
                borrowedPlaybackArray = null;
            }
        }
    }
}
