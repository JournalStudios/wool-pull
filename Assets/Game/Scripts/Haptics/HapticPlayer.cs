using System;
using Solo.MOST_IN_ONE;
using ThreadPuzzle.Audio;
using UnityEngine;

namespace ThreadPuzzle.Haptics
{
    /// <summary>
    /// The ONLY place that talks to the haptic SDK (MOST Haptic Feedback, same as Sand Truck). Game code only asks for
    /// a HapticKind. The player's switch is AudioPrefs.Vibration; it is mirrored into the SDK's own toggle. Every SDK
    /// call is guarded so a broken plugin can never crash the game. Editor = no vibration (the SDK does nothing there).
    /// </summary>
    public sealed class HapticPlayer
    {
        private bool _failed;

        /// <summary>Player's vibration setting (saved). Default ON.</summary>
        public bool Enabled
        {
            get => AudioPrefs.Vibration;
            set
            {
                AudioPrefs.Vibration = value;
                SyncSdkToggle();
            }
        }

        /// <summary>Starts the SDK early (gets the Android vibrator / iOS engine) so the first tap does not hitch.</summary>
        public void Prewarm()
        {
            SyncSdkToggle();
            try
            {
                MOST_HapticFeedback.Prewarm();
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        public void Play(HapticKind kind)
        {
            if (kind == HapticKind.None || _failed || !AudioPrefs.Vibration)
            {
                return;
            }

            try
            {
                MOST_HapticFeedback.Generate(ToSdk(kind));
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void SyncSdkToggle()
        {
            try
            {
                if (MOST_HapticFeedback.HapticsEnabled != AudioPrefs.Vibration)
                {
                    MOST_HapticFeedback.HapticsEnabled = AudioPrefs.Vibration;
                }
            }
            catch (Exception e)
            {
                Fail(e);
            }
        }

        private void Fail(Exception e)
        {
            // One warning, then stay quiet: a broken plugin should not spam the log every tap.
            if (!_failed)
            {
                Debug.LogWarning("[HapticPlayer] Haptics disabled, the SDK failed: " + e.Message);
            }

            _failed = true;
        }

        private static MOST_HapticFeedback.HapticTypes ToSdk(HapticKind kind) => kind switch
        {
            HapticKind.Selection => MOST_HapticFeedback.HapticTypes.Selection,
            HapticKind.Success => MOST_HapticFeedback.HapticTypes.Success,
            HapticKind.Warning => MOST_HapticFeedback.HapticTypes.Warning,
            HapticKind.Failure => MOST_HapticFeedback.HapticTypes.Failure,
            HapticKind.Medium => MOST_HapticFeedback.HapticTypes.MediumImpact,
            HapticKind.Heavy => MOST_HapticFeedback.HapticTypes.HeavyImpact,
            HapticKind.Rigid => MOST_HapticFeedback.HapticTypes.RigidImpact,
            HapticKind.Soft => MOST_HapticFeedback.HapticTypes.SoftImpact,
            _ => MOST_HapticFeedback.HapticTypes.LightImpact
        };
    }
}
