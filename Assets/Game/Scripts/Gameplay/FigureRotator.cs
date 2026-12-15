using ThreadPuzzle.Core;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Turns the figure: free drag rotation by the player, and a slow auto-turn around world up that pauses
    /// while the player drags and comes back a moment after they let go.
    /// </summary>
    public sealed class FigureRotator
    {
        private readonly GameConfig _config;
        private Transform _pivot;
        private bool _isDragging;
        private float _resumeTimer;

        public FigureRotator(GameConfig config) => _config = config;

        /// <summary>Slow auto-turn on / off (cheat menu). Player dragging still works either way.</summary>
        public bool AutoRotate { get; set; } = true;

        public void SetPivot(Transform pivot)
        {
            _pivot = pivot;
            _isDragging = false;
            _resumeTimer = 0f;
        }

        public void SetDragging(bool value)
        {
            _isDragging = value;
            if (!value)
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
            if (_pivot == null || _isDragging || !AutoRotate)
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
    }
}
