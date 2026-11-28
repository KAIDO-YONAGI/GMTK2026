using System;
using UnityEngine;

namespace SO.Events
{
    [CreateAssetMenu(fileName = "DeathEventSO", menuName = "Events/DeathEventSO", order = 0)]
    public class DeathEventSO_ : ScriptableObject
    {
        public event Action<DeathType> deathEvent;

        public void RaiseDeathEvent(DeathType type)
        {
            deathEvent?.Invoke(type);
        }
    }
}
