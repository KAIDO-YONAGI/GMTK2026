using UnityEngine;

namespace Systems.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public class AudioPlayer : MonoBehaviour
    {
        private AudioSource _source;
        private AudioManager _manager;

        private void Awake()
        {
            _source = GetComponent<AudioSource>();
            Debug.Assert(_source != null, nameof(_source), this);
        }

        public void Init(AudioManager manager)
        {
            Debug.Assert(manager != null, nameof(manager), this);
            _manager = manager;
            _source.playOnAwake = false;
            _source.loop = false;
            gameObject.SetActive(false);
        }

        public void Play(AudioClip clip, float volume, float pitch = 1f)
        {
            _source.clip = clip;
            _source.volume = volume;
            _source.pitch = pitch;
            gameObject.SetActive(true);
            _source.Play();
            StartCoroutine(WaitForEnd());
        }

        private System.Collections.IEnumerator WaitForEnd()
        {
            while (_source.isPlaying)
                yield return null;
            _manager.ReturnPlayer(this);
        }

        public void StopAndReturn()
        {
            StopAllCoroutines();
            _source.Stop();
            _manager.ReturnPlayer(this);
        }

        private void OnDisable()
        {
            StopAllCoroutines();
        }
    }
}
