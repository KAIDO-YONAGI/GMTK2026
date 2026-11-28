using Managers;
using UnityEngine;

namespace Gameplay.Spikes
{
    public class TrapSpike : MonoBehaviour
    {
        [SerializeField] private int damage = 1;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;

            HealthManager.Instance.ChangeHealth(-damage);
        }
    }
}
