using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// One pointer (mouse or first touch): a short press = tap a spool, a drag = rotate the figure.
    /// Zero allocation per frame.
    /// </summary>
    public sealed class GameplayInput : MonoBehaviour
    {
        [Tooltip("Camera used for tap rays and rotation axes.")]
        [SerializeField] private Camera _camera;

        [Tooltip("Receives taps and drags.")]
        [SerializeField] private GameplayController _gameplay;

        [Tooltip("Drag threshold, rotate speed and ray length.")]
        [SerializeField] private Core.GameConfig _config;

        [Tooltip("Layers a tap ray can hit (put spools on their own layer for speed).")]
        [SerializeField] private LayerMask _tapMask = ~0;

        private Transform _cameraTransform;
        private Vector2 _pressPosition;
        private Vector2 _lastPosition;
        private bool _isPressing;
        private bool _isDragging;

        private void Awake() => _cameraTransform = _camera.transform;

        private void Update()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null)
            {
                return;
            }

            Vector2 position = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                BeginPress(position);
            }

            if (!_isPressing)
            {
                return;
            }

            if (pointer.press.isPressed)
            {
                UpdateDrag(position);
            }

            if (pointer.press.wasReleasedThisFrame)
            {
                EndPress(position);
            }
        }

        private void BeginPress(Vector2 position)
        {
            _isPressing = !IsOverUi();
            _isDragging = false;
            _pressPosition = position;
            _lastPosition = position;
        }

        private void UpdateDrag(Vector2 position)
        {
            if (!_isDragging)
            {
                float threshold = _config.DragThresholdPixels;
                if ((position - _pressPosition).sqrMagnitude < threshold * threshold)
                {
                    return;
                }

                _isDragging = true;
                _gameplay.SetUserDragging(true);
            }

            _gameplay.RotateFigure(position - _lastPosition, _cameraTransform);
            _lastPosition = position;
        }

        private void EndPress(Vector2 position)
        {
            if (_isDragging)
            {
                _gameplay.SetUserDragging(false);
            }
            else
            {
                TryTap(position);
            }

            _isPressing = false;
            _isDragging = false;
        }

        private void TryTap(Vector2 position)
        {
            Ray ray = _camera.ScreenPointToRay(position);
            if (Physics.Raycast(ray, out RaycastHit hit, _config.TapRayDistance, _tapMask, QueryTriggerInteraction.Collide)
                && hit.collider.TryGetComponent(out Spool spool))
            {
                _gameplay.OnSpoolTapped(spool);
            }
        }

        private static bool IsOverUi()
        {
            EventSystem eventSystem = EventSystem.current;
            return eventSystem != null && eventSystem.IsPointerOverGameObject();
        }
    }
}
