using System;
using UnityEngine;

namespace ThreadPuzzle.Audio
{
    /// <summary>
    /// Event hub for audio (same API as the Sand Truck SoundManager): anything can request a sound or music; the scene's
    /// AudioSystem listens and plays it from its pooled sources. Nothing here holds state or touches AudioSources.
    /// </summary>
    public static class SoundManager
    {
        public struct SoundRequest
        {
            public AudioClip clip;
            public float volume;
            public float pitch;
            public float spatialBlend;
            public float panStereo;
            public bool loop;
            public bool oneShot;
            public Vector3? position;
            public float delay;
            public string id;
            public bool ignorePause;
            public float startTime;

            public static SoundRequest Default(AudioClip c) => new()
            {
                clip = c,
                volume = 1f,
                pitch = 1f,
                spatialBlend = 0f,
                panStereo = 0f,
                loop = false,
                oneShot = true,
                position = null,
                delay = 0f,
                id = null
            };
        }

        public struct MusicRequest
        {
            public AudioClip clip;
            public float volume;
            public float pitch;
            public bool loop;
            public float fadeDuration;
            public bool stopPrevious;
            public string id;

            public static MusicRequest Default(AudioClip c) => new()
            {
                clip = c,
                volume = 1f,
                pitch = 1f,
                loop = true,
                fadeDuration = 0.5f,
                stopPrevious = true,
                id = null
            };
        }

        public static event Action<SoundRequest> OnSFXRequested;
        public static event Action<SoundRequest> OnStopSFXRequested;
        public static event Action OnStopAllSFXRequested;
        public static event Action<MusicRequest> OnMusicRequested;
        public static event Action OnStopMusicRequested;

        public static void InvokeSFX(AudioClip clip, float volume = 1f, float pitch = 1f, bool oneShot = true,
            bool loop = false, float spatialBlend = 0f, Vector3? position = null, float delay = 0f, string id = null, float panStereo = 0f,
            bool ignorePause = false, float startTime = 0f)
        {
            if (clip == null || !AudioPrefs.Sound)
            {
                return;
            }

            SoundRequest r = SoundRequest.Default(clip);
            r.volume = volume;
            r.pitch = pitch;
            r.oneShot = oneShot;
            r.loop = loop;
            r.spatialBlend = spatialBlend;
            r.position = position;
            r.delay = delay;
            r.id = id;
            r.panStereo = panStereo;
            r.ignorePause = ignorePause;
            r.startTime = startTime;
            OnSFXRequested?.Invoke(r);
        }

        public static void InvokeStopSFX(string id = null)
        {
            SoundRequest r = SoundRequest.Default(null);
            r.id = id;
            OnStopSFXRequested?.Invoke(r);
        }

        public static void InvokeStopAllSFX() => OnStopAllSFXRequested?.Invoke();

        public static void InvokeMusic(AudioClip clip, float volume = 1f, float pitch = 1f, bool loop = true, float fade = 0.5f,
            bool stopPrevious = true, string id = null)
        {
            if (clip == null || !AudioPrefs.Music)
            {
                return;
            }

            MusicRequest m = MusicRequest.Default(clip);
            m.volume = volume;
            m.pitch = pitch;
            m.loop = loop;
            m.fadeDuration = fade;
            m.stopPrevious = stopPrevious;
            m.id = id;
            OnMusicRequested?.Invoke(m);
        }

        public static void InvokeStopMusic() => OnStopMusicRequested?.Invoke();

        /// <summary>Domain-reload safe (Enter Play Mode options): drop listeners from a previous play session.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnSFXRequested = null;
            OnStopSFXRequested = null;
            OnStopAllSFXRequested = null;
            OnMusicRequested = null;
            OnStopMusicRequested = null;
        }
    }
}
