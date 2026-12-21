using UnityEngine;

namespace ThreadPuzzle.Core
{
    /// <summary>Global gameplay rules and feel values. One asset shared by every level.</summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Thread Puzzle/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Rules")]
        [Tooltip("Rack slots used when a level does not override it. More slots = easier level.")]
        [SerializeField, Min(1)] private int _defaultRackSlots = 5;

        [Header("Spool Motion")]
        [Tooltip("Seconds a tapped spool takes to fly from the tray into its rack slot.")]
        [SerializeField, Min(0.01f)] private float _spoolToSlotDuration = 0.35f;

        [Tooltip("Seconds the spools behind a picked one take to slide forward in their column.")]
        [SerializeField, Min(0.01f)] private float _trayShiftDuration = 0.2f;

        [Tooltip("Seconds after the front spool is taken until the next mystery spool's cloth flies off. 0 = at once, while it slides forward.")]
        [SerializeField, Min(0f)] private float _mysteryRevealDelay = 0.03f;

        [Tooltip("Seconds a full spool (badge at 0) waits in its socket before it pops.")]
        [SerializeField, Min(0f)] private float _spoolPopDelay = 0.1f;

        [Tooltip("Seconds a full spool takes to swell before it bursts (gone at once, dots fly). The slot frees at the burst.")]
        [SerializeField, Min(0.01f)] private float _spoolPopDuration = 0.2f;

        [Tooltip("Arc height (metres) of the jump from tray to rack slot.")]
        [SerializeField, Min(0f)] private float _spoolJumpPower = 0.6f;

        [Header("Figure")]
        [Tooltip("Distance between neighbouring cubes, as a share of the cube size (1 = they just touch). The cube's rounded edges leave a V slot between neighbours that runs right through the figure, so a seam facing the camera showed the background (developer, 2026-12-18). A little less brings them closer and closes it; the cube's shape and size stay as they are. Smaller = cubes press into each other more and the figure gets a little smaller.")]
        [SerializeField, Range(0.75f, 1f)] private float _cubeSpacing = 1f;

        [Header("Yarn Pull")]
        [Tooltip("Seconds one cube takes to unravel. A spool pulls one cube at a time, so 0.1 = 10 cubes per second (reference speed). Smaller = faster.")]
        [SerializeField, Min(0.01f)] private float _pullDuration = 0.1f;

        [Header("Figure Facing")]
        [Tooltip("Quick pre-check before the line-of-sight test: an open side must turn toward the camera at least this much (dot product, 0 = side-on, 1 = straight at camera). Keep it low: even a little visible counts.")]
        [SerializeField, Range(-1f, 1f)] private float _visibleFacingDot = 0.05f;

        [Tooltip("Seconds between checks for newly facing cubes while racked spools are waiting (the figure keeps turning).")]
        [SerializeField, Min(0.02f)] private float _visibilityScanInterval = 0.1f;

        [Header("Auto Rotate")]
        [Tooltip("Degrees per second the figure turns on its own around the world up axis. 0 = off.")]
        [SerializeField] private float _autoRotateSpeed = 18f;

        [Tooltip("Seconds after the player lets go of a drag before auto-rotate resumes.")]
        [SerializeField, Min(0f)] private float _autoRotateResumeDelay = 1.5f;

        [Tooltip("OFF (like the reference): once the figure has turned to show a pulled / wanted cube, it stays still when nothing is pulled - auto-rotate only runs before the first pull of a level. ON: auto-rotate comes back (after Auto Rotate Resume Delay) whenever pulling stops.")]
        [SerializeField] private bool _autoRotateAfterPull;

        [Header("Pull Lean")]
        [Tooltip("Top speed (degrees per second) the figure turns so the cubes being pulled come round to the front (see Pull Lean Spool Bias), as if the thread tugs the whole figure round. Auto-rotate waits while it leans and comes back (after Auto Rotate Resume Delay) once nothing is pulled. 0 = off.")]
        [SerializeField, Min(0f)] private float _pullLeanSpeed = 60f;

        [Tooltip("Seconds the figure takes to speed up / slow down its lean (smooths starts, stops and changes of direction when many spools pull at once). Bigger = softer and floatier, 0 = instant (jerky).")]
        [SerializeField, Min(0f)] private float _pullLeanSmoothing = 0.35f;

        [Tooltip("Where the pulled cubes are turned to. 0 = straight at the camera (the unravelling part comes to the front, like the reference), 1 = toward their spools (down). In between = in front, a bit lower.")]
        [SerializeField, Range(0f, 1f)] private float _pullLeanSpoolBias = 0.2f;

        [Header("Safety")]
        [Tooltip("Seconds racked spools may wait while their colour's exposed cubes can't be seen (deep pits in 3D shapes); after that the nearest exposed cube is pulled anyway so the level never hangs.")]
        [SerializeField, Min(0.1f)] private float _forcePullDelay = 2.5f;

