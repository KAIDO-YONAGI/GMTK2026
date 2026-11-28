using UnityEngine;

namespace Systems.Animation
{
    /// <summary>
    /// 使用 Unity 原生 Animator 播放动画的实现。
    /// 该组件只需要与 Animator 挂在同一个 GameObject 上，不需要额外检查器配置。
    /// </summary>
    /// <remarks>
    /// 重要约定：传入的 AnimationClip.name 必须与 Animator Controller 中对应的 State.name 一致。
    /// 例如 Attack.anim 对应的动画片段名称为 Attack，Animator State 也必须命名为 Attack。
    /// </remarks>
    public class UnityAnimatorPlayer : AnimationPlayerBase
    {
        private Animator animator;
        private int stateHash;
        private int activeLayer;

        private void Awake()
        {
            // UnityAnimatorPlayer 与 Animator 必须位于同一个 GameObject。
            animator = GetComponent<Animator>();
            Debug.Assert(animator != null, nameof(animator), this);
        }

        protected override bool PlayClip(AnimationClip clip, AnimationPlayParameters parameters)
        {
            // Animator.Play 接收的是 State 而不是 AnimationClip，因此使用动画片段名称查找 State。
            if (!TryGetAnimator(parameters.layer, out int layer))
                return false;

            string stateName = clip.name;
            stateHash = Animator.StringToHash(animator.GetLayerName(layer) + "." + stateName);

            if (!animator.HasState(layer, stateHash))
            {
                // 播放失败通常表示 Animator State 没有按动画片段名称命名，或 State 不在指定层。
                Debug.LogError(
                    $"Animation State '{stateName}' was not found on Animator layer {layer}. " +
                    "The Animator State name must match the AnimationClip name.",
                    this);
                return false;
            }

            activeLayer = layer;
            animator.speed = parameters.speedScale;
            animator.Play(stateHash, activeLayer, parameters.startNormalizedTime);
            return true;
        }

        protected override void StopClip()
        {
            animator.speed = 0f;
        }

        protected override void PauseClip()
        {
            animator.speed = 0f;
        }

        protected override void ResumeClip()
        {
            animator.speed = SpeedScale;
        }

        protected override void SetSpeedScale(float value)
        {
            animator.speed = value;
        }

        protected override float GetNormalizedTime()
        {
            // Animator 的 normalizedTime 在非循环动画结束时会达到 1 以上。
            if (!TryGetAnimator(activeLayer, out _))
                return 0f;

            return animator.GetCurrentAnimatorStateInfo(activeLayer).normalizedTime;
        }

        protected override bool IsPlaybackStateActive()
        {
            // 如果其他逻辑切换了 State，则当前播放视为被中断。
            if (!TryGetAnimator(activeLayer, out _))
                return false;

            return animator.GetCurrentAnimatorStateInfo(activeLayer).fullPathHash == stateHash;
        }

        protected override bool RestartClip(float normalizedTime)
        {
            // 循环动画每轮重新从指定归一化时间开始。
            if (!TryGetAnimator(activeLayer, out _))
                return false;

            animator.Play(stateHash, activeLayer, normalizedTime);
            return true;
        }

        private bool TryGetAnimator(int requestedLayer, out int layer)
        {
            layer = 0;

            // 没有 Controller 的 Animator 没有可用层，属于数据配置问题，无法播放。
            if (animator.layerCount == 0)
                return false;

            layer = Mathf.Clamp(requestedLayer, 0, animator.layerCount - 1);
            return true;
        }
    }
}
