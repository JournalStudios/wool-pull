using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// The yarn tie between two linked tray spools: a thin tube stretched from this spool to its partner. Only runs
    /// (LateUpdate) while the pair is tied; costs nothing otherwise. Lives on the left spool of the pair.
    /// </summary>
    public sealed class LinkRope : MonoBehaviour
    {
        [Tooltip("The stretched tube (a cylinder mesh, 2 units long along its local Y).")]
        [SerializeField] private Transform _rope;

        [Tooltip("Rope thickness (metres).")]
        [SerializeField, Min(0.001f)] private float _thickness = 0.05f;

        [Tooltip("Height of the rope above each spool's root (metres) - around the waist / coils.")]
        [SerializeField] private float _height = 0f;

        private const float CylinderHalfLength = 0.5f;
        private const float MinLength = 0.001f;

        private Transform _from;
        private Transform _to;

        private void Awake() => Unbind();

        /// <summary>Shows the rope from one spool to another and keeps it stretched between them.</summary>
        public void Bind(Transform from, Transform to)
        {
            _from = from;
            _to = to;
            _rope.gameObject.SetActive(true);
            enabled = true;
            LateUpdate();
        }

        /// <summary>Hides the rope (pair taken, level unloaded).</summary>
        public void Unbind()
        {
            _from = null;
            _to = null;
            if (_rope != null)
            {
                _rope.gameObject.SetActive(false);
            }

            enabled = false;
        }

        private void LateUpdate()
        {
            if (_from == null || _to == null)
            {
                return;
            }

            Vector3 a = _from.position + (_from.up * _height);
            Vector3 b = _to.position + (_to.up * _height);
            Vector3 delta = b - a;
            float length = delta.magnitude;
            if (length < MinLength)
            {
                return;
            }

            _rope.SetPositionAndRotation((a + b) * 0.5f, Quaternion.FromToRotation(Vector3.up, delta / length));
            Vector3 parentScale = _rope.parent != null ? _rope.parent.lossyScale : Vector3.one;
            _rope.localScale = new Vector3(_thickness / parentScale.x, length * CylinderHalfLength / parentScale.y, _thickness / parentScale.z);
        }
    }
}
