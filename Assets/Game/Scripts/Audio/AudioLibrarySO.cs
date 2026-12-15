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

        [SerializeField, Tooltip("A full spool pops in its socket (plays with the ring burst).")]
        private SoundDef _spoolPop = new();

        [SerializeField, Tooltip("A mystery spool's '?' cover flies off when it reaches the front of its column.")]
        private SoundDef _mysteryReveal = new();

        [SerializeField, Tooltip("A power-up (+1 Slot / Undo / Shuffle) is used.")]
        private SoundDef _boosterUse = new();

        [Header("Result")]
        [SerializeField, Tooltip("Level complete jingle (plays when the Win screen pops in).")]
        private SoundDef _win = new();

        [SerializeField, Tooltip("Level failed jingle (plays when the Fail screen pops in).")]
        private SoundDef _fail = new();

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
        public SoundDef SpoolPop => _spoolPop;
        public SoundDef MysteryReveal => _mysteryReveal;
        public SoundDef BoosterUse => _boosterUse;
        public SoundDef Win => _win;
        public SoundDef Fail => _fail;
        public float ResultMusicDuck => _resultMusicDuck;
        public SoundDef UIClick => _uiClick;
        public SoundDef SlotAdded => _slotAdded;
    }
}
