using System.Collections;
using System.Collections.Generic;
using Managers;
using SO.Events;
using UnityEngine;

namespace UI.HUD
{
    /// <summary>
    /// 生命心界面：根据血量显示一排心，一滴血对应一颗心。
    /// 订阅 HealthChangedEvent（IntEventSO，广播当前血量）：
    ///   - 满血时所有心可见（透明度为 1）
    ///   - 扣血时对应位置的心淡出消失（留空位）
    ///   - 回血时新心淡入出现
    /// 淡入淡出通过 CanvasGroup 的透明度和协程实现（参照 GuideCanvas.FadeRoutine 模式）。
    /// </summary>
    public class HealthHeartUI : MonoBehaviour
    {
        [Header("事件")]
        [Tooltip("生命值变更事件，由生命值管理器广播当前生命值。")]
        [SerializeField] private IntEventSO healthChangedEvent;

        [Header("生命心配置")]
        [Tooltip("单颗生命心预制件，需包含图像组件和画布组。")]
        [SerializeField] private GameObject heartPrefab;

        [Tooltip("生命心组的父节点，通常挂横向布局组件自动排列。")]
        [SerializeField] private Transform heartContainer;

        [Header("淡入淡出")]
        [Tooltip("心淡入淡出时长（秒）。0 = 瞬间切换。")]
        [SerializeField] private float fadeDuration = 0.3f;

        // 所有心的 CanvasGroup（索引 0 是第一点生命值，也是最左边的心）。
        private readonly List<CanvasGroup> hearts = new List<CanvasGroup>();
        // 每颗心各自的淡出协程句柄，便于重复触发时先停旧的
        private readonly List<Coroutine> heartCoroutines = new List<Coroutine>();

        private void Awake()
        {
            Debug.Assert(healthChangedEvent != null, nameof(healthChangedEvent), this);
            Debug.Assert(heartPrefab != null, nameof(heartPrefab), this);
            Debug.Assert(heartContainer != null, nameof(heartContainer), this);
        }

        private void Start()
        {
            // 启动顺序例外：HealthManager 位于另一常驻场景，加载完成前单例可能尚未注册，
            // 此时直接返回（不生成生命心）。这是本组件唯一的单例判空点。
            if (HealthManager.Instance == null) return;

            SpawnHearts(HealthManager.Instance.MaxHealth);
            // 初始化显示为当前血量（避免开局闪烁）
            RefreshHeartVisibility(HealthManager.Instance.CurrentHealth, instant: true);
        }

        private void OnEnable()
        {
            healthChangedEvent.IntEvent += OnHealthChanged;
        }

        private void OnDisable()
        {
            healthChangedEvent.IntEvent -= OnHealthChanged;
        }

        /// <summary>按最大血量生成对应数量的心。</summary>
        private void SpawnHearts(int maxHealth)
        {
            for (int i = 0; i < maxHealth; i++)
            {
                GameObject heart = Instantiate(heartPrefab, heartContainer);
                var group = heart.GetComponent<CanvasGroup>();
                if (group == null) group = heart.AddComponent<CanvasGroup>();
                group.alpha = 1f; // 默认满血时可见。
                hearts.Add(group);
                heartCoroutines.Add(null);
            }
        }

        /// <summary>血量变化回调：刷新每颗心的可见性。</summary>
        private void OnHealthChanged(int currentHealth)
        {
            RefreshHeartVisibility(currentHealth, instant: false);
        }

        /// <summary>
        /// 按当前血量刷新所有心：索引 &lt; currentHealth 的心可见，其余淡出。
        /// instant 参数为 true 时立即切换（初始化用），否则执行淡入淡出协程。
        /// </summary>
        private void RefreshHeartVisibility(int currentHealth, bool instant)
        {
            for (int i = 0; i < hearts.Count; i++)
            {
                float targetAlpha = i < currentHealth ? 1f : 0f;
                var group = hearts[i];
                if (group == null) continue;

                if (instant || fadeDuration <= 0f)
                {
                    group.alpha = targetAlpha;
                    continue;
                }

                // 停掉这颗心旧的淡出协程，再启动新的
                if (heartCoroutines[i] != null) StopCoroutine(heartCoroutines[i]);
                heartCoroutines[i] = StartCoroutine(FadeHeart(group, targetAlpha, i));
            }
        }

        /// <summary>单颗心的透明度渐变协程（参照 GuideCanvas.FadeRoutine）。</summary>
        private IEnumerator FadeHeart(CanvasGroup group, float targetAlpha, int index)
        {
            float startAlpha = group.alpha;
            if (Mathf.Approximately(startAlpha, targetAlpha))
            {
                heartCoroutines[index] = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / fadeDuration);
                yield return null;
            }

            group.alpha = targetAlpha;
            heartCoroutines[index] = null;
        }
    }
}
