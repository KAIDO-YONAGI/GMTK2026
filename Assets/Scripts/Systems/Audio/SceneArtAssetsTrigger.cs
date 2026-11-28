using System.Collections.Generic;
using SO.Scene;
using UnityEngine;

namespace Systems.Audio
{
    /// <summary>
    /// 场景美术资产触发器。放在每个内容场景里，订阅 SceneLoadEventSO。
    /// 当收到事件且目标场景与 artAssets.ownerScene 一致时，本场景即将激活并播放音频；
    /// 否则本场景即将被卸载 → 停止音频。
    /// 同时通过 OnEnable/OnDisable 兜底（场景首次加载/卸载时事件可能尚未触发）。
    /// </summary>
    public class SceneArtAssetsTrigger : MonoBehaviour
    {
        [Header("配置")]
        public SceneArtAssetsSO artAssets;
        public SceneLoadEventSO loadEventSO;

        [Header("音频源")]
        public AudioSource bgmSource;
        public AudioSource ambientSource;

        private bool isMineActive;

        private void Awake()
        {
            Debug.Assert(artAssets != null, nameof(artAssets), this);
            Debug.Assert(loadEventSO != null, nameof(loadEventSO), this);
            Debug.Assert(bgmSource != null, nameof(bgmSource), this);
            Debug.Assert(ambientSource != null, nameof(ambientSource), this);
        }

        void OnEnable()
        {
            loadEventSO.LoadRequestEvent += OnLoadRequest;
            // 场景刚加载时默认假设自己是激活的（首次启动场景时事件还没来得及触发）
            isMineActive = true;
            ApplyAudio();
        }

        void OnDisable()
        {
            loadEventSO.LoadRequestEvent -= OnLoadRequest;
            StopAudio();
        }

        private void OnLoadRequest(List<GameSceneSO> scenes, Vector3 pos, bool isFade)
        {
            // 目标列表包含本场景 SO 时，本场景即将被加载（激活）；SO 未配置所属场景时不激活。
            if (artAssets.ownerScene != null)
                isMineActive = scenes != null && scenes.Contains(artAssets.ownerScene);
            else
                isMineActive = false;
            ApplyAudio();
        }

        private void ApplyAudio()
        {
            if (isMineActive) PlayAudio();
            else StopAudio();
        }

        private void PlayAudio()
        {
            // 音频剪辑是否配置属于 SO 数据，未配置时跳过对应声道。
            if (artAssets.bgm != null)
            {
                bgmSource.clip = artAssets.bgm;
                bgmSource.volume = artAssets.bgmVolume;
                bgmSource.loop = true;
                bgmSource.Play();
            }
            if (artAssets.ambient != null)
            {
                ambientSource.clip = artAssets.ambient;
                ambientSource.volume = artAssets.ambientVolume;
                ambientSource.loop = true;
                ambientSource.Play();
            }
        }

        private void StopAudio()
        {
            bgmSource.Stop();
            ambientSource.Stop();
        }
    }
}
