using System.Collections.Generic;
using SO.Events;
using SO.Scene;
using UnityEngine;

namespace Managers
{
    public class AgeManager : YSingleton<AgeManager>
    {
        [SerializeField] private float startingAge = 20f;
        [SerializeField] private float maxAge = 100f;
        [SerializeField] private float agePerSecond = 1f;
        [SerializeField] private DeathEventSO_ deathEventSO;
        [SerializeField] private SceneLoadEventSO sceneLoadEventSO;
        [SerializeField] private DifficultySettingsSO difficultySettings;

        private bool isInLevel;
        private float currentAge;

        public float CurrentAge => currentAge;
        public float AgeNormalized => Mathf.Clamp01((currentAge - startingAge) / (maxAge - startingAge));
        public bool IsDead => currentAge >= maxAge;

        protected override void OnSingletonInitialized()
        {
            Debug.Assert(deathEventSO != null, nameof(deathEventSO), this);
            Debug.Assert(sceneLoadEventSO != null, nameof(sceneLoadEventSO), this);
            Debug.Assert(difficultySettings != null, nameof(difficultySettings), this);
            currentAge = startingAge;
        }

        private void OnEnable()
        {
            sceneLoadEventSO.LoadRequestEvent += OnSceneLoadRequest;
        }

        private void OnDisable()
        {
            sceneLoadEventSO.LoadRequestEvent -= OnSceneLoadRequest;
        }

        private void OnSceneLoadRequest(List<GameSceneSO> scenes, Vector3 position, bool isToFade)
        {
            // 配置表内容属于数据：没有该场景的条目时沿用当前年龄速度。
            if (difficultySettings.entries != null && scenes != null && scenes.Count > 0)
            {
                GameSceneSO targetScene = scenes[0];
                foreach (var entry in difficultySettings.entries)
                {
                    if (entry.scene == targetScene)
                    {
                        agePerSecond = entry.agePerSecond;
                        break;
                    }
                }
            }

            isInLevel = true;
            currentAge = startingAge;
        }

        private void Update()
        {
            if (!isInLevel) return;
            if (IsDead) return;
            if (TimeManager.Instance.IsGamePaused()) return;

            // 待办：后期合并代码后，需判断玩家单例是否存在再计时。
            // if (Player.Instance == null) return;

            currentAge += agePerSecond * Time.deltaTime;

            if (currentAge >= maxAge)
            {
                currentAge = maxAge;
                deathEventSO.RaiseDeathEvent(DeathType.OldDead);
            }
        }
    }
}
