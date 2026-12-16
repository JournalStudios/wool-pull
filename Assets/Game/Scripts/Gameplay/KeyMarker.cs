using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Gold key on a KEY cube: sits on the cube's camera side and always faces the camera, so it reads from any angle
    /// as the figure turns. Runs only while shown (few keys per level).
    /// </summary>
    public sealed class KeyMarker : MonoBehaviour
    {
        [Tooltip("How far toward the camera the key floats from the cube centre, in cube sizes (0.5 = on the surface).")]
        [SerializeField, Min(0f)] private float _lift = 0.6f;

        private Transform _view;

        private void OnEnable()
        {
            Camera main = Camera.main;
            _view = main != null ? main.transform : null;
        }

        private void LateUpdate()
        {
            Transform cube = transform.parent;
            if (_view == null || cube == null)
            {
                return;
            }

            Vector3 toView = (_view.position - cube.position).normalized;
            transform.SetPositionAndRotation(cube.position + (toView * (_lift * cube.lossyScale.x)), _view.rotation);
        }
    }
}
