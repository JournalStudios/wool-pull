using System;
using UnityEngine;

namespace ThreadPuzzle.Audio
{
    /// <summary>
    /// Every sound the game uses, with its mix settings (volume, pitch, pitch variance, spam guard). Designers tune this
    /// asset; GameFeedback plays from it through SoundManager. A sound with several clips picks one at random per play.
    /// Same layout as the Sand Truck audio library.
    /// </summary>
    [CreateAssetMenu(menuName = "Thread Puzzle/Audio Library", fileName = "AudioLibrary")]
    public class AudioLibrarySO : ScriptableObject
    {
        [Serializable]
        public class SoundDef
        {
            [Tooltip("One or more clips; one is picked at random each time (variation for sounds that repeat a lot).")]
            public AudioClip[] clips;

            [Range(0f, 1f), Tooltip("Mix volume of this sound (relative to the SFX/master volume).")]
            public float volume = 1f;

            [Range(0.25f, 3f), Tooltip("Base pitch. 1 = as recorded; higher = brighter/shorter.")]
            public float pitch = 1f;

            [Range(0f, 0.5f), Tooltip("Random pitch spread added per play (±), so repeated plays never sound identical. 0 = fixed pitch.")]
            public float pitchVariance;

            [Min(0f), Tooltip("Minimum seconds between two plays of this sound (spam guard for rapid events). 0 = no limit.")]
            public float minInterval;

            public bool HasClip => clips != null && clips.Length > 0 && clips[0] != null;

            /// <summary>The clip for a step of a run (star 1, 2, 3...): they play in order, the last one repeats.</summary>
            public AudioClip ClipAt(int step) => HasClip ? clips[Mathf.Clamp(step, 0, clips.Length - 1)] : null;

            public AudioClip PickClip()
            {
                if (clips == null || clips.Length == 0)
                {
                    return null;
                }

                return clips.Length == 1 ? clips[0] : clips[UnityEngine.Random.Range(0, clips.Length)];
            }

            public float RandomPitch() => pitchVariance > 0f ? pitch + UnityEngine.Random.Range(-pitchVariance, pitchVariance) : pitch;
        }

        [Header("Music")]
        [SerializeField, Tooltip("Looping gameplay music (optional). Starts with the first level. Empty = no music.")]
        private AudioClip _music;

        [SerializeField, Range(0f, 1f), Tooltip("Music volume. Keep well under the SFX so the pops read clearly on phone speakers.")]
        private float _musicVolume = 0.4f;

        [SerializeField, Min(0f), Tooltip("Fade-in seconds when the music starts.")]
        private float _musicFade = 1.5f;

        [Header("Spools")]
        [SerializeField, Tooltip("A front spool is tapped and jumps toward the rack.")]
        private SoundDef _spoolPick = new();

        [SerializeField, Tooltip("A spool drops into its rack socket.")]
        private SoundDef _spoolLand = new();

        [SerializeField, Tooltip("A tap was refused because the rack is full (plays with the spool shake).")]
        private SoundDef _tapBlocked = new();

        [SerializeField, Tooltip("One cube's yarn winds onto a spool (~15 per second per spool): keep it quiet, use pitch variance and Min Interval.")]
        private SoundDef _cubeUnravel = new();

        [SerializeField, Tooltip("Loops while any spool pulls wool (developer's 'Pulling Wool', 2026-12-18). It fades away a moment after the last pull ends and pauses with the game. Set = the per-cube Cube Unravel sound is not played any more.")]
        private SoundDef _pullLoop = new();

        [SerializeField, Tooltip("A spool's LAST cube arrives - the spool is full, a moment before it pops (developer's 'Pulling wool at last one').")]
        private SoundDef _spoolFull = new();

        [SerializeField, Tooltip("A full spool pops in its socket (plays with the ring burst).")]
        private SoundDef _spoolPop = new();

        [SerializeField, Tooltip("A mystery spool's '?' cloth flies off as it moves to the front of its column.")]
        private SoundDef _mysteryReveal = new();

