using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.Audio
{
    /// <summary>
    /// Plays what SoundManager requests: a pool of SFX AudioSources (no AudioSource is created during play) and one music
    /// source with fades. DontDestroyOnLoad; a second copy from a reloaded scene removes itself so sounds never double.
    /// Same behaviour as the Sand Truck AudioSystem.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioSystem : MonoBehaviour
    {
        private const float MinClipTail = 0.01f;

        // Dedupe only (the first copy lives, a reloaded scene's copy destroys itself). Nothing reads it from outside.
        private static AudioSystem s_active;

        [Header("SFX Pool")]
        [Tooltip("Pooled AudioSources for SFX (one per sound playing at the same time).")]
        [SerializeField, Min(1)] private int _sfxPoolSize = 16;

        [Header("Music")]
        [Tooltip("Music source. Created automatically when empty.")]
        [SerializeField] private AudioSource _musicSource;

        [Header("Global Volume")]
        [Tooltip("Master volume for everything.")]
        [SerializeField, Range(0f, 1f)] private float _masterVolume = 1f;

        [Tooltip("Volume for all sound effects.")]
        [SerializeField, Range(0f, 1f)] private float _sfxVolume = 1f;

        [Tooltip("Volume for the music.")]
        [SerializeField, Range(0f, 1f)] private float _musicVolume = 1f;

        private readonly List<AudioSource> _sfxPool = new(32);
        private Transform _poolParent;
        private Coroutine _musicFade;
        private bool _duplicate;

        private void Awake()
        {
            if (s_active != null && s_active != this)
            {
                _duplicate = true;
                Destroy(gameObject);
                return;
            }

            s_active = this;
            _poolParent = new GameObject($"{name}_SFXPool").transform;
            _poolParent.SetParent(transform, false);

            if (_musicSource == null)
            {
                GameObject go = new("MusicSource");
                go.transform.SetParent(transform, false);
                _musicSource = go.AddComponent<AudioSource>();
                _musicSource.playOnAwake = false;
                _musicSource.loop = true;
                _musicSource.spatialBlend = 0f;
            }

            _musicSource.ignoreListenerPause = true;
            CreateSfxPool();
            transform.SetParent(null, true);
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            if (_duplicate)
            {
                return;
            }

            SoundManager.OnSFXRequested += HandleSfxRequest;
            SoundManager.OnStopSFXRequested += HandleStopSfxRequest;
            SoundManager.OnStopAllSFXRequested += HandleStopAllSfx;
            SoundManager.OnMusicRequested += HandleMusicRequest;
            SoundManager.OnStopMusicRequested += HandleStopMusic;
            AudioPrefs.MusicChanged += HandleMusicSwitch;
        }

        private void OnDisable()
        {
            if (_duplicate)
            {
                return;
            }

            SoundManager.OnSFXRequested -= HandleSfxRequest;
            SoundManager.OnStopSFXRequested -= HandleStopSfxRequest;
            SoundManager.OnStopAllSFXRequested -= HandleStopAllSfx;
            SoundManager.OnMusicRequested -= HandleMusicRequest;
            SoundManager.OnStopMusicRequested -= HandleStopMusic;
            AudioPrefs.MusicChanged -= HandleMusicSwitch;
        }

        private void OnDestroy()
        {
            if (s_active == this)
            {
                s_active = null;
            }
        }

        private void CreateSfxPool()
        {
            _sfxPool.Clear();
            for (int i = 0; i < _sfxPoolSize; i++)
            {
                GameObject go = new($"SFX_{i}");
                go.transform.SetParent(_poolParent, false);
                AudioSource src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _sfxPool.Add(src);
            }
        }

        private AudioSource GetAvailableSource()
        {
            for (int i = 0; i < _sfxPool.Count; i++)
            {
                if (!_sfxPool[i].isPlaying)
                {
                    return _sfxPool[i];
                }
            }

            return _sfxPool[0];
        }

        private void HandleSfxRequest(SoundManager.SoundRequest r)
        {
            if (r.clip == null)
            {
                return;
            }

            bool tracked = !string.IsNullOrEmpty(r.id) || r.loop;
            AudioSource source = GetAvailableSource();
            Configure(source, r);
            if (r.oneShot && !tracked && (r.position == null || r.spatialBlend <= 0f))
            {
                source.PlayOneShot(r.clip, r.volume * _sfxVolume * _masterVolume);
                return;
            }

            source.gameObject.name = string.IsNullOrEmpty(r.id) ? "SFX_Pooled" : $"SFX_{r.id}";
            source.clip = r.clip;
            source.volume = r.volume * _sfxVolume * _masterVolume;
            source.loop = r.loop;
            if (r.position != null)
            {
                source.transform.position = r.position.Value;
            }

            source.time = Mathf.Clamp(r.startTime, 0f, Mathf.Max(0f, r.clip.length - MinClipTail));
            if (r.delay > 0f)
            {
                source.PlayDelayed(r.delay);
            }
            else
            {
                source.Play();
            }
        }

        private static void Configure(AudioSource src, SoundManager.SoundRequest r)
        {
            src.spatialBlend = Mathf.Clamp01(r.spatialBlend);
            src.panStereo = r.panStereo;
            src.transform.localPosition = Vector3.zero;
            src.playOnAwake = false;
            src.pitch = r.pitch;
            src.ignoreListenerPause = r.ignorePause;
        }

        private void HandleStopSfxRequest(SoundManager.SoundRequest r)
        {
            for (int i = 0; i < _sfxPool.Count; i++)
            {
                AudioSource s = _sfxPool[i];
                bool idMatch = !string.IsNullOrEmpty(r.id) && s.gameObject.name.Contains(r.id);
                bool clipMatch = r.clip != null && s.clip == r.clip;
                if (idMatch || clipMatch)
                {
                    s.Stop();
                    s.clip = null;
                    s.gameObject.name = "SFX_Idle";
                }
            }
        }

        private void HandleStopAllSfx()
        {
            for (int i = 0; i < _sfxPool.Count; i++)
            {
                _sfxPool[i].Stop();
                _sfxPool[i].clip = null;
            }
        }

        private void HandleMusicRequest(SoundManager.MusicRequest m)
        {
            if (m.clip == null)
            {
                return;
            }

            if (_musicFade != null)
            {
                StopCoroutine(_musicFade);
                _musicFade = null;
            }

            _musicSource.loop = m.loop;
            _musicSource.pitch = m.pitch;
            float target = m.volume * _musicVolume * _masterVolume;

            // Same clip already playing and no restart asked: only the volume changes (ducking).
            if (_musicSource.isPlaying && !m.stopPrevious && _musicSource.clip == m.clip)
            {
                _musicFade = StartCoroutine(FadeVolume(target, m.fadeDuration));
                return;
            }

            if (m.fadeDuration > 0f)
            {
                _musicFade = StartCoroutine(Crossfade(m.clip, target, m.fadeDuration));
                return;
            }

            _musicSource.clip = m.clip;
            _musicSource.volume = target;
            _musicSource.Play();
        }

        private IEnumerator Crossfade(AudioClip clip, float target, float duration)
        {
            float half = duration * 0.5f;
            float start = _musicSource.isPlaying ? _musicSource.volume : 0f;
            for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
            {
                _musicSource.volume = Mathf.Lerp(start, 0f, t / half);
                yield return null;
            }

            _musicSource.Stop();
            _musicSource.clip = clip;
            _musicSource.Play();
            for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
            {
                _musicSource.volume = Mathf.Lerp(0f, target, t / half);
                yield return null;
            }

            _musicSource.volume = target;
            _musicFade = null;
        }

        private IEnumerator FadeVolume(float target, float duration)
        {
            float start = _musicSource.volume;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                _musicSource.volume = Mathf.Lerp(start, target, t / duration);
                yield return null;
            }

            _musicSource.volume = target;
            _musicFade = null;
        }

        private void HandleStopMusic()
        {
            if (_musicFade != null)
            {
                StopCoroutine(_musicFade);
                _musicFade = null;
            }

            _musicSource.Stop();
            _musicSource.clip = null;
        }

        /// <summary>Music switched off in settings: stop at once (switching on again is handled by whoever plays music).</summary>
        private void HandleMusicSwitch(bool on)
        {
            if (!on)
            {
                HandleStopMusic();
            }
        }
    }
}
