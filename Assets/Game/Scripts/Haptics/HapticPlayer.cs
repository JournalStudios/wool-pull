using System;
using ThreadPuzzle.Audio;
using UnityEngine;

namespace ThreadPuzzle.Haptics
{
    /// <summary>
    /// The ONLY place game code asks for a vibration (same role as the Sand Truck HapticPlayer). Respects the player's
    /// Vibration setting; every native call is guarded so a broken vibrator can never crash the game.
    /// Android: native Vibrator (VibrationEffect, prebuilt once - each play is one JNI call, no allocation).
    /// Editor / other platforms: does nothing.
    /// </summary>
    public sealed class HapticPlayer
    {
        /// <summary>Player's vibration setting (saved). Default ON.</summary>
        public bool Enabled
        {
            get => AudioPrefs.Vibration;
            set => AudioPrefs.Vibration = value;
        }

        /// <summary>Builds the native vibration effects early so the first tap does not hitch.</summary>
        public void Prewarm() => AndroidVibrator.Init();

        public void Play(HapticKind kind)
        {
            if (kind == HapticKind.None || !AudioPrefs.Vibration)
            {
                return;
            }

            AndroidVibrator.Play(kind);
        }
    }

    /// <summary>Thin, allocation-free wrapper over android.os.Vibrator. One shared instance of the native objects.</summary>
    internal static class AndroidVibrator
    {
        private const int KindCount = 10;

#if UNITY_ANDROID && !UNITY_EDITOR
        private const int MinSdkForEffects = 26;
        private const int DefaultAmplitude = -1;
        private const int NoRepeat = -1;

        private static bool _initDone;
        private static bool _failed;
        private static IntPtr _vibrator;
        private static IntPtr _vibrateMethod;
        private static AndroidJavaObject _vibratorObject;
        private static readonly AndroidJavaObject[] Effects = new AndroidJavaObject[KindCount];
        private static readonly jvalue[][] Args = new jvalue[KindCount][];
#endif

        // Never true: only here so the Android build adds the VIBRATE permission (Unity adds it when Handheld.Vibrate is referenced).
        private static readonly bool AddVibratePermission = false;

        public static void Init()
        {
            if (AddVibratePermission)
            {
                Handheld.Vibrate();
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (_initDone)
            {
                return;
            }

            _initDone = true;
            try
            {
                using AndroidJavaClass player = new("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                _vibratorObject = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (_vibratorObject == null || !_vibratorObject.Call<bool>("hasVibrator"))
                {
                    _failed = true;
                    return;
                }

                int sdk;
                using (AndroidJavaClass version = new("android.os.Build$VERSION"))
                {
                    sdk = version.GetStatic<int>("SDK_INT");
                }

                _vibrator = _vibratorObject.GetRawObject();
                if (sdk >= MinSdkForEffects)
                {
                    BuildEffects(_vibratorObject.Call<bool>("hasAmplitudeControl"));
                }
                else
                {
                    BuildLegacy();
                }
            }
            catch (Exception e)
            {
                _failed = true;
                Debug.LogWarning("[HapticPlayer] Vibration not available: " + e.Message);
            }
#endif
        }

        public static void Play(HapticKind kind)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Init();
            int index = (int)kind;
            if (_failed || index <= 0 || index >= KindCount || Args[index] == null)
            {
                return;
            }

            try
            {
                AndroidJNI.CallVoidMethod(_vibrator, _vibrateMethod, Args[index]);
            }
            catch (Exception e)
            {
                _failed = true;
                Debug.LogWarning("[HapticPlayer] Haptics disabled for this session: " + e.Message);
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>Android 8+: one VibrationEffect per kind (strength when the motor supports it, else length only).</summary>
        private static void BuildEffects(bool amplitude)
        {
            using AndroidJavaClass effect = new("android.os.VibrationEffect");
            OneShot(effect, HapticKind.Selection, amplitude ? 10 : 6, 60, amplitude);
            OneShot(effect, HapticKind.Light, 14, 100, amplitude);
            OneShot(effect, HapticKind.Medium, 22, 160, amplitude);
            OneShot(effect, HapticKind.Heavy, 35, 230, amplitude);
            OneShot(effect, HapticKind.Rigid, 12, 210, amplitude);
            OneShot(effect, HapticKind.Soft, 25, 80, amplitude);
            Wave(effect, HapticKind.Success, new long[] { 0, 18, 70, 30 }, new[] { 0, 130, 0, 210 }, amplitude);
            Wave(effect, HapticKind.Warning, new long[] { 0, 28, 80, 28 }, new[] { 0, 180, 0, 180 }, amplitude);
            Wave(effect, HapticKind.Failure, new long[] { 0, 40, 70, 40, 70, 60 }, new[] { 0, 210, 0, 170, 0, 130 }, amplitude);

            IntPtr vibratorClass = AndroidJNI.GetObjectClass(_vibrator);
            _vibrateMethod = AndroidJNI.GetMethodID(vibratorClass, "vibrate", "(Landroid/os/VibrationEffect;)V");
            AndroidJNI.DeleteLocalRef(vibratorClass);
            for (int i = 0; i < KindCount; i++)
            {
                if (Effects[i] != null)
                {
                    Args[i] = new[] { new jvalue { l = Effects[i].GetRawObject() } };
                }
            }
        }

        private static void OneShot(AndroidJavaClass effect, HapticKind kind, long ms, int strength, bool amplitude)
        {
            Effects[(int)kind] = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude ? strength : DefaultAmplitude);
        }

        private static void Wave(AndroidJavaClass effect, HapticKind kind, long[] timings, int[] strengths, bool amplitude)
        {
            Effects[(int)kind] = amplitude
                ? effect.CallStatic<AndroidJavaObject>("createWaveform", timings, strengths, NoRepeat)
                : effect.CallStatic<AndroidJavaObject>("createWaveform", timings, NoRepeat);
        }

        /// <summary>Android 7 and older: vibrate(long ms) - length only.</summary>
        private static void BuildLegacy()
        {
            IntPtr vibratorClass = AndroidJNI.GetObjectClass(_vibrator);
            _vibrateMethod = AndroidJNI.GetMethodID(vibratorClass, "vibrate", "(J)V");
            AndroidJNI.DeleteLocalRef(vibratorClass);
            Legacy(HapticKind.Selection, 6);
            Legacy(HapticKind.Light, 12);
            Legacy(HapticKind.Medium, 20);
            Legacy(HapticKind.Heavy, 35);
            Legacy(HapticKind.Rigid, 12);
            Legacy(HapticKind.Soft, 18);
            Legacy(HapticKind.Success, 30);
            Legacy(HapticKind.Warning, 40);
            Legacy(HapticKind.Failure, 60);
        }

        private static void Legacy(HapticKind kind, long ms) => Args[(int)kind] = new[] { new jvalue { j = ms } };
#endif
    }
}
