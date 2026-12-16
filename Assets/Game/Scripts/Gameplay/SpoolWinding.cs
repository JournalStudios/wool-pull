using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// The yarn on a spool and the spool's roll. The yarn is ONE spiral strand from the top disc down; while cubes unravel
    /// the spool turns and exactly as much of the strand shows as it has turned, so the end of the strand always stays
    /// under the thread: the spool visibly rolls the yarn onto itself. Sleeps (no Update) when nothing turns.
    /// </summary>
    public sealed class SpoolWinding : MonoBehaviour
    {
        /// <summary>One spiral mesh and its measures (SpoolWindingBuilder writes both, they must match).</summary>
        [Serializable]
        private struct YarnSpiral
        {
            [Tooltip("Spools with at least this many cubes use this spiral (the last one that fits wins).")]
            public int MinCount;

            [Tooltip("The whole strand of a full spool, triangles from the top down.")]
            public Mesh Mesh;

            [Tooltip("Full turns in the mesh = turns the spool makes while it fills.")]
            public int Turns;

            [Tooltip("Mesh steps in one turn. Must match the mesh, otherwise the yarn ends in a torn edge.")]
            public int StepsPerTurn;

            [Tooltip("Height (metres, spool space) where the yarn starts, under the top disc.")]
            public float TopHeight;

            [Tooltip("Metres the yarn moves down per turn on average.")]
            public float TurnHeight;
        }

        [Header("Parts")]
        [Tooltip("Turning part of the spool (body + yarn). Only its local rotation is changed.")]
        [SerializeField] private Transform _spinRoot;

        [Tooltip("Spool axis point at the height of the yarn's end (moved by code). The thread touches the yarn there.")]
        [SerializeField] private Transform _pullPoint;

        [Tooltip("Filter with the full yarn spiral (YarnSpiral mesh). Each spool shows its own part of it.")]
        [SerializeField] private MeshFilter _yarnFilter;

        [Tooltip("Renderer of the yarn spiral. Off while the spool is empty.")]
        [SerializeField] private MeshRenderer _yarnRenderer;

        [Header("Spirals")]
        [Tooltip("Yarn spirals to choose from, smallest Min Count first. The spool turns once per turn of its spiral while it fills, so a spiral with more turns = faster rolling. Big spools use one with more turns, otherwise they roll slowly; small ones already roll fast.")]
        [SerializeField] private YarnSpiral[] _spirals;

        [Header("Roll")]
        [Tooltip("Seconds the yarn's end takes to follow the thread when the figure turns and the thread comes from another side.")]
        [SerializeField, Min(0.01f)] private float _followTime = 0.1f;

        private const float FullTurn = 360f;
        private const float MinDuration = 0.01f;

        private Mesh[] _meshes;
        private Mesh _mesh;
        private YarnSpiral _spiral;
        private int _indicesPerStep;
        private int _steps;
        private int _shownSteps = -1;
        private int _capacity = 1;
        private int _filled;
        private int _reserved;
        private float _wound;
        private float _cubesPerSecond = 1f;
        private float _entryYaw;
        private bool _hasEntry;
        private bool _isRolling;
        private ThreadLine _thread;

        private void OnDestroy()
        {
            if (_meshes == null)
            {
                return;
            }

            for (int i = 0; i < _meshes.Length; i++)
            {
                if (_meshes[i] != null)
                {
                    Destroy(_meshes[i]);
                }
            }
        }

        /// <summary>Empty spool again (pooled spools are reused).</summary>
        public void ResetYarn(int capacity, Material yarnMaterial)
        {
            ChooseSpiral(capacity);
            _yarnRenderer.sharedMaterial = yarnMaterial;
            _capacity = Mathf.Max(1, capacity);
            _filled = 0;
            _reserved = 0;
            _wound = 0f;
            _entryYaw = 0f;
            _hasEntry = false;
            _isRolling = false;
            _thread = null;
            Apply();
            enabled = false;
        }

        /// <summary>Cubes landed / on their way: the yarn never shows less than landed, never more than on its way.</summary>
        public void SetProgress(int filled, int reserved)
        {
            _filled = filled;
            _reserved = reserved;
        }

        /// <summary>A cube starts to unravel (takes cubeDuration seconds): keep rolling.</summary>
        public void Roll(float cubeDuration)
        {
            _cubesPerSecond = 1f / Mathf.Max(cubeDuration, MinDuration);
            _isRolling = true;
            enabled = true;
        }

        /// <summary>The thread that feeds this spool (null = none). The yarn's end stays on the side it comes from.</summary>
        public void SetThread(ThreadLine thread) => _thread = thread;

        /// <summary>Nothing to pull: the roll stops where it is.</summary>
        public void Stop() => _isRolling = false;

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _wound = Mathf.Clamp(_wound + (_cubesPerSecond * deltaTime), Mathf.Max(_filled, _wound), Mathf.Max(_reserved, _wound));
            FollowThread(deltaTime);
            Apply();
            enabled = _isRolling || _wound < _filled;
        }

        /// <summary>Turns the yarn's end (smoothly) to the side the thread comes from. The first time it goes there at once: the spool is still bare.</summary>
        private void FollowThread(float deltaTime)
        {
            if (_thread == null)
            {
                return;
            }

            Vector3 side = _spinRoot.parent.InverseTransformDirection(_thread.EntryDirection);
            float yaw = Mathf.Atan2(side.x, side.z) * Mathf.Rad2Deg;
            _entryYaw = _hasEntry ? Mathf.LerpAngle(_entryYaw, yaw, 1f - Mathf.Exp(-deltaTime / _followTime)) : yaw;
            _hasEntry = true;
        }

        /// <summary>Shows the strand up to its end, puts the thread's touch point there and turns the spool under it.</summary>
        private void Apply()
        {
            float share = Mathf.Clamp01(_wound / _capacity);
            float turned = share * _spiral.Turns;
            ShowSteps(Mathf.CeilToInt(share * _steps));

            float height = _spinRoot.localPosition.y + _spiral.TopHeight - (turned * _spiral.TurnHeight);
            _pullPoint.SetLocalPositionAndRotation(new Vector3(0f, height, 0f), Quaternion.identity);

            // The mesh starts at +Z and runs clockwise seen from above; turning the spool the other way keeps its end in place.
            // Only around its own axis (Y): the spool never tilts, leans or wobbles (the developer's choice).
            _spinRoot.localRotation = Quaternion.Euler(0f, _entryYaw - (turned * FullTurn), 0f);
        }

        private void ShowSteps(int steps)
        {
            if (steps == _shownSteps)
            {
                return;
            }

            _shownSteps = steps;
            _yarnRenderer.enabled = steps > 0;
            SubMeshDescriptor part = new(0, steps * _indicesPerStep)
            {
                bounds = _mesh.bounds,
                firstVertex = 0,
                vertexCount = _mesh.vertexCount
            };
            _mesh.SetSubMesh(0, part, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
        }

        /// <summary>
        /// Picks the spiral for this cube count. Each spool keeps its own copy (made once per pooled spool): only the index
        /// count changes while winding, no vertex upload.
        /// </summary>
        private void ChooseSpiral(int capacity)
        {
            int chosen = 0;
            for (int i = 1; i < _spirals.Length; i++)
            {
                if (capacity >= _spirals[i].MinCount)
                {
                    chosen = i;
                }
            }

            _meshes ??= new Mesh[_spirals.Length];
            if (_meshes[chosen] == null)
            {
                _meshes[chosen] = Instantiate(_spirals[chosen].Mesh);
            }

            _spiral = _spirals[chosen];
            _steps = _spiral.Turns * _spiral.StepsPerTurn;
            _indicesPerStep = (int)_spiral.Mesh.GetIndexCount(0) / _steps;
            _mesh = _meshes[chosen];
            _yarnFilter.sharedMesh = _mesh;
            _shownSteps = -1;
        }
    }
}
