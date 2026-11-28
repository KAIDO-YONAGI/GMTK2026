using Managers;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Systems.Rendering
{
    [RequireComponent(typeof(Volume))]
    public class VolumeManager : YSingleton<VolumeManager>
    {
        [SerializeField, Min(0f)] private float maxVignetteIntensity = 0.5f;

        private Volume volume;

        // 以下后处理组件都来自 Volume Profile，属于可选配置：Profile 未启用对应组件时保持为 null。
        private Vignette vignette;
        private ColorAdjustments colorAdjustments;
        private Bloom bloom;
        private DepthOfField depthOfField;
        private Tonemapping tonemapping;

        protected override void OnSingletonInitialized()
        {
            volume = GetComponent<Volume>();
            Debug.Assert(volume != null, nameof(volume), this);
            CacheComponents();
        }

        private void Update()
        {
            if (vignette == null) return; // 可选组件未配置：没有可驱动的暗角

            float t = AgeManager.Instance.AgeNormalized;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = Mathf.Lerp(0f, maxVignetteIntensity, Mathf.Pow(t, 0.5f));
        }

        private void CacheComponents()
        {
            // Profile 未配置时所有后处理组件保持为 null（可选）。
            if (volume.profile == null) return;
            volume.profile.TryGet(out vignette);
            volume.profile.TryGet(out colorAdjustments);
            volume.profile.TryGet(out bloom);
            volume.profile.TryGet(out depthOfField);
            volume.profile.TryGet(out tonemapping);
        }

        public Vignette Vignette => vignette;
        public ColorAdjustments ColorAdjustments => colorAdjustments;
        public Bloom Bloom => bloom;
        public DepthOfField DepthOfField => depthOfField;
        public Tonemapping Tonemapping => tonemapping;

        public void SetVignetteIntensity(float intensity)
        {
            if (vignette == null) return;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = intensity;
        }

        public void SetSaturation(float saturation)
        {
            if (colorAdjustments == null) return;
            colorAdjustments.saturation.overrideState = true;
            colorAdjustments.saturation.value = saturation;
        }

        public void SetExposure(float exposure)
        {
            if (colorAdjustments == null) return;
            colorAdjustments.postExposure.overrideState = true;
            colorAdjustments.postExposure.value = exposure;
        }

        public void SetBloomIntensity(float intensity)
        {
            if (bloom == null) return;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = intensity;
        }

        public void EnableVignette(bool enable)
        {
            if (vignette == null) return;
            vignette.active = enable;
        }

        public void EnableBloom(bool enable)
        {
            if (bloom == null) return;
            bloom.active = enable;
        }
    }
}