        [SerializeField, Tooltip("A frozen spool's number drops: chips fly off the ice (glassy tick).")]
        private SoundDef _iceChip = new();

        [SerializeField, Tooltip("A frozen spool's ice bursts (shatter).")]
        private SoundDef _iceBreak = new();

        [SerializeField, Tooltip("A Rush spool's clock loses a move (tick).")]
        private SoundDef _rushTick = new();

        [SerializeField, Tooltip("A Rush spool's clock hit 0 (alarm) - the level fails a moment later.")]
        private SoundDef _rushOut = new();

        [Tooltip("A bomb spool goes off (a moment after its number hit 0).")]
        [SerializeField]
        private SoundDef _bombBlast = new();

        [SerializeField, Tooltip("A key leaves its spool and flies to a padlock.")]
        private SoundDef _keySent = new();

        [SerializeField, Tooltip("The key turned: a padlock snaps open.")]
        private SoundDef _lockOpen = new();

        [SerializeField, Tooltip("The Shuffle power-up deals the tray again (overrides Booster Use for Shuffle; empty = Booster Use).")]
        private SoundDef _shuffle = new();

        [SerializeField, Tooltip("A power-up (Pick / Shuffle / +1 Slot) is used.")]
        private SoundDef _boosterUse = new();

        [Header("Result")]
        [SerializeField, Tooltip("Level complete jingle (plays when the Win screen pops in).")]
        private SoundDef _win = new();

        [SerializeField, Tooltip("Level failed jingle (plays when the Fail screen pops in).")]
        private SoundDef _fail = new();

        [SerializeField, Tooltip("A win-screen star lands. Clips play IN ORDER, one per star (rising notes), not at random.")]
        private SoundDef _winStar = new();

        [SerializeField, Tooltip("A won coin lands in the coin bar (plays for every coin; keep Min Interval small and a little pitch variance).")]
        private SoundDef _coin = new();

        [SerializeField, Tooltip("The win screen's confetti cannons fire (party pop).")]
        private SoundDef _winConfetti = new();

        [SerializeField, Tooltip("A win-screen firework bursts (soft boom + crackle).")]
        private SoundDef _winFirework = new();

        [SerializeField, Range(0f, 1f), Tooltip("Music volume while a result jingle plays (ducking). 1 = no ducking.")]
        private float _resultMusicDuck = 0.3f;

        [Header("UI (play even while the game is paused)")]
        [SerializeField, Tooltip("Button press (Next, Retry, Restart, Revive).")]
        private SoundDef _uiClick = new();

        [SerializeField, Tooltip("An extra rack slot was added (revive or cheat).")]
        private SoundDef _slotAdded = new();

        public AudioClip Music => _music;
        public float MusicVolume => _musicVolume;
        public float MusicFade => _musicFade;
        public SoundDef SpoolPick => _spoolPick;
        public SoundDef SpoolLand => _spoolLand;
        public SoundDef TapBlocked => _tapBlocked;
        public SoundDef CubeUnravel => _cubeUnravel;
        public SoundDef PullLoop => _pullLoop;
        public SoundDef SpoolFull => _spoolFull;
        public SoundDef SpoolPop => _spoolPop;
        public SoundDef MysteryReveal => _mysteryReveal;
        public SoundDef BoosterUse => _boosterUse;
        public SoundDef RushTick => _rushTick;
        public SoundDef RushOut => _rushOut;
        public SoundDef BombBlast => _bombBlast;
        public SoundDef KeySent => _keySent;
        public SoundDef LockOpen => _lockOpen;
        public SoundDef Shuffle => _shuffle;
        public SoundDef IceChip => _iceChip;
        public SoundDef IceBreak => _iceBreak;
        public SoundDef Win => _win;
        public SoundDef Fail => _fail;
        public SoundDef WinStar => _winStar;
        public SoundDef WinConfetti => _winConfetti;
        public SoundDef Coin => _coin;
        public SoundDef WinFirework => _winFirework;
        public float ResultMusicDuck => _resultMusicDuck;
        public SoundDef UIClick => _uiClick;
        public SoundDef SlotAdded => _slotAdded;
    }
}
