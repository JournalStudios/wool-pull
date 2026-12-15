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
        private int _revivesUsed;
        private bool _hasFailed;

        public event Action LevelCompleted;
        public event Action LevelFailed;

        /// <summary>Feedback hooks (sound / haptics listen; gameplay never depends on them).</summary>
        public event Action<Spool> SpoolPicked;
        public event Action<Spool> TapRefused;
        public event Action<Spool> SpoolLanded;
        public event Action<Spool> CubeUnravelled;

        /// <summary>A spool's thread has just shot down from the figure and hooked onto it.</summary>
        public event Action<Spool> ThreadHooked;

        /// <summary>A mystery spool reached the front of its column and its "?" cover flew off.</summary>
        public event Action<Spool> MysteryRevealed;
        public event Action<Spool> SpoolPopped;
        public event Action RackSlotAdded;

        public bool IsPlaying { get; private set; }

        /// <summary>True on a failed level that still has a revive left.</summary>
        public bool CanRevive => _hasFailed && _level != null && _revivesUsed < _config.MaxRevivesPerLevel;

        private void Awake()
        {
            _spoolPool = new ComponentPool<Spool>(_spoolPrefab, _poolRoot, _spoolPrewarm);
            _cubePool = new ComponentPool<YarnCube>(_cubePrefab, _poolRoot, _cubePrewarm);
            _threadPool = new ComponentPool<ThreadLine>(_threadPrefab, _poolRoot, _threadPrewarm);
            _framePool = new ComponentPool<Transform>(_slotFramePrefab, _poolRoot, _config.DefaultRackSlots + 1);
            _figure = new VoxelFigure(_cubePool, _palette.Count);
            _tray = new SpoolTray(_spoolPool);
            _viewTransform = _viewCamera.transform;
            _rotator = new FigureRotator(_config, _viewTransform);
            _onCubeArrived = OnCubeArrived;
            _onThreadDone = OnThreadDone;
            _onThreadHooked = OnThreadHooked;
            _onMysteryRevealed = OnMysteryRevealed;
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
            _figure.Build(level.FigureData, level.FigurePivot, level.CubeSize, _palette);
            _rotator.SetPivot(level.FigurePivot);
            _rack.Setup(level.RackAnchor, level.GetRackSlots(_config.DefaultRackSlots), level.RackSlotSpacing);
            _rackSpoolRotation = level.GetSpoolRotation(level.RackAnchor);
            LayoutSlotFrames();
            _tray.Build(level, _palette, _spoolRoot);
            _validator.WarnIfCountsMismatch(level, _palette);
            IsPlaying = _figure.Remaining > 0;
        }

        /// <summary>Returns everything to the pools. Call BEFORE destroying the level object.</summary>
        public void EndLevel()
        {
            IsPlaying = false;
            for (int i = _activeThreads.Count - 1; i >= 0; i--)
            {
                _activeThreads[i].Stop();
                _threadPool.Release(_activeThreads[i]);
            }

            _activeThreads.Clear();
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
            _spoolsMoving = 0;
            _spoolsPopping = 0;
            _revivesUsed = 0;
            _hasFailed = false;
            _level = null;
            _rotator?.SetPivot(null);
        }

        /// <summary>Fail-screen revive: adds one rack slot, slides racked spools to the re-centred slots, play goes on.</summary>
        public bool Revive()
        {
            if (!CanRevive)
            {
                return false;
            }

            _revivesUsed++;
            _hasFailed = false;
            AddRackSlotAndRelayout();
            IsPlaying = true;
            AssignPulls();
            Evaluate();
            return true;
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

        /// <summary>QA helper: a front spool worth tapping (its colour has cubes left), or null when the rack is full / nothing fits.</summary>
        public Spool SuggestTap()
        {
            if (!IsPlaying || _rack.IsFull)
            {
                return null;
            }

            Spool fallback = null;
            for (int c = 0; c < _tray.ColumnCount; c++)
            {
                Spool front = _tray.GetFront(c);
                if (front == null)
                {
                    continue;
                }

                if (_figure.HasExposed(front.ColorIndex))
                {
                    return front;
                }

                if (fallback == null)
                {
                    fallback = front;
                }
            }

            return fallback;
        }

        /// <summary>Adds a rack slot and slides racked / incoming spools to the re-centred slots.</summary>
        private void AddRackSlotAndRelayout()
        {
            _rack.AddSlot();
            LayoutSlotFrames();
            RackSlotAdded?.Invoke();
            for (int slot = 0; slot < _rack.SlotCount; slot++)
            {
                Spool spool = _rack.Get(slot);
                if (spool == null)
                {
                    continue;
                }

                Vector3 position = _rack.GetSlotPosition(slot);
                if (spool.State == SpoolState.InRack)
                {
                    spool.MoveTo(position, _rackSpoolRotation, 0f, _config.RackRelayoutDuration, null);
                }
                else if (spool.State == SpoolState.MovingToRack)
                {
                    spool.MoveTo(position, _rackSpoolRotation, 0f, _config.RackRelayoutDuration, () => OnSpoolArrived(spool));
                }
            }
        }

        public void OnSpoolTapped(Spool spool)
        {
            if (!IsPlaying || !_tray.IsFront(spool))
            {
                return;
            }

            int slot = _rack.FindFreeSlot();
            if (slot < 0)
            {
                spool.PlayDenied(_config.DeniedShakeStrength, _config.DeniedShakeDuration);
                TapRefused?.Invoke(spool);
                return;
            }

            _tray.TakeFront(spool, _config.TrayShiftDuration, _onMysteryRevealed);
            _rack.Place(slot, spool);
            spool.State = SpoolState.MovingToRack;
            spool.SetTappable(false);
            _outOfTray.Add(spool);
            _spoolsMoving++;
            spool.MoveTo(_rack.GetSlotPosition(slot), _rackSpoolRotation, _config.SpoolJumpPower,
                _config.SpoolToSlotDuration, () => OnSpoolArrived(spool));
            SpoolPicked?.Invoke(spool);
        }

        /// <summary>Player drag: free rotate around the camera's up (drag X) and right (drag Y) axes.</summary>
        public void RotateFigure(Vector2 pixelDelta, Transform cameraTransform) => _rotator.Drag(pixelDelta, cameraTransform);

        /// <summary>Pauses auto-rotate while the player drags; it resumes a moment after release.</summary>
        public void SetUserDragging(bool value) => _rotator.SetDragging(value);

        private void OnSpoolArrived(Spool spool)
        {
            _spoolsMoving--;
            spool.State = SpoolState.InRack;
            SpoolLanded?.Invoke(spool);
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
            return _figure.TryFindExposed(spool.ColorIndex, near, out YarnCube cube) ? cube.transform : null;
        }

        private bool TryPullNext(Spool spool)
        {
            Vector3 near = spool.HasLastPull ? spool.LastPullPosition : spool.PullPoint.position;
            if (!_figure.TryTakeVisible(spool.ColorIndex, near, _viewTransform.position, spool.PullPoint.position,
                    _config.VisibleFacingDot, out YarnCube cube))
            {
                return false;
            }

            spool.ReserveOne();
            spool.LastPullPosition = cube.transform.position;
            spool.HasLastPull = true;
            _pullsInFlight++;
            AttachThread(spool, cube);
            _rotator.LeanToward(cube.transform, spool.PullPoint);
            cube.PlayPull(spool, _config.PullDuration, 0f, _onCubeArrived);
            return true;
        }

        private void AttachThread(Spool spool, YarnCube cube)
        {
            if (spool.Thread != null)
            {
                spool.Thread.Retarget(cube);
                return;
            }

            ThreadLine thread = _threadPool.Get(transform);
            thread.Play(cube, spool.PullPoint, _palette.GetColor(spool.ColorIndex), _onThreadDone, _onThreadHooked);
            spool.Thread = thread;
            _activeThreads.Add(thread);
        }

        private static void DetachThread(Spool spool)
        {
            spool.Thread?.Retract();
            spool.Thread = null;
            spool.StopWinding();
        }

        /// <summary>The thread reached its spool: punch the spool and tell feedback (haptic) listeners.</summary>
        private void OnThreadHooked(ThreadLine thread)
        {
            Spool spool = _rack.FindByThread(thread);
            if (spool != null)
            {
                spool.PlayThreadHook(_config.ThreadHookPunch, _config.ThreadHookPunchDuration);
                ThreadHooked?.Invoke(spool);
            }
        }

        private void OnMysteryRevealed(Spool spool) => MysteryRevealed?.Invoke(spool);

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
            spool.AddFilled(_config.FillPunch, _config.FillPunchDuration);
            CubeUnravelled?.Invoke(spool);
            if (spool.IsComplete)
            {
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
        }

        /// <summary>Full spool rests a moment, pops in its socket; the slot frees only when it is gone.</summary>
        private void SendAway(Spool spool)
        {
            spool.State = SpoolState.Leaving;
            _spoolsPopping++;
            spool.PlayPop(_config.SpoolPopDelay, _config.SpoolPopDuration, () => OnSpoolPopped(spool));
        }

        private void OnSpoolPopped(Spool spool)
        {
            if (_fx != null)
            {
                _fx.SpoolDone(spool.transform.position, _palette.GetColor(spool.ColorIndex));
            }

            SpoolPopped?.Invoke(spool);

            _spoolsPopping--;
            _rack.Free(spool.RackSlot);
            _outOfTray.Remove(spool);
            _spoolPool.Release(spool);
            AssignPulls();
            Evaluate();
        }

        /// <summary>One socket under every rack slot (tilted like the spools); re-run after the slot count changes.</summary>
        private void LayoutSlotFrames()
        {
            while (_activeFrames.Count < _rack.SlotCount)
            {
                _activeFrames.Add(_framePool.Get(_spoolRoot));
            }

            Quaternion rotation = _rackSpoolRotation;
            Vector3 offset = rotation * _slotFrameOffset;
            for (int i = 0; i < _activeFrames.Count; i++)
            {
                _activeFrames[i].SetPositionAndRotation(_rack.GetSlotPosition(i) + offset, rotation);
            }
        }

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

            if (_pullsInFlight > 0 || _spoolsMoving > 0 || _spoolsPopping > 0 || AnyRackSpoolCanPull())
            {
                return;
            }

            if (_rack.IsFull)
            {
                Fail();
            }
            else if (_tray.Remaining == 0)
            {
                Debug.LogWarning("[Gameplay] No spools left but the figure still has cubes - check this level's spool columns.");
                Fail();
            }
        }

        private void Fail()
        {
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

            IsPlaying = false;
            LevelCompleted?.Invoke();
        }

        /// <summary>Debug / cheat: ends the running level as a fail right now (same flow as a real fail, revive included).</summary>
        public void ForceFail()
        {
            if (IsPlaying)
            {
                Fail();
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
                if (spool != null && spool.State == SpoolState.InRack && spool.HasFreeCapacity
                    && _figure.HasExposed(spool.ColorIndex))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
