using ThreadPuzzle.Boosters;
using ThreadPuzzle.Gameplay;
using ThreadPuzzle.Haptics;
using ThreadPuzzle.Levels;
using ThreadPuzzle.UI;
using UnityEngine;

namespace ThreadPuzzle.Audio
{
    /// <summary>
    /// Turns gameplay and UI events into sound (via SoundManager) and vibration (via HapticPlayer). Listens only: no
    /// gameplay logic, and the game runs the same when this component, a clip, the library or the haptic config is
    /// missing. Same role as the Sand Truck GameFeedback.
    /// </summary>
    public sealed partial class GameFeedback : MonoBehaviour
    {
        private const float NoTime = float.NegativeInfinity;
        private const float FullVolume = 1f;

        [Header("Data")]
        [Tooltip("Every gameplay sound with its volume / pitch settings.")]
        [SerializeField] private AudioLibrarySO _library;

        [Tooltip("Which vibration plays for each moment. Empty = no vibration.")]
        [SerializeField] private HapticConfig _haptics;

        [Header("Event sources")]
        [Tooltip("Raises spool picked / refused / landed / cube unravelled / spool popped / slot added.")]
        [SerializeField] private GameplayController _gameplay;

        [Tooltip("Raises level loaded (music start, music back up after a result).")]
        [SerializeField] private LevelManager _levelManager;

        [Tooltip("Settings: click on the gear, toggles, Restart and Close.")]
        [SerializeField] private SettingsController _settings;

        [Tooltip("Win screen: jingle when it pops in, click on Next.")]
        [SerializeField] private WinScreen _winScreen;

        [Tooltip("Fail screen: jingle when it pops in, click on Retry / Revive.")]
        [SerializeField] private FailScreen _failScreen;

        [Tooltip("Coins flying into the coin bar (Canvas_Currency): a coin sound + light tick for each one that lands.")]
        [SerializeField] private CoinFlyEffect _coinFly;

        private float _lastPick = NoTime;
        private float _lastLand = NoTime;
        private float _lastBlocked = NoTime;
        private float _lastUnravel = NoTime;
        private float _lastPop = NoTime;
        private float _lastReveal = NoTime;
        private float _lastBooster = NoTime;
        private float _lastClick = NoTime;
        private float _lastSlot = NoTime;
        private float _lastIce = NoTime;
        private float _lastRush = NoTime;
        private float _lastKey = NoTime;
        private float _lastCollectHaptic = NoTime;
        private float _lastCoin = NoTime;
        private bool _musicStarted;
        private readonly HapticPlayer _haptic = new();

        private void OnEnable()
        {
            if (_library == null)
            {
                Debug.LogWarning("[GameFeedback] No AudioLibrary assigned - the game runs silent.");
                return;
            }

            if (_gameplay != null)
            {
                _gameplay.SpoolPicked += HandleSpoolPicked;
                _gameplay.TapRefused += HandleTapRefused;
                _gameplay.SpoolLanded += HandleSpoolLanded;
                _gameplay.ThreadHooked += HandleThreadHooked;
                _gameplay.MysteryRevealed += HandleMysteryRevealed;
                _gameplay.BoosterUsed += HandleBoosterUsed;
                _gameplay.CubeUnravelled += HandleCubeUnravelled;
                _gameplay.PullingChanged += HandlePullingChanged;
                _gameplay.SpoolFilled += HandleSpoolFilled;
                _gameplay.SpoolPopped += HandleSpoolPopped;
                _gameplay.RackSlotAdded += HandleSlotAdded;
                _gameplay.RackSlotLanded += HandleSlotLanded;
                _gameplay.IceChipped += HandleIceChipped;
                _gameplay.IceBroken += HandleIceBroken;
                _gameplay.LevelCompleted += HandleWinConfetti; // the HUD fires its confetti at this very moment
                _gameplay.RushTicked += HandleRushTicked;
                _gameplay.RushRanOut += HandleRushOut;
                _gameplay.BombExploded += HandleBombBlast;
                _gameplay.KeySent += HandleKeySent;
                _gameplay.LockOpened += HandleLockOpened;
            }

            if (_levelManager != null)
            {
                _levelManager.LevelLoaded += HandleLevelLoaded;
            }

            if (_settings != null)
            {
                _settings.Clicked += HandleClick;
            }

            if (_winScreen != null)
            {
                _winScreen.Shown += HandleWinShown;
                _winScreen.StarPopped += HandleWinStar;
                _winScreen.ConfettiFired += HandleWinConfetti;
                _winScreen.FireworkBurst += HandleWinFirework;
                _winScreen.NextPressed += HandleClick;
            }

            if (_failScreen != null)
            {
                _failScreen.Shown += HandleFailShown;
                _failScreen.RetryPressed += HandleClick;
                _failScreen.RevivePressed += HandleClick;
            }

            if (_coinFly != null)
            {
                _coinFly.CoinArrived += HandleCoinArrived;
            }

            AudioPrefs.MusicChanged += HandleMusicSwitch;
            _haptic.Prewarm();
        }

