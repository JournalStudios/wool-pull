using System.Collections.Generic;
using ThreadPuzzle.Core;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Turns the figure: free drag rotation by the player; a lean that brings the cubes being pulled round to face the
    /// camera (a little toward their spools - GameConfig Pull Lean Spool Bias), so the player sees them unravel; a
    /// seek that turns a waiting spool's hidden cube straight to the camera; and a slow auto-turn around world up.
    /// Dragging beats all. Like the reference, the figure stays still once it has leaned (auto-rotate only runs
    /// before the first pull) unless GameConfig Auto Rotate After Pull is on.
    /// The lean blends every active pull into ONE turn and eases its spin up and down, so many spools pulling at once
    /// (or cube after cube) never start / stop the figure with a jolt.
    /// </summary>
    public sealed class FigureRotator
    {
        private const float MinLength = 0.0001f;
        private const float MinSpin = 0.01f;
        private const int PullCapacity = 8;

        /// <summary>Longest step (seconds) the lean takes in one frame, so a hitch never snaps the figure round.</summary>
        private const float MaxLeanStep = 0.05f;

        /// <summary>Turn speed (deg/s) per degree still to go: the lean slows down as the cube gets near its spool.</summary>
        private const float LeanGain = 3f;

        private readonly GameConfig _config;
        private readonly Transform _view;
        private readonly List<Transform> _leanCubes = new(PullCapacity);
        private readonly List<Transform> _leanTargets = new(PullCapacity);
        private Transform _pivot;
        private bool _isDragging;
        private float _resumeTimer;
        private Vector3 _spin;
        private Transform _seek;
        private bool _hasLeaned;

        public FigureRotator(GameConfig config, Transform view)
        {
            _config = config;
            _view = view;
        }

        /// <summary>Slow auto-turn on / off (cheat menu). Player dragging still works either way.</summary>
        public bool AutoRotate { get; set; } = true;

        public void SetPivot(Transform pivot)
        {
            _pivot = pivot;
            _isDragging = false;
            _resumeTimer = 0f;
            _spin = Vector3.zero;
            _seek = null;
            _hasLeaned = false;
            _leanCubes.Clear();
            _leanTargets.Clear();
        }

        /// <summary>A cube starts unravelling: lean the figure so this cube comes round to the front (toward the camera / its puller).</summary>
        public void LeanToward(Transform cube, Transform pullPoint)
        {
            _leanCubes.Add(cube);
            _leanTargets.Add(pullPoint);
            _hasLeaned = true;
        }

        /// <summary>A waiting spool's cube is out of sight: turn the figure straight to show it (null = nothing to seek).</summary>
        public void SetSeek(Transform cube)
        {
            _seek = cube;
            if (cube != null)
            {
                _hasLeaned = true;
            }
        }

        /// <summary>The cube is done: it stops pulling on the figure. When the last one ends, auto-rotate waits, then resumes.</summary>
        public void EndLean(Transform cube)
        {
            int index = _leanCubes.IndexOf(cube);
            if (index < 0)
            {
                return;
            }

            _leanCubes.RemoveAt(index);
            _leanTargets.RemoveAt(index);
            if (_leanCubes.Count == 0)
            {
                _resumeTimer = _config.AutoRotateResumeDelay;
            }
        }

        public void SetDragging(bool value)
        {
            _isDragging = value;
            if (value)
            {
                _spin = Vector3.zero;
            }
            else
            {
                _resumeTimer = _config.AutoRotateResumeDelay;
            }
        }

        /// <summary>Free rotate around the camera's up (drag X) and right (drag Y) axes.</summary>
        public void Drag(Vector2 pixelDelta, Transform cameraTransform)
        {
            if (_pivot == null)
            {
                return;
            }

            float degrees = _config.RotateDegreesPerPixel;
            _pivot.Rotate(cameraTransform.up, -pixelDelta.x * degrees, Space.World);
            _pivot.Rotate(cameraTransform.right, pixelDelta.y * degrees, Space.World);
        }

        public void Tick(float deltaTime)
        {
            if (_pivot == null || _isDragging)
            {
                return;
            }

            if (Lean(deltaTime) || !AutoRotate || (_hasLeaned && !_config.AutoRotateAfterPull))
            {
                return;
            }

            if (_resumeTimer > 0f)
            {
                _resumeTimer -= deltaTime;
                return;
            }

            _pivot.Rotate(Vector3.up, _config.AutoRotateSpeed * deltaTime, Space.World);
        }

        /// <summary>
        /// Eases the figure's spin toward the blended turn of all active pulls (slowing as cubes reach their spools)
        /// and applies it. Returns true while the figure is leaning or still slowing down, so auto-rotate waits.
        /// </summary>
        private bool Lean(float deltaTime)
        {
            float maxSpeed = _config.PullLeanSpeed;
            if (maxSpeed <= 0f)
            {
                _spin = Vector3.zero;
                return false;
            }

            deltaTime = Mathf.Min(deltaTime, MaxLeanStep);
            Vector3 wanted = Vector3.ClampMagnitude(WantedTurn() * LeanGain, maxSpeed);
            float smoothing = _config.PullLeanSmoothing;
            float blend = smoothing > 0f ? 1f - Mathf.Exp(-deltaTime / smoothing) : 1f;
            _spin = Vector3.Lerp(_spin, wanted, blend);

            float speed = _spin.magnitude;
            if (speed < MinSpin)
            {
                _spin = Vector3.zero;
                return _leanCubes.Count > 0 || _seek != null;
            }

            _pivot.rotation = Quaternion.AngleAxis(speed * deltaTime, _spin / speed) * _pivot.rotation;
            return true;
        }

        /// <summary>
        /// Average turn (axis x degrees still to go) that brings each pulled cube round to face the camera (biased
        /// toward its spool) and the sought hidden cube straight to the camera.
        /// </summary>
        private Vector3 WantedTurn()
        {
            int pulls = _leanCubes.Count;
            int count = pulls + (_seek != null ? 1 : 0);
            if (count == 0)
            {
                return Vector3.zero;
            }

            Vector3 centre = _pivot.position;
            Vector3 toView = _view != null ? (_view.position - centre).normalized : Vector3.zero;
            float bias = _view != null ? _config.PullLeanSpoolBias : 1f;
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < pulls; i++)
            {
                Vector3 to = Vector3.Lerp(toView, (_leanTargets[i].position - centre).normalized, bias);
                sum += TurnOnto(_leanCubes[i].position - centre, to);
            }

            if (_seek != null && _view != null)
            {
                sum += TurnOnto(_seek.position - centre, toView);
            }

            return sum / count;
        }

        /// <summary>Axis x degrees of the turn that swings direction "from" onto direction "to" (zero if already there).</summary>
        private static Vector3 TurnOnto(Vector3 from, Vector3 to)
        {
            Vector3 axis = Vector3.Cross(from, to);
            return axis.sqrMagnitude > MinLength ? axis.normalized * Vector3.Angle(from, to) : Vector3.zero;
        }
    }
}
