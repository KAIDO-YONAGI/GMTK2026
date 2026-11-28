using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Managers
{
    [Serializable]
    public class RetryConfig
    {
        [Tooltip("用于识别当前关卡的匹配场景。")]
        [SerializeField] private GameSceneSO matchScene;

        [Tooltip("重试时按顺序完整重载的 Additive 场景组。")]
        [FormerlySerializedAs("scenes")]
        [SerializeField] private List<GameSceneSO> scenesToReload = new List<GameSceneSO>();

        [Tooltip("重试出生点；为零向量时回退到 Match Scene 的初始位置。")]
        [SerializeField] private Vector3 spawnPosition;

        public GameSceneSO MatchScene => matchScene;
        public List<GameSceneSO> ScenesToReload => scenesToReload;
        public Vector3 SpawnPosition => spawnPosition;
    }

    /// <summary>
    /// 集中式重试协调器：常驻场景只保留一个实例。
    /// RetryButton 广播重试事件后，本类按当前内容场景匹配重载场景组，
    /// 再经 SceneChanger 的唯一入口切场；框架包本身不内置重试流程。
    /// </summary>
    public class RetryManager : YSingleton<RetryManager>
    {
        [Header("重试事件")]
        [Tooltip("RetryButton 广播的重试请求事件。")]
        [SerializeField] private VoidEventSO retryEventSO;

        [Header("重试配置")]
        [Tooltip("按场景配置的重载组，由 PersistentScene 统一维护。")]
        [SerializeField] private RetryConfig[] retryConfigs;

        protected override void Awake()
        {
            Debug.Assert(retryEventSO != null, nameof(retryEventSO), this);
            Debug.Assert(retryConfigs != null, nameof(retryConfigs), this);
            for (int i = 0; i < retryConfigs.Length; i++)
            {
                Debug.Assert(retryConfigs[i] != null, $"{nameof(retryConfigs)}[{i}]", this);
                Debug.Assert(retryConfigs[i].MatchScene != null, $"{nameof(retryConfigs)}[{i}].MatchScene", this);
            }

            base.Awake();
        }

        private void OnEnable()
        {
            retryEventSO.VoidEvent += OnReTry;
        }

        private void OnDisable()
        {
            retryEventSO.VoidEvent -= OnReTry;
        }

        private void OnReTry()
        {
            GameSceneSO currentScene = SceneChanger.Instance.GetCurrentGameScene();
            RetryConfig config = GetConfig(currentScene);
            if (config == null)
            {
                Debug.LogWarning($"[RetryManager] No retry config matches scene '{(currentScene != null ? currentScene.name : "<none>")}'.");
                return;
            }

            List<GameSceneSO> scenes = config.ScenesToReload;
            foreach (GameSceneSO scene in scenes)
            {
                if (PersistentSceneRegistry.IsPersistent(scene))
                {
                    Debug.LogError(
                        $"[RetryManager] Retry config for '{config.MatchScene.name}' references persistent scene " +
                        $"'{scene.sceneName}'. Retry was cancelled to protect persistent state.");
                    return;
                }
            }

            Vector3 position = config.SpawnPosition == Vector3.zero
                ? config.MatchScene.initialPosition
                : config.SpawnPosition;
            SceneChanger.Instance.RequestSceneLoad(new List<GameSceneSO>(scenes), position, true);
        }

        private RetryConfig GetConfig(GameSceneSO scene)
        {
            // 首个场景组加载完成前没有当前场景，属于正常状态，直接返回未匹配。
            if (scene == null)
                return null;

            foreach (RetryConfig config in retryConfigs)
            {
                if (config.MatchScene == scene)
                    return config;
            }

            return null;
        }
    }
}