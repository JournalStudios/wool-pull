using System;
using System.Collections.Generic;
using ThreadPuzzle.Core;
using ThreadPuzzle.Levels;
using ThreadPuzzle.Pooling;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Core loop: tap a front spool -> it flies to a free rack slot -> it pulls exposed cubes of its colour
    /// until full -> it leaves and frees the slot. Win = figure empty. Fail = rack full and nobody can pull.
    /// </summary>
    public sealed partial class GameplayController : MonoBehaviour
    {
        [Header("Data")]
        [Tooltip("Global rules and feel values.")]
        [SerializeField] private GameConfig _config;

        [Tooltip("Yarn colours and their materials.")]
        [SerializeField] private YarnPalette _palette;

        [Header("Prefabs")]
        [Tooltip("Spool prefab (needs Spool component).")]
        [SerializeField] private Spool _spoolPrefab;

        [Tooltip("Yarn cube prefab (needs YarnCube component).")]
        [SerializeField] private YarnCube _cubePrefab;

        [Tooltip("Thread line prefab drawn while a cube unravels (needs ThreadLine component).")]
        [SerializeField] private ThreadLine _threadPrefab;

        [Tooltip("Socket shown under every rack slot.")]
        [SerializeField] private Transform _slotFramePrefab;

        [Tooltip("Soft well in the tray floor under each waiting spool's place (TrayWell prefab). Empty = no wells.")]
        [SerializeField] private TrayWell _trayWellPrefab;

        [Tooltip("Wells made up front (front row + a few back rows; more are made if a level needs them).")]
        [SerializeField, Min(0)] private int _trayWellPrewarm = 16;

        [Tooltip("Screen height (0 = bottom, 1 = top) the power-up bar covers: a tray well whose centre is below this never shows (it would peek out beside a button).")]
        [SerializeField, Range(0f, 0.5f)] private float _trayWellBarTop = 0.09f;

        [Tooltip("Socket offset from the slot centre, in the racked spool's own space (metres). Y down = under the spool.")]
        [SerializeField] private Vector3 _slotFrameOffset = new(0f, -0.3f, 0f);

        [Header("Effects")]
        [Tooltip("Shared yarn fluff particles.")]
        [SerializeField] private YarnFx _fx;

        [Header("View")]
        [Tooltip("Player camera. Only cubes with a side turned toward it can be pulled.")]
        [SerializeField] private Camera _viewCamera;

        [Header("Pools")]
        [Tooltip("Parent for inactive pooled objects. Keep it OUTSIDE the level root so level unloads never destroy pooled objects.")]
        [SerializeField] private Transform _poolRoot;

        [Tooltip("Parent for active spools (tray, rack, leaving).")]
        [SerializeField] private Transform _spoolRoot;

        [Tooltip("Spools created at start so gameplay never instantiates.")]
        [SerializeField, Min(0)] private int _spoolPrewarm = 24;

        [Tooltip("Yarn cubes created at start. Set it to the biggest figure's cube count.")]
        [SerializeField, Min(0)] private int _cubePrewarm = 300;

        [Tooltip("Thread lines created at start (max cubes flying at once).")]
        [SerializeField, Min(0)] private int _threadPrewarm = 16;

        private readonly SpoolRack _rack = new();
        private readonly List<Spool> _outOfTray = new();
        private readonly List<ThreadLine> _activeThreads = new();
        private readonly List<Transform> _activeFrames = new();
        private readonly LevelValidator _validator = new();

        private ComponentPool<Spool> _spoolPool;
        private ComponentPool<YarnCube> _cubePool;
        private ComponentPool<ThreadLine> _threadPool;
        private ComponentPool<Transform> _framePool;
        private VoxelFigure _figure;
        private SpoolTray _tray;
        private FigureRotator _rotator;
        private Transform _viewTransform;
        private Action<YarnCube> _onCubeArrived;
        private Action<ThreadLine> _onThreadDone;
        private Action<ThreadLine> _onThreadHooked;
        private Action<Spool> _onMysteryRevealed;
        private LevelHandler _level;
        private Quaternion _rackSpoolRotation;
        private float _scanTimer;
        private int _pullsInFlight;
        private int _spoolsMoving;
        private int _spoolsPopping;
        private bool _hasFailed;

        public event Action LevelCompleted;
        public event Action LevelFailed;

        /// <summary>Feedback hooks (sound / haptics listen; gameplay never depends on them).</summary>
        public event Action<Spool> SpoolPicked;
        public event Action<Spool> TapRefused;
        public event Action<Spool> SpoolLanded;
        public event Action<Spool> CubeUnravelled;

        /// <summary>Wool is being pulled (true) / no spool pulls any more (false). Raised only on a change; between two cubes of one strand it stays true.</summary>
        public event Action<bool> PullingChanged;

        /// <summary>A spool's last cube has just arrived (it is full; it pops a moment later).</summary>
        public event Action<Spool> SpoolFilled;

        /// <summary>A spool's thread has just shot down from the figure and hooked onto it.</summary>
        public event Action<Spool> ThreadHooked;

        /// <summary>A mystery spool reached the front of its column and its "?" cover flew off.</summary>
        public event Action<Spool> MysteryRevealed;
        public event Action<Spool> SpoolPopped;
        public event Action RackSlotAdded;

        public bool IsPlaying { get; private set; }


        private void Awake()
        {
            _spoolPool = new ComponentPool<Spool>(_spoolPrefab, _poolRoot, _spoolPrewarm);
            _cubePool = new ComponentPool<YarnCube>(_cubePrefab, _poolRoot, _cubePrewarm);
            _threadPool = new ComponentPool<ThreadLine>(_threadPrefab, _poolRoot, _threadPrewarm);
            _framePool = new ComponentPool<Transform>(_slotFramePrefab, _poolRoot, _config.DefaultRackSlots + 1);
            _figure = new VoxelFigure(_cubePool, _palette.Count);
            _tray = new SpoolTray(_spoolPool);
            if (_trayWellPrefab != null)
            {
                _tray.SetWellPool(new ComponentPool<TrayWell>(_trayWellPrefab, _poolRoot, _trayWellPrewarm), _spoolRoot, _slotFrameOffset, _viewCamera, _trayWellBarTop);
            }
            _viewTransform = _viewCamera.transform;
            _rotator = new FigureRotator(_config, _viewTransform);
            _onCubeArrived = OnCubeArrived;
            _onThreadDone = OnThreadDone;
            _onThreadHooked = OnThreadHooked;
            _onMysteryRevealed = OnMysteryRevealed;
            InitFeatures();
        }

        /// <summary>Auto-turns the figure and, while racked spools wait, re-checks for cubes turned toward the player.</summary>
        private void Update()
        {
            if (_level == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            _rotator.Tick(deltaTime);
            if (!IsPlaying)
            {
                return;
            }

            _scanTimer -= deltaTime;
            if (_scanTimer > 0f)
            {
                return;
            }

            _scanTimer = _config.VisibilityScanInterval;
            if (HasWaitingSpool())
            {
                AssignPulls();
                TickForcePull(_config.VisibilityScanInterval);
            }
            else
            {
                _rotator.SetSeek(null);
            }
        }

        /// <summary>Builds the figure, rack and tray of a freshly spawned level prefab.</summary>
        public void BeginLevel(LevelHandler level)
        {
            EndLevel();
            if (!_validator.IsPlayable(level))
            {
                return;
            }

            _level = level;
            _figure.Build(level.FigureData, level.FigurePivot, level.CubeSize, _palette, _config.CubeSpacing);
            _figure.ApplyFeatures(level.KeyCells, level.HiddenCells, _palette.HiddenMaterial);
            _rotator.SetPivot(level.FigurePivot);
            _rack.Setup(level.RackAnchor, level.GetRackSlots(_config.DefaultRackSlots), level.RackSlotSpacing);
            _rackSpoolRotation = level.GetSpoolRotation(level.RackAnchor);
            LayoutSlotFrames();
            _tray.Build(level, _palette, _spoolRoot);
            BeginFeatures();
            _validator.WarnIfCountsMismatch(level, _palette);
            _validator.WarnIfIceTooThick(level);
            _validator.WarnIfTrayCanJam(level);
            IsPlaying = _figure.Remaining > 0;
        }

        /// <summary>Returns everything to the pools. Call BEFORE destroying the level object.</summary>
        public void EndLevel()
        {
            AbortPick();
            IsPlaying = false;
            for (int i = _activeThreads.Count - 1; i >= 0; i--)
            {
                _activeThreads[i].Stop();
                _threadPool.Release(_activeThreads[i]);
            }

            _activeThreads.Clear();
            StopKeyFlights();
            _figure.Clear();
            _tray.Clear();
            for (int i = _outOfTray.Count - 1; i >= 0; i--)
            {
                _outOfTray[i].KillTweens();
                _spoolPool.Release(_outOfTray[i]);
            }

            _outOfTray.Clear();
            for (int i = _activeFrames.Count - 1; i >= 0; i--)
            {
                _framePool.Release(_activeFrames[i]);
            }

            _activeFrames.Clear();
            _rack.Clear();
            _pullsInFlight = 0;
            NotifyPulling();
            _spoolsMoving = 0;
            _spoolsPopping = 0;
            _revivesUsed = 0;
            _rackStamp = 0;
            _hasFailed = false;
            _level = null;
            _rotator?.SetPivot(null);
        }

        /// <summary>Cheat: one more rack slot right now (no fail needed).</summary>
        public void CheatAddRackSlot()
        {
            if (_level == null)
            {
                return;
            }

            AddRackSlotAndRelayout();
            AssignPulls();
            Evaluate();
        }

        /// <summary>Cheat / QA: auto-turning of the figure on or off.</summary>
        public bool AutoRotate
        {
            get => _rotator.AutoRotate;
            set => _rotator.AutoRotate = value;
        }


        public void OnSpoolTapped(Spool spool) => TryTapSpool(spool);

        /// <summary>Player drag: free rotate around the camera's up (drag X) and right (drag Y) axes.</summary>
        public void RotateFigure(Vector2 pixelDelta, Transform cameraTransform) => _rotator.Drag(pixelDelta, cameraTransform);

        /// <summary>Pauses auto-rotate while the player drags; it resumes a moment after release.</summary>
        public void SetUserDragging(bool value) => _rotator.SetDragging(value);

        private void OnSpoolArrived(Spool spool)
        {
            _spoolsMoving--;
            spool.State = SpoolState.InRack;
            SpoolLanded?.Invoke(spool);
            if (spool.LinkPartner != null && spool.LinkPartner.State == SpoolState.InRack)
            {
                spool.SnapLink();
            }

            _tray.ThawAll(_onBlockerCleared, _onIceBurst, _onIceChipped); // ice counts the spools sent to the rack
            AssignPulls();
            Evaluate();
        }

        /// <summary>
        /// Every racked, idle spool with cubes left starts pulling ONE exposed cube of its colour that FACES the player,
        /// next to the cube it pulled last (so the figure unravels in a continuous strand). When a spool's cubes are
        /// all out of sight, the figure turns straight to show the nearest one (seek) instead of just spinning.
        /// </summary>
        private void AssignPulls()
        {
            Transform seek = null;
            for (int slot = 0; slot < _rack.SlotCount; slot++)
            {
                Spool spool = _rack.Get(slot);
                if (spool != null && spool.State == SpoolState.InRack && !spool.IsPulling && spool.HasFreeCapacity
                    && !TryPullNext(spool) && seek == null)
                {
                    seek = FindHiddenCube(spool);
                }
            }

            _rotator.SetSeek(seek);
        }

        /// <summary>The waiting spool's nearest exposed cube that the player cannot see yet (null if it has none left).</summary>
        private Transform FindHiddenCube(Spool spool)
        {
            Vector3 near = spool.HasLastPull ? spool.LastPullPosition : _viewTransform.position;
            return TryFindExposedFor(spool, near, out YarnCube cube) ? cube.transform : null;
        }

        private bool TryPullNext(Spool spool)
        {
            Vector3 near = spool.HasLastPull ? spool.LastPullPosition : spool.PullPoint.position;
            if (!TryTakeVisibleFor(spool, near, out YarnCube cube))
            {
                return false;
            }

            StartPull(spool, cube);
            return true;
        }

        /// <summary>The spool starts unravelling this (already taken) cube: thread, lean, key, pull tween.</summary>
        private void StartPull(Spool spool, YarnCube cube)
        {
            _waitingTime = 0f;
            spool.ReserveOne(cube.ColorIndex, _config.PullDuration);
            spool.LastPullPosition = cube.transform.position;
            spool.HasLastPull = true;
            _pullsInFlight++;
            NotifyPulling();
            AttachThread(spool, cube);
            _rotator.LeanToward(cube.transform, spool.PullPoint);
            if (cube.HasKey)
            {
                SendKey(cube);
            }
            cube.PlayPull(spool, _config.PullDuration, 0f, _onCubeArrived);
        }

        private void AttachThread(Spool spool, YarnCube cube)
        {
            if (spool.Thread != null && spool.ThreadColor == cube.ColorIndex)
            {
                spool.Thread.Retarget(cube);
                return;
            }

            if (spool.Thread != null)
            {
                spool.Thread.Retract(); // a double colour spool switches colour: the old thread snaps in, a new one shoots down
            }

            ThreadLine thread = _threadPool.Get(transform);
            thread.Play(cube, spool.PullPoint, _palette.GetColor(cube.ColorIndex), _onThreadDone, _onThreadHooked);
            spool.Thread = thread;
            spool.ThreadColor = cube.ColorIndex;
            _activeThreads.Add(thread);
        }

        private static void DetachThread(Spool spool)
        {
            spool.Thread?.Retract();
            spool.Thread = null;
            spool.StopWinding();
        }

        /// <summary>The thread reached its spool: tell feedback (haptic) listeners.</summary>
        private void OnThreadHooked(ThreadLine thread)
        {
            Spool spool = _rack.FindByThread(thread);
            if (spool != null)
            {
                ThreadHooked?.Invoke(spool);
            }
        }

        private void OnMysteryRevealed(Spool spool)
        {
            if (_fx != null)
            {
                _fx.MysteryRevealed(spool.transform.position);
            }

            MysteryRevealed?.Invoke(spool);
        }

        private void OnThreadDone(ThreadLine thread)
        {
            _activeThreads.Remove(thread);
            _threadPool.Release(thread);
        }

        /// <summary>A cube finished unravelling: count down, then go straight on to the next cube (or stop / leave).</summary>
        private void OnCubeArrived(YarnCube cube)
        {
            Spool spool = cube.TargetSpool;
            if (_fx != null)
            {
                _fx.CubeDone(cube.transform.position, _palette.GetColor(cube.ColorIndex));
            }

            _pullsInFlight--;
            spool.AddFilled(cube.ColorIndex, _config.FillPunch, _config.FillPunchDuration);
            CubeUnravelled?.Invoke(spool);
            if (spool.IsComplete)
            {
                SpoolFilled?.Invoke(spool);
                DetachThread(spool);
                SendAway(spool);
            }
            else if (!TryPullNext(spool))
            {
                DetachThread(spool);
            }

            _rotator.EndLean(cube.transform);
            _figure.ReleaseCube(cube);
            AssignPulls();
            Evaluate();
            NotifyPulling();
        }

        private bool _wasPulling;

        /// <summary>Tells listeners when pulling starts / stops (after a whole cube step, so a strand never blinks off).</summary>
        private void NotifyPulling()
        {
            bool pulling = _pullsInFlight > 0;
            if (pulling != _wasPulling)
            {
                _wasPulling = pulling;
                PullingChanged?.Invoke(pulling);
            }
        }

        /// <summary>Full spool rests a moment, pops in its socket; the slot frees only when it is gone.</summary>
        private void SendAway(Spool spool)
        {
            spool.State = SpoolState.Leaving;
            _spoolsPopping++;
            spool.PlayPop(_config.SpoolPopDelay, _config.SpoolPopDuration, () => OnSpoolBurst(spool), () => OnSpoolPopped(spool));
        }

        /// <summary>The swollen spool bursts into dots of its own colour (sound and haptics follow the same moment).</summary>
        private void OnSpoolBurst(Spool spool)
        {
            if (_fx != null)
            {
                BurstDots(spool);
            }

            SpoolPopped?.Invoke(spool);
        }

        private void OnSpoolPopped(Spool spool)
        {
            _spoolsPopping--;
            _rack.Free(spool.RackSlot);
            _outOfTray.Remove(spool);
            _spoolPool.Release(spool);
            AssignPulls();
            Evaluate();
        }

        /// <summary>One socket under every rack slot (tilted like the spools); re-run after the slot count changes.</summary>
        private void Evaluate()
        {
            if (!IsPlaying)
            {
                return;
            }

            if (_figure.Remaining == 0 && _pullsInFlight == 0)
            {
                IsPlaying = false;
                LevelCompleted?.Invoke();
                return;
            }

            TryAutoSend();

            if (_pullsInFlight > 0 || _spoolsMoving > 0 || _spoolsPopping > 0 || AnyRackSpoolCanPull())
            {
                return;
            }

            if (_rack.IsFull)
            {
                Fail(FailReason.RackFull);
            }
            else if (_tray.Remaining == 0)
            {
                Debug.LogWarning("[Gameplay] No spools left but the figure still has cubes - check this level's spool columns.");
                Fail(FailReason.Stuck);
            }
            else if (_keyFlights.Count == 0 && !_tray.HasTakeableFront(_rack.SlotCount - _rack.Occupied))
            {
                // Every front spool is frozen / locked (or a linked pair doesn't fit) and nothing can free them.
                Fail(FailReason.Stuck);
            }
        }

        private void Fail(FailReason reason)
        {
            AbortPick();
            LastFailReason = reason;
            IsPlaying = false;
            _hasFailed = true;
            LevelFailed?.Invoke();
        }

        /// <summary>Debug / cheat: ends the running level as a win right now (same flow as a real win).</summary>
        public void ForceWin()
        {
            if (!IsPlaying)
            {
                return;
            }

            AbortPick();
            IsPlaying = false;
            LevelCompleted?.Invoke();
        }

        /// <summary>Debug / cheat: ends the running level as a fail right now (same flow as a real fail, revive included).</summary>
        public void ForceFail()
        {
            if (IsPlaying)
            {
                Fail(FailReason.RackFull);
            }
        }

        private bool HasWaitingSpool()
        {
            for (int slot = 0; slot < _rack.SlotCount; slot++)
            {
                Spool spool = _rack.Get(slot);
                if (spool != null && spool.State == SpoolState.InRack && !spool.IsPulling && spool.HasFreeCapacity)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Any side counts here: a cube on the far side is still reachable once the figure turns.</summary>
        private bool AnyRackSpoolCanPull()
        {
            for (int slot = 0; slot < _rack.SlotCount; slot++)
            {
                Spool spool = _rack.Get(slot);
                if (spool != null && spool.State == SpoolState.InRack && spool.HasFreeCapacity && HasExposedFor(spool))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
