using System.Collections.Generic;
using Managers;
using Rewind;
using UnityEngine;
using UnityEngine.UI;

namespace UI.HUD
{
    public class RewindTimeBar : MonoBehaviour
    {
        [SerializeField] private Image fillImage;
        [SerializeField] private Image usableImage;
        [SerializeField] private Gradient colorGradient;
        [SerializeField] private SceneLoadEventSO sceneLoadEventSO;
        [SerializeField] private SceneLoadedEventSO sceneLoadedEvent;
        [SerializeField] private CanvasGroup hudGroup;

        private RectTransform fillRect;
        private RectTransform consumedRect;
        private float fullWidth;

        private bool pendingShow;
        // private float lastAppliedSnapshotTime;
        private float lastUsableImageWidth;

        private float currentUsabelWidth;

        private void Awake()
        {
            Debug.Assert(fillImage != null, nameof(fillImage), this);
            Debug.Assert(usableImage != null, nameof(usableImage), this);
            Debug.Assert(sceneLoadEventSO != null, nameof(sceneLoadEventSO), this);
            Debug.Assert(sceneLoadedEvent != null, nameof(sceneLoadedEvent), this);
            Debug.Assert(hudGroup != null, nameof(hudGroup), this);

            fillRect = fillImage.rectTransform;
            consumedRect = usableImage.rectTransform;
            fullWidth = fillRect.sizeDelta.x;
        }

        private void OnEnable()
        {
            sceneLoadEventSO.LoadRequestEvent += OnSceneLoad;
            sceneLoadedEvent.SceneLoadedEvent += OnSceneLoaded;
        }

        private void OnDisable()
        {
            sceneLoadEventSO.LoadRequestEvent -= OnSceneLoad;
            sceneLoadedEvent.SceneLoadedEvent -= OnSceneLoaded;
        }

        private void OnSceneLoad(List<GameSceneSO> scenes, Vector3 position, bool isToFade)
        {
            hudGroup.alpha = 0;
            hudGroup.interactable = false;
            hudGroup.blocksRaycasts = false;
            pendingShow = scenes != null && scenes.Exists(s => s != null && s.sceneType == MyEnums.SceneType.Location);
        }

        private void OnSceneLoaded(GameSceneSO _)
        {
            hudGroup.alpha = pendingShow ? 1 : 0;
            hudGroup.interactable = pendingShow;
            hudGroup.blocksRaycasts = false;
            pendingShow = false;
        }
    
        private void Update()
        {
            // 启动顺序例外：ReincarnationManager 位于另一常驻场景，加载完成前单例可能尚未注册，
            // 此时跳过本帧刷新；AgeManager 与本组件同场景，注册后必然存在。这是本组件唯一的单例判空点。
            if (AgeManager.Instance == null || ReincarnationManager.Instance == null) return;

            float agingRate = 1f - AgeManager.Instance.AgeNormalized;
            float rewindableSeconds = ReincarnationManager.Instance.AgeLimitedRewindableSeconds;
            float fillAmount = agingRate;

            Vector2 size = fillRect.sizeDelta;
            float fillImageWidth = fullWidth * fillAmount;
            size.x = fillImageWidth;
            fillRect.sizeDelta = size;
            fillImage.color = colorGradient.Evaluate(AgeManager.Instance.AgeNormalized);

            float storedSeconds = ReincarnationManager.Instance.CurrentStoredSeconds;
            float storeFactor = storedSeconds > 0f && rewindableSeconds > 0f
                ?  storedSeconds / rewindableSeconds : 0f;

            if (ReincarnationManager.Instance.IsRewinding)
            {
                float consumed = Mathf.Clamp(ReincarnationManager.Instance.CurrentRewoundGameTime, 0f, storedSeconds);
                float remaining = Mathf.Max(0f, storedSeconds - consumed);
                float t = storedSeconds > 0f ? remaining / storedSeconds : 0f;
            
                currentUsabelWidth = fillImageWidth * storeFactor * t;
                lastUsableImageWidth = currentUsabelWidth;
            }

            else if (ReincarnationManager.Instance.isRewindCoolingDown)
            {
                currentUsabelWidth = lastUsableImageWidth;
            }
            else
            {
                float target = storedSeconds > 0f && rewindableSeconds > 0f
                    ? fillImageWidth * (storedSeconds / rewindableSeconds)
                    : 0f;
                currentUsabelWidth = Mathf.Lerp(currentUsabelWidth, target, Time.deltaTime * 8f);
                if (currentUsabelWidth < 0.5f) currentUsabelWidth = 0f;
            }

            size.x = currentUsabelWidth;
            consumedRect.sizeDelta = size;
        }
    }
}
