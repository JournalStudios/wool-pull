using System;
using UnityEngine;

namespace ThreadPuzzle.Audio
{
    /// <summary>
    /// Sound / Music / Vibration on-off switches (saved). Cached in memory so hot paths (every SFX request) never hit PlayerPrefs;
    /// setters only write when the value changes. Same keys and behaviour as the Sand Truck PrefManager audio switches.
    /// </summary>
    public static class AudioPrefs
    {
        private const string SoundKey = "pref_sound";
        private const string MusicKey = "pref_music";
        private const string VibrationKey = "pref_vibration";
        private const int On = 1;
        private const int Off = 0;

        private static bool _loaded;
        private static bool _sound;
        private static bool _music;
        private static bool _vibration;

        public static event Action<bool> SoundChanged;
        public static event Action<bool> MusicChanged;
        public static event Action<bool> VibrationChanged;

        /// <summary>Sound effects on/off. Default ON.</summary>
        public static bool Sound
        {
            get
            {
                Load();
                return _sound;
            }
            set
            {
                Load();
                if (_sound == value)
                {
                    return;
                }

                _sound = value;
                PlayerPrefs.SetInt(SoundKey, value ? On : Off);
                SoundChanged?.Invoke(value);
            }
        }

        /// <summary>Music on/off. Default ON.</summary>
        public static bool Music
        {
            get
            {
                Load();
                return _music;
            }
            set
            {
                Load();
                if (_music == value)
                {
                    return;
                }

                _music = value;
                PlayerPrefs.SetInt(MusicKey, value ? On : Off);
                MusicChanged?.Invoke(value);
            }
        }

        /// <summary>Vibration (haptics) on/off. Default ON.</summary>
        public static bool Vibration
        {
            get
            {
                Load();
                return _vibration;
            }
            set
            {
                Load();
                if (_vibration == value)
                {
                    return;
                }

                _vibration = value;
                PlayerPrefs.SetInt(VibrationKey, value ? On : Off);
                VibrationChanged?.Invoke(value);
            }
        }

        private static void Load()
        {
            if (_loaded)
            {
                return;
            }

            _loaded = true;
            _sound = PlayerPrefs.GetInt(SoundKey, On) == On;
            _music = PlayerPrefs.GetInt(MusicKey, On) == On;
            _vibration = PlayerPrefs.GetInt(VibrationKey, On) == On;
        }

        /// <summary>Domain-reload safe (Enter Play Mode options): forget the cache and listeners.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _loaded = false;
            SoundChanged = null;
            MusicChanged = null;
            VibrationChanged = null;
        }
    }
}