        private void OnDisable()
        {
            if (_gameplay != null)
            {
                _gameplay.SpoolPicked -= HandleSpoolPicked;
                _gameplay.TapRefused -= HandleTapRefused;
                _gameplay.SpoolLanded -= HandleSpoolLanded;
                _gameplay.ThreadHooked -= HandleThreadHooked;
                _gameplay.MysteryRevealed -= HandleMysteryRevealed;
                _gameplay.BoosterUsed -= HandleBoosterUsed;
                _gameplay.CubeUnravelled -= HandleCubeUnravelled;
                _gameplay.PullingChanged -= HandlePullingChanged;
                _gameplay.SpoolFilled -= HandleSpoolFilled;
                _gameplay.SpoolPopped -= HandleSpoolPopped;
                _gameplay.RackSlotAdded -= HandleSlotAdded;
                _gameplay.RackSlotLanded -= HandleSlotLanded;
                _gameplay.IceChipped -= HandleIceChipped;
                _gameplay.IceBroken -= HandleIceBroken;
                _gameplay.LevelCompleted -= HandleWinConfetti;
                _gameplay.RushTicked -= HandleRushTicked;
                _gameplay.RushRanOut -= HandleRushOut;
                _gameplay.BombExploded -= HandleBombBlast;
                _gameplay.KeySent -= HandleKeySent;
                _gameplay.LockOpened -= HandleLockOpened;
            }

            if (_levelManager != null)
            {
                _levelManager.LevelLoaded -= HandleLevelLoaded;
            }

            if (_settings != null)
            {
                _settings.Clicked -= HandleClick;
            }

            if (_winScreen != null)
            {
                _winScreen.Shown -= HandleWinShown;
                _winScreen.StarPopped -= HandleWinStar;
                _winScreen.ConfettiFired -= HandleWinConfetti;
                _winScreen.FireworkBurst -= HandleWinFirework;
                _winScreen.NextPressed -= HandleClick;
            }

            if (_failScreen != null)
            {
                _failScreen.Shown -= HandleFailShown;
                _failScreen.RetryPressed -= HandleClick;
                _failScreen.RevivePressed -= HandleClick;
            }

            if (_coinFly != null)
            {
                _coinFly.CoinArrived -= HandleCoinArrived;
            }

            AudioPrefs.MusicChanged -= HandleMusicSwitch;
        }

        // ---------- Gameplay ----------

        private void HandleSpoolPicked(Spool spool)
        {
            Play(_library.SpoolPick, ref _lastPick);
            Vibrate(_haptics != null ? _haptics.SpoolPick : HapticKind.None);
        }

        private void HandleTapRefused(Spool spool)
        {
            Play(_library.TapBlocked, ref _lastBlocked);
            Vibrate(_haptics != null ? _haptics.TapBlocked : HapticKind.None);
        }

        private void HandleThreadHooked(Spool spool)
        {
            if (_haptics != null)
            {
                Vibrate(_haptics.ThreadHook);
            }
        }

        private void HandleBoosterUsed(BoosterType type)
        {
            Play(type == BoosterType.Shuffle && _library.Shuffle.HasClip ? _library.Shuffle : _library.BoosterUse, ref _lastBooster);
            Vibrate(_haptics != null ? _haptics.BoosterUse : HapticKind.None);
        }

        private void HandleMysteryRevealed(Spool spool)
        {
            Play(_library.MysteryReveal, ref _lastReveal);
            Vibrate(_haptics != null ? _haptics.MysteryReveal : HapticKind.None);
        }

        private void HandleSpoolLanded(Spool spool)
        {
            Play(_library.SpoolLand, ref _lastLand);
            Vibrate(_haptics != null ? _haptics.SpoolLand : HapticKind.None);
        }

        private void HandleCubeUnravelled(Spool spool)
        {
            if (!HasPullLoop)
            {
                Play(_library.CubeUnravel, ref _lastUnravel); // the pulling loop replaces the per-cube tick
            }

            if (_haptics == null)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now - _lastCollectHaptic >= _haptics.CollectInterval)
            {
                _lastCollectHaptic = now;
                Vibrate(_haptics.CubeCollect);
            }
        }

        private void HandleSpoolPopped(Spool spool)
        {
            Play(_library.SpoolPop, ref _lastPop);
            Vibrate(_haptics != null ? _haptics.SpoolPop : HapticKind.None);
        }

        /// <summary>The sound starts with the socket's fall (its landing and chime are timed inside the clip).</summary>
        private void HandleSlotAdded() => Play(_library.SlotAdded, ref _lastSlot, true);