        [Header("Power-ups")]
        [Tooltip("Most rack slots (the +1 Slot power-up, the fail-screen revive and the cheat stop here; then the revive becomes MAKE ROOM). 7 since 2026-12-18 (developer: two slot revives before +2 SPACE); 7 only fits the screen with Tight Rack Spacing below.")]
        [SerializeField, Min(1)] private int _maxBoosterRackSlots = 6;

        [Tooltip("From this many rack slots on, the slots stand Tight Rack Spacing apart instead of the level's spacing (0.8), so 7 sockets fit even narrow 20:9 / 21:9 phones.")]
        [SerializeField, Min(1)] private int _tightRackSlots = 7;

        [Tooltip("Metres between rack slot centres once the rack has Tight Rack Slots or more (the sockets and spools slide closer with the new slot).")]
        [SerializeField, Min(0.1f)] private float _tightRackSpacing = 0.72f;

        [Tooltip("Seconds the Shuffle power-up takes (every tray spool hops to its new place).")]
        [SerializeField, Min(0.05f)] private float _shuffleDuration = 0.45f;

        [Tooltip("Hop height (metres) of spools during Shuffle.")]
        [SerializeField, Min(0f)] private float _boosterJumpPower = 0.6f;

        [Header("Pick Power-up")]
        [Tooltip("Seconds a picked spool takes to fly from the tray to the rack.")]
        [SerializeField, Min(0.05f)] private float _pickFlyDuration = 0.55f;

        [Tooltip("How far (metres) the flight swings up (Y) and toward the camera (negative Z), so the spool passes in front of the others.")]
        [SerializeField] private Vector3 _pickFlyArc = new(0f, 0.7f, -1.4f);

        [Tooltip("Metres above the front tray row where the 'Tap any spool' bubble points.")]
        [SerializeField, Min(0f)] private float _pickHintLift = 0.42f;

        [Header("Feedback")]
        [Tooltip("Scale punch strength on a spool every time a cube lands in it, on top of its turning. 0.025 = 2.5 % bigger. 0 = none.")]
        [SerializeField, Min(0f)] private float _fillPunch = 0.025f;

        [Tooltip("Seconds of the fill punch.")]
        [SerializeField, Min(0.01f)] private float _fillPunchDuration = 0.1f;

        [Tooltip("Shake strength (metres) on a spool tapped while the rack is full.")]
        [SerializeField, Min(0f)] private float _deniedShakeStrength = 0.12f;

        [Tooltip("Seconds of the 'rack is full' shake.")]
        [SerializeField, Min(0.01f)] private float _deniedShakeDuration = 0.3f;

        [Header("Input")]
        [Tooltip("Pixels the finger must move before a press counts as a rotate drag instead of a tap.")]
        [SerializeField, Min(0f)] private float _dragThresholdPixels = 12f;

        [Tooltip("Degrees the figure turns per pixel of drag.")]
        [SerializeField, Min(0f)] private float _rotateDegreesPerPixel = 0.35f;

        [Tooltip("Max ray length (metres) used to find a tapped spool.")]
        [SerializeField, Min(1f)] private float _tapRayDistance = 100f;

        [Header("Revive")]
        [Tooltip("How many times per level the Fail screen offers a revive (its coin price climbs each time - EconomyConfig). 0 = never; 99 = always (developer 2026-12-18, approved economy).")]
        [SerializeField, Min(0)] private int _maxRevivesPerLevel = 1;

        [Tooltip("MAKE ROOM revive (once the rack already has Max Booster Rack Slots): this many racked spools that still need cubes, newest first, fly back to the back of the tray. Economy design: 3; drop to 2 if LevelLab shows Hard / Super too easy after it.")]
        [SerializeField, Min(1)] private int _reviveSendBackCount = 3;

        [Tooltip("Seconds a MAKE ROOM spool takes to fly from the rack back to the tray.")]
        [SerializeField, Min(0.05f)] private float _sendBackDuration = 0.45f;

        [Tooltip("Seconds racked spools take to slide to their new places after a slot is added.")]
        [SerializeField, Min(0.01f)] private float _rackRelayoutDuration = 0.25f;

        [Header("Win / Fail Screens")]
        [Tooltip("Seconds after the last cube lands before the Win screen opens (lets the last spool fly away).")]
        [SerializeField, Min(0f)] private float _winScreenDelay = 0.8f;

        [Tooltip("Seconds after getting stuck before the Fail screen opens.")]
        [SerializeField, Min(0f)] private float _failScreenDelay = 0.5f;

        [Tooltip("Seconds of the screen pop-in animation.")]
        [SerializeField, Min(0.01f)] private float _screenShowDuration = 0.25f;

