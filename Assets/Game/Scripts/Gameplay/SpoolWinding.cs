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

        [Tooltip("Double colour spools only: filter for the LOWER band of the strand (the second colour). Same spiral, its own copy.")]
        [SerializeField] private MeshFilter _secondFilter;

        [Tooltip("Double colour spools only: renderer of the lower band (second colour's yarn). Off on normal spools.")]
        [SerializeField] private MeshRenderer _secondRenderer;

        [Header("Spirals")]
        [Tooltip("Yarn spirals to choose from, smallest Min Count first. The spool turns once per turn of its spiral while it fills, so a spiral with more turns = faster rolling. Big spools use one with more turns, otherwise they roll slowly; small ones already roll fast.")]
        [SerializeField] private YarnSpiral[] _spirals;

        [Header("Roll")]
        [Tooltip("Seconds the yarn's end takes to follow the thread when the figure turns and the thread comes from another side.")]
        [SerializeField, Min(0.01f)] private float _followTime = 0.1f;

        [Tooltip("Double colour spools: seconds the spool takes to turn the other band's yarn end under the thread when it switches colour.")]
        [SerializeField, Min(0.01f)] private float _switchTime = 0.12f;

        private const float FullTurn = 360f;
        private const float MinDuration = 0.01f;
        private const float SettledAngle = 0.5f;
        private const int Bands = 2;
        private const int Upper = 0;
        private const int Lower = 1;

        private readonly int[] _capacity = new int[Bands];
        private readonly int[] _filled = new int[Bands];
        private readonly int[] _reserved = new int[Bands];
        private readonly float[] _wound = new float[Bands];
        private readonly int[] _shown = { -1, -1 };
        private Mesh[] _meshes;
        private Mesh[] _secondMeshes;
        private Mesh _mesh;
        private Mesh _secondMesh;
        private YarnSpiral _spiral;
        private int _indicesPerStep;
        private int _steps;
        private int _total = 1;
        private int _active;
        private float _cubesPerSecond = 1f;
        private float _entryYaw;
        private float _switchYaw;
        private bool _hasEntry;
        private bool _isRolling;
        private ThreadLine _thread;

        private void OnDestroy()
        {
            DestroyCopies(_meshes);
            DestroyCopies(_secondMeshes);
        }

        private static void DestroyCopies(Mesh[] meshes)
        {
            if (meshes == null)
            {
                return;
            }

            for (int i = 0; i < meshes.Length; i++)
            {
                if (meshes[i] != null)
                {
                    Destroy(meshes[i]);
                }
            }
        }

        /// <summary>Empty spool again (pooled spools are reused).</summary>
        public void ResetYarn(int capacity, Material yarnMaterial) => ResetYarn(capacity, yarnMaterial, 0, null);

        /// <summary>
        /// Empty spool again. A double colour spool (secondCapacity > 0) winds its first colour in the UPPER band of the
        /// strand and its second colour in the LOWER band; each band grows with its own cubes.
        /// </summary>
        public void ResetYarn(int capacity, Material yarnMaterial, int secondCapacity, Material secondMaterial)
        {
            bool duo = secondCapacity > 0 && _secondRenderer != null && _secondFilter != null;
            _capacity[Upper] = Mathf.Max(0, capacity);
            _capacity[Lower] = duo ? secondCapacity : 0;
            _total = Mathf.Max(1, _capacity[Upper] + _capacity[Lower]);
            ChooseSpiral(_total, duo);
            _yarnRenderer.sharedMaterial = yarnMaterial;
            if (_secondRenderer != null)
            {
                _secondRenderer.enabled = false;
                if (duo)
                {
                    _secondRenderer.sharedMaterial = secondMaterial;
                }
            }

            for (int b = 0; b < Bands; b++)
            {
                _filled[b] = 0;
                _reserved[b] = 0;
                _wound[b] = 0f;
            }

            _active = Upper;
            _entryYaw = 0f;
            _switchYaw = 0f;
            _hasEntry = false;
            _isRolling = false;
            _thread = null;
            Apply();
            enabled = false;
        }

        /// <summary>Cubes landed / on their way for one band (0 = the only / first colour, 1 = a double spool's second colour).</summary>
        public void SetProgress(int band, int filled, int reserved)
        {
            _filled[band] = filled;
            _reserved[band] = reserved;
        }

        /// <summary>
        /// A cube of this band starts to unravel (takes cubeDuration seconds): keep rolling. When a double spool switches
        /// band, it turns quickly so the other band's yarn end comes under the thread (no jump).
        /// </summary>
        public void Roll(int band, float cubeDuration)
        {
            if (band != _active)
            {
                float before = Turned();
                _active = band;
                _switchYaw = Mathf.DeltaAngle(0f, _switchYaw + ((Turned() - before) * FullTurn));
            }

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
            bool behind = false;
            for (int b = 0; b < Bands; b++)
            {
                float step = b == _active ? _cubesPerSecond * deltaTime : float.MaxValue;
                _wound[b] = Mathf.Clamp(_wound[b] + step, Mathf.Max(_filled[b], _wound[b]), Mathf.Max(_reserved[b], _wound[b]));
                behind |= _wound[b] < _filled[b];
            }

            _switchYaw *= Mathf.Exp(-deltaTime / _switchTime);
            FollowThread(deltaTime);
            Apply();
            enabled = _isRolling || behind || Mathf.Abs(_switchYaw) > SettledAngle;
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

        /// <summary>Turns of the strand down to the end of the band being filled (the lower band starts below the upper one).</summary>
        private float Turned()
        {
            float start = _active == Lower ? _capacity[Upper] : 0f;
            return Mathf.Clamp01((start + _wound[_active]) / _total) * _spiral.Turns;
        }

        /// <summary>Shows each band up to its end, puts the thread's touch point at the active band's end and turns the spool under it.</summary>
        private void Apply()
        {
            int upperSteps = Mathf.RoundToInt(_capacity[Upper] / (float)_total * _steps);
            ShowSteps(_yarnRenderer, _mesh, Upper, 0, Mathf.Min(upperSteps, Mathf.CeilToInt(_wound[Upper] / _total * _steps)));
            if (_secondMesh != null && _capacity[Lower] > 0)
            {
                ShowSteps(_secondRenderer, _secondMesh, Lower, upperSteps, Mathf.Min(_steps - upperSteps, Mathf.CeilToInt(_wound[Lower] / _total * _steps)));
            }

            float turned = Turned();
            float height = _spinRoot.localPosition.y + _spiral.TopHeight - (turned * _spiral.TurnHeight);
            _pullPoint.SetLocalPositionAndRotation(new Vector3(0f, height, 0f), Quaternion.identity);
            // The mesh starts at +Z and runs clockwise seen from above; turning the spool the other way keeps its end in place.
            // Only around its own axis (Y): the spool never tilts, leans or wobbles (the developer's choice).
            _spinRoot.localRotation = Quaternion.Euler(0f, _entryYaw - (turned * FullTurn) + _switchYaw, 0f);
        }

        private void ShowSteps(MeshRenderer renderer, Mesh mesh, int band, int firstStep, int steps)
        {
            if (steps == _shown[band])
            {
                return;
            }

            _shown[band] = steps;
            renderer.enabled = steps > 0;
            SubMeshDescriptor part = new(firstStep * _indicesPerStep, steps * _indicesPerStep)
            {
                bounds = mesh.bounds,
                firstVertex = 0,
                vertexCount = mesh.vertexCount
            };
            mesh.SetSubMesh(0, part, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers);
        }

        /// <summary>
        /// Picks the spiral for this cube count. Each spool keeps its own copy (made once per pooled spool): only the index
        /// count changes while winding, no vertex upload.
        /// </summary>
        private void ChooseSpiral(int capacity, bool duo)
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
            _secondMesh = null;
            if (duo)
            {
                _secondMeshes ??= new Mesh[_spirals.Length];
                if (_secondMeshes[chosen] == null)
                {
                    _secondMeshes[chosen] = Instantiate(_spirals[chosen].Mesh); // its own copy: each band has its own visible range
                }

                _secondMesh = _secondMeshes[chosen];
                _secondFilter.sharedMesh = _secondMesh;
            }

            _shown[Upper] = -1;
            _shown[Lower] = -1;
        }
    }
}
