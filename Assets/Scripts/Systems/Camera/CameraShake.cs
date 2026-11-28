using System.Collections.Generic;
using Cinemachine;
using SO.Events;
using UnityEngine;

namespace Systems.Camera
{
    public class CameraShake : MonoBehaviour
    {
        [System.Serializable]
        public struct ShakeParameters
        {
            public float intensity;
            public float duration;
            public float frequency;
        }

        [SerializeField] private ShakeEventSO shakeEvent;
        // 可选：未在 Inspector 配置时从本物体自动获取，场景中没有虚拟相机时不产生震动。
        [Tooltip("驱动本次震动的虚拟相机。未配置时会从当前物体自动获取。")]
        [SerializeField] private CinemachineVirtualCamera virtualCamera;

        private struct ActiveShake
        {
            public float startTime;
            public float duration;
            public float intensity;
            public float frequency;

            public ActiveShake(ShakeParameters p, float now)
            {
                startTime = now;
                duration = p.duration;
                intensity = p.intensity;
                frequency = p.frequency;
            }
        }

        private List<ActiveShake> _activeShakes = new();
        // 可选：虚拟相机未配置 CinemachineBasicMultiChannelPerlin 时保持为 null，LateUpdate 跳过震动。
        private CinemachineBasicMultiChannelPerlin _noise;

        private void Awake()
        {
            Debug.Assert(shakeEvent != null, nameof(shakeEvent), this);

            // 脚本挂在虚拟相机上时，自动获取自身的虚拟相机组件。
            if (virtualCamera == null)
                virtualCamera = GetComponent<CinemachineVirtualCamera>();
            if (virtualCamera != null)
                _noise = virtualCamera.GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
        }

        private void OnEnable()
        {
            shakeEvent.ShakeEvent += OnShakeEvent;
        }

        private void OnDisable()
        {
            shakeEvent.ShakeEvent -= OnShakeEvent;
        }

        private void OnShakeEvent(ShakeParameters parameters)
        {
            _activeShakes.Add(new ActiveShake(parameters, Time.time));
        }

        private void LateUpdate()
        {
            if (_noise == null) return; // 可选依赖未配置：本次没有可驱动的噪声组件

            float now = Time.time;
            float totalAmplitude = 0f;
            float weightedFrequency = 0f;

            for (int i = _activeShakes.Count - 1; i >= 0; i--)
            {
                ActiveShake shake = _activeShakes[i];
                float elapsed = now - shake.startTime;

                if (elapsed >= shake.duration)
                {
                    _activeShakes.RemoveAt(i);
                    continue;
                }

                // 平方衰减：开始最强，末尾平滑收敛到 0
                float normalized = 1f - elapsed / shake.duration;
                float decay = normalized * normalized;
                float amplitude = shake.intensity * decay;

                totalAmplitude += amplitude;
                // 按振幅加权累计频率，多段震动叠加时取主导震动的频率。
                weightedFrequency += amplitude * shake.frequency;
            }

            // 通过 Cinemachine 的噪声组件驱动震动，不直接修改 transform.position，
            // 避免被 CinemachineBrain 在同一帧覆盖。
            _noise.m_AmplitudeGain = totalAmplitude;
            _noise.m_FrequencyGain = totalAmplitude > 0f ? weightedFrequency / totalAmplitude : 0f;
        }
    }
}