        [Header("Level Flow (only when LevelManager Auto Advance is ON)")]
        [Tooltip("Seconds after a win before the next level loads.")]
        [SerializeField, Min(0f)] private float _nextLevelDelay = 1.2f;

        [Tooltip("Seconds after a fail before the same level restarts.")]
        [SerializeField, Min(0f)] private float _retryDelay = 1.2f;

        [Header("Last spools / Rush / Key")]
        [Tooltip("When the tray has as many spools left as the rack has free slots, they go to the rack by themselves: seconds between two of them.")]
        [SerializeField, Min(0.02f)] private float _autoSendStep = 0.18f;

        [Tooltip("Seconds between a Rush clock hitting 0 (it rings) and the level failing.")]
        [SerializeField, Min(0f)] private float _rushFailDelay = 0.9f;

        [Tooltip("Moves a run-out Rush clock gets back on a revive.")]
        [SerializeField, Min(1)] private int _rushReviveMoves = 3;

        [Tooltip("Seconds a key waits on its spool after the spool reached the front, before it flies to the lock.")]
        [SerializeField, Min(0f)] private float _keyDelay = 0.3f;

        [Header("After the last level")]
        [Tooltip("Number of the last hand-made level. After it the game goes on forever with levels picked from the ones below.")]
        [SerializeField, Min(1)] private int _lastLevel = 50;

        [Tooltip("After the last level, normal levels are picked at random from this level number up to the last one.")]
        [SerializeField, Min(1)] private int _endlessFrom = 20;

        [Tooltip("Hard levels: every block of ten endless levels has one of these as its 5th level (and they are never picked as a normal one).")]
        [SerializeField] private int[] _hardLevels = { 25, 35, 45 };

        [Tooltip("Super hard levels: every block of ten endless levels has one of these as its 9th level.")]
        [SerializeField] private int[] _superHardLevels = { 29, 39, 49 };

        public int LastLevel => _lastLevel;
        public int EndlessFrom => _endlessFrom;
        public int[] HardLevels => _hardLevels;
        public int[] SuperHardLevels => _superHardLevels;
        public int DefaultRackSlots => _defaultRackSlots;
        public float SpoolToSlotDuration => _spoolToSlotDuration;
        public float TrayShiftDuration => _trayShiftDuration;
        public float MysteryRevealDelay => _mysteryRevealDelay;
        public float SpoolPopDelay => _spoolPopDelay;
        public float SpoolPopDuration => _spoolPopDuration;
        public float SpoolJumpPower => _spoolJumpPower;
        public float PullDuration => _pullDuration;
        public float CubeSpacing => _cubeSpacing;
        public float VisibleFacingDot => _visibleFacingDot;
        public float VisibilityScanInterval => _visibilityScanInterval;
        public float AutoRotateSpeed => _autoRotateSpeed;
        public float AutoRotateResumeDelay => _autoRotateResumeDelay;
        public bool AutoRotateAfterPull => _autoRotateAfterPull;
        public float PullLeanSpeed => _pullLeanSpeed;
        public float PullLeanSmoothing => _pullLeanSmoothing;
        public float PullLeanSpoolBias => _pullLeanSpoolBias;
        public int MaxBoosterRackSlots => _maxBoosterRackSlots;
        public int TightRackSlots => _tightRackSlots;
        public float TightRackSpacing => _tightRackSpacing;
        public float ForcePullDelay => _forcePullDelay;
        public float ShuffleDuration => _shuffleDuration;
        public float BoosterJumpPower => _boosterJumpPower;
        public float PickFlyDuration => _pickFlyDuration;
        public Vector3 PickFlyArc => _pickFlyArc;
        public float PickHintLift => _pickHintLift;
        public float FillPunch => _fillPunch;
        public float FillPunchDuration => _fillPunchDuration;
        public float DeniedShakeStrength => _deniedShakeStrength;
        public float DeniedShakeDuration => _deniedShakeDuration;
        public float DragThresholdPixels => _dragThresholdPixels;
        public float RotateDegreesPerPixel => _rotateDegreesPerPixel;
        public float TapRayDistance => _tapRayDistance;
        public int MaxRevivesPerLevel => _maxRevivesPerLevel;
        public int ReviveSendBackCount => _reviveSendBackCount;
        public float SendBackDuration => _sendBackDuration;
        public float AutoSendStep => _autoSendStep;
        public float RushFailDelay => _rushFailDelay;
        public int RushReviveMoves => _rushReviveMoves;
        public float KeyDelay => _keyDelay;
        public float RackRelayoutDuration => _rackRelayoutDuration;
        public float WinScreenDelay => _winScreenDelay;
        public float FailScreenDelay => _failScreenDelay;
        public float ScreenShowDuration => _screenShowDuration;
        public float NextLevelDelay => _nextLevelDelay;
        public float RetryDelay => _retryDelay;
    }
}
