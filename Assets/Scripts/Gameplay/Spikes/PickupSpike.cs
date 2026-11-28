using Player;
using Systems.Audio;
using UnityEngine;

namespace Gameplay.Spikes
{
    public class PickupSpike : MonoBehaviour
    {
        private bool isEquipped;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!isEquipped && other.CompareTag("Player"))
            {
                PickUp();
                return;
            }

            if (isEquipped && other.TryGetComponent<Ice.Ice>(out var ice))
            {
                ice.Break();
                Destroy(gameObject);
            }
        }

        private void PickUp()
        {
            isEquipped = true;
            transform.SetParent(WearableManager.Instance.SelfTransform);
            transform.localPosition = Vector3.zero;
            AudioManager.Instance.PlaySFX(SFXType.PickUp);
        }
    }
}
