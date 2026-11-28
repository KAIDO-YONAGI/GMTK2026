using Systems.Pooling;
using UnityEngine;

namespace Rewind.Ghosts
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerGhost : MonoBehaviour, IPoolable
    {
        private SpriteRenderer _renderer;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            Debug.Assert(_renderer != null, nameof(_renderer), this);
        }

        public SpriteRenderer Renderer => _renderer;

        public void OnPoolGet()
        {
            gameObject.SetActive(true);
        }

        public void OnPoolReturn()
        {
            gameObject.SetActive(false);
        }
    }
}
