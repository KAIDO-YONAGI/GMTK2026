using SO.Events;
using UnityEngine;

namespace Managers
{
    public class DeathManager : YSingleton<DeathManager>
    {
        [SerializeField] private DeathEventSO_ deathEventSO;
        [SerializeField] private ToggleCanvasEventSO gameOverToggleEventSO;

        public DeathType LastDeathType { get; private set; }

        protected override void OnSingletonInitialized()
        {
            Debug.Assert(deathEventSO != null, nameof(deathEventSO), this);
            Debug.Assert(gameOverToggleEventSO != null, nameof(gameOverToggleEventSO), this);
        }

        private void OnEnable()
        {
            deathEventSO.deathEvent += OnDeath;
        }

        private void OnDisable()
        {
            deathEventSO.deathEvent -= OnDeath;
        }

        private void OnDeath(DeathType type)
        {
            LastDeathType = type;
            TimeManager.Instance.PauseGame();
            gameOverToggleEventSO.RaiseToggleCanvasEvent(true);
        }
    }
}
