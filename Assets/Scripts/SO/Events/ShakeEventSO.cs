using System;
using Systems.Camera;
using UnityEngine;

namespace SO.Events
{
    [CreateAssetMenu(fileName = "ShakeEventSO", menuName = "Events/ShakeEventSO", order = 0)]
    public class ShakeEventSO : ScriptableObject
    {
        public event Action<CameraShake.ShakeParameters> ShakeEvent;

        public void RaiseShakeEvent(CameraShake.ShakeParameters parameters)
        {
            ShakeEvent?.Invoke(parameters);
        }
    }
}
