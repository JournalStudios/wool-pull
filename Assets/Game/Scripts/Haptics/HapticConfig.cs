using UnityEngine;

namespace ThreadPuzzle.Haptics
{
    /// <summary>Haptic styles the game can ask for. Kept separate from the vibration backend so game data never depends on it.</summary>
    public enum HapticKind
    {
        None,
        Selection,
        Success,
        Warning,
        Failure,
        Light,
        Medium,
        Heavy,
        Rigid,
        Soft
    }

    /// <summary>Which vibration plays for each gameplay moment (same layout as the Sand Truck HapticConfig). GameFeedback reads it.</summary>
    [CreateAssetMenu(menuName = "Thread Puzzle/Haptic Config", fileName = "HapticConfig")]
    public sealed class HapticConfig : ScriptableObject
    {
        [Header("Spools")]
        [Tooltip("A front spool is tapped and jumps to the rack. None = no vibration.")]
        [SerializeField] private HapticKind _spoolPick = HapticKind.Light;

        [Tooltip("A tap was refused because the rack is full.")]
        [SerializeField] private HapticKind _tapBlocked = HapticKind.Rigid;

        [Tooltip("A spool drops into its rack socket.")]
        [SerializeField] private HapticKind _spoolLand = HapticKind.None;

        [Tooltip("A spool's thread shoots down from the figure and hooks onto it (start of pulling).")]
        [SerializeField] private HapticKind _threadHook = HapticKind.Light;

        [Tooltip("A mystery spool's '?' cover flies off (it reached the front of its column).")]
        [SerializeField] private HapticKind _mysteryReveal = HapticKind.Light;

        [Tooltip("A power-up (Pick / Shuffle / +1 Slot) is used.")]
        [SerializeField] private HapticKind _boosterUse = HapticKind.Medium;

        [Tooltip("A full spool pops in its socket.")]
        [SerializeField] private HapticKind _spoolPop = HapticKind.Medium;

        [Header("Collect")]
        [Tooltip("Light tick while cubes are being collected (pulled onto spools), so the pull is felt the whole time, not only when a spool is full. Light = 50 ms at 100/255 on Android; Selection (20 ms at 80) is too weak for most phone motors to be felt. None = no collect vibration.")]
        [SerializeField] private HapticKind _cubeCollect = HapticKind.Selection;

        [Tooltip("Minimum real seconds between two collect ticks (0.08 = at most ~12 per second, even with several spools pulling). Higher = calmer, lower = buzzier.")]
        [SerializeField, Min(0.03f)] private float _collectInterval = 0.08f;

        [Header("Result")]
        [Tooltip("Win screen pops in.")]
        [SerializeField] private HapticKind _win = HapticKind.Success;

        [Tooltip("Each win-screen star as it lands.")]
        [SerializeField] private HapticKind _winStar = HapticKind.Light;

        [Tooltip("The win screen's confetti cannons fire.")]
        [SerializeField] private HapticKind _winConfetti = HapticKind.Medium;

        [Tooltip("Fail screen pops in.")]
        [SerializeField] private HapticKind _fail = HapticKind.Failure;

        [Header("UI")]
        [Tooltip("Button press (Next, Retry, Restart, Settings).")]
        [SerializeField] private HapticKind _uiClick = HapticKind.Selection;

        [Tooltip("A Rush spool's clock hit 0.")]
        [SerializeField] private HapticKind _rushOut = HapticKind.Warning;

        [Tooltip("A padlock snaps open.")]
        [SerializeField] private HapticKind _lockOpen = HapticKind.Medium;

        [Tooltip("A frozen spool's number drops (chips fly off the ice).")]
        [SerializeField] private HapticKind _iceChip = HapticKind.Light;

        [Tooltip("A frozen spool's ice bursts.")]
        [SerializeField] private HapticKind _iceBreak = HapticKind.Medium;

        [Tooltip("The new socket of an added rack slot lands (power-up / revive / cheat).")]
        [SerializeField] private HapticKind _slotAdded = HapticKind.Success;

        public HapticKind SpoolPick => _spoolPick;
        public HapticKind TapBlocked => _tapBlocked;
        public HapticKind SpoolLand => _spoolLand;
        public HapticKind ThreadHook => _threadHook;
        public HapticKind MysteryReveal => _mysteryReveal;
        public HapticKind BoosterUse => _boosterUse;
        public HapticKind SpoolPop => _spoolPop;
        public HapticKind CubeCollect => _cubeCollect;
        public float CollectInterval => _collectInterval;
        public HapticKind Win => _win;
        public HapticKind Fail => _fail;
        public HapticKind WinStar => _winStar;
        public HapticKind WinConfetti => _winConfetti;
        public HapticKind UIClick => _uiClick;
        public HapticKind SlotAdded => _slotAdded;
        public HapticKind IceChip => _iceChip;
        public HapticKind RushOut => _rushOut;
        public HapticKind LockOpen => _lockOpen;
        public HapticKind IceBreak => _iceBreak;
    }
}