        private void HandleSlotLanded() => Vibrate(_haptics != null ? _haptics.SlotAdded : HapticKind.None);

        private void HandleRushTicked(Spool spool) => Play(_library.RushTick, ref _lastRush);

        /// <summary>A won coin landed in the coin bar: a coin "ching" and a light tick (the collect tick's spacing keeps it calm).</summary>
        private void HandleCoinArrived(bool first)
        {
            Play(_library.Coin, ref _lastCoin, true);
            float now = Time.unscaledTime;
            if (_haptics != null && now - _lastCollectHaptic >= _haptics.CollectInterval)
            {
                _lastCollectHaptic = now;
                Vibrate(_haptics.CubeCollect);
            }
        }

        private void HandleBombBlast()
        {
            Play(_library.BombBlast, ref _lastRush, true);
            Vibrate(_haptics != null ? _haptics.IceBreak : HapticKind.None); // the same heavy thud as ice breaking
        }

        private void HandleRushOut()
        {
            Play(_library.RushOut, ref _lastRush, true);
            Vibrate(_haptics != null ? _haptics.RushOut : HapticKind.None);
        }

        private void HandleKeySent(Spool spool) => Play(_library.KeySent, ref _lastKey);

        private void HandleLockOpened(Spool spool)
        {
            Play(_library.LockOpen, ref _lastKey);
            Vibrate(_haptics != null ? _haptics.LockOpen : HapticKind.None);
        }

        private void HandleIceChipped(Spool spool)
        {
            Play(_library.IceChip, ref _lastIce);
            Vibrate(_haptics != null ? _haptics.IceChip : HapticKind.None);
        }

        private void HandleIceBroken(Spool spool)
        {
            Play(_library.IceBreak, ref _lastIce);
            Vibrate(_haptics != null ? _haptics.IceBreak : HapticKind.None);
        }

        // ---------- Level / result ----------

        private void HandleLevelLoaded(int level)
        {
            if (!_musicStarted)
            {
                StartMusic(true);
                return;
            }

            SetMusicVolume(_library.MusicVolume);
        }

        private void HandleWinShown()
        {
            DuckMusic();
            float last = NoTime;
            Play(_library.Win, ref last, true);
            Vibrate(_haptics != null ? _haptics.Win : HapticKind.None);
        }

        /// <summary>Stars ring a rising chord: the library's clips in order.</summary>
        private void HandleWinStar(int index)
        {
            AudioLibrarySO.SoundDef sound = _library.WinStar;
            if (sound != null && sound.HasClip)
            {
                SoundManager.InvokeSFX(sound.ClipAt(index), sound.volume * FullVolume, sound.pitch, ignorePause: true);
            }

            Vibrate(_haptics != null ? _haptics.WinStar : HapticKind.None);
        }

        private void HandleWinConfetti()
        {
            float last = NoTime;
            Play(_library.WinConfetti, ref last, true);
            Vibrate(_haptics != null ? _haptics.WinConfetti : HapticKind.None);
        }

        private void HandleWinFirework(int index)
        {
            float last = NoTime;
            Play(_library.WinFirework, ref last, true);
        }

        private void HandleFailShown()
        {
            DuckMusic();
            float last = NoTime;
            Play(_library.Fail, ref last, true);
            Vibrate(_haptics != null ? _haptics.Fail : HapticKind.None);
        }

        private void HandleClick()
        {
            Play(_library.UIClick, ref _lastClick, true);
            Vibrate(_haptics != null ? _haptics.UIClick : HapticKind.None);
        }

        // ---------- Music ----------

        private void StartMusic(bool restart)
        {
            if (_library.Music == null)
            {
                return;
            }

            _musicStarted = true;
            SoundManager.InvokeMusic(_library.Music, _library.MusicVolume, 1f, true, _library.MusicFade, restart);
        }

        private void DuckMusic() => SetMusicVolume(_library.MusicVolume * _library.ResultMusicDuck);

        private void SetMusicVolume(float volume)
        {
            if (_library.Music != null && _musicStarted)
            {
                SoundManager.InvokeMusic(_library.Music, volume, 1f, true, _library.MusicFade, false);
            }
        }

        private void HandleMusicSwitch(bool on)
        {
            if (on)
            {
                StartMusic(true);
            }
        }

        // ---------- Helpers ----------

        private void Vibrate(HapticKind kind) => _haptic.Play(kind);

        /// <summary>Plays one sound with its library settings; respects its spam guard (Min Interval).</summary>
        private static void Play(AudioLibrarySO.SoundDef sound, ref float lastTime, bool ignorePause = false)
        {
            if (sound == null || !sound.HasClip)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now - lastTime < sound.minInterval)
            {
                return;
            }

            lastTime = now;
            SoundManager.InvokeSFX(sound.PickClip(), sound.volume * FullVolume, sound.RandomPitch(), ignorePause: ignorePause);
        }
    }
}
