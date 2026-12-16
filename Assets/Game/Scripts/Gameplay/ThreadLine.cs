using System;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// One spool's yarn thread, drawn as a real round 3D tube (lit by the yarn shader, so it has volume and shading
    /// like spun yarn - not a flat ribbon). Stays attached while the spool pulls cube after cube (Retarget), leaves
    /// the cube through its open side, sags, then runs straight into the spool, slipping in behind the top disc onto the
    /// coil being wound, its twist rolling toward the spool, then snaps
    /// back into the spool when the spool stops. The mesh is rebuilt in place every frame (no allocation) and only
    /// while the thread is visible.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ThreadLine : MonoBehaviour
    {
        private enum Phase
        {
            Idle,
            Growing,
            Attached,
            Retracting
        }

        [Header("Parts")]
        [Tooltip("Filter that receives the tube mesh (built at runtime).")]
        [SerializeField] private MeshFilter _meshFilter;

        [Tooltip("Renderer of the tube. Use the ThreadYarn material (white; the yarn colour comes from vertex colours).")]
        [SerializeField] private MeshRenderer _renderer;

        [Header("Shape")]
        [Tooltip("Rings along the thread. More = smoother bend.")]
        [SerializeField, Range(4, 48)] private int _segments = 24;

        [Tooltip("Vertices around the tube. 6-8 is round enough on a phone.")]
        [SerializeField, Range(3, 16)] private int _sides = 8;

        [Tooltip("Thread thickness (diameter, metres).")]
        [SerializeField, Min(0.001f)] private float _thickness = 0.065f;

        [Tooltip("How loose the thread hangs: multiplies Exit Reach, Drop From Figure and Sway. 0 = pulled taut, a straight line from cube to spool (like the reference); 1 = the full loose curve set below. Small values keep a hint of softness.")]
        [SerializeField, Range(0f, 1f)] private float _slack = 0.12f;

        [Tooltip("How far (fraction of thread length) the thread first comes straight OUT of the cube's open side, so it leaves the figure instead of cutting through other cubes.")]
        [SerializeField, Range(0f, 1f)] private float _exitReach = 0.4f;

        [Tooltip("How far (fraction of thread length) the thread sags down right after leaving the figure.")]
        [SerializeField, Range(0f, 1f)] private float _dropFromFigure = 0.15f;

        [Tooltip("How far (fraction of thread length) the last part of the thread runs in a straight line into the spool. Bigger = straighter, no bend at the spool.")]
        [SerializeField, Range(0f, 1f)] private float _dropIntoSpool = 0.35f;

        [Tooltip("Metres from the spool axis where the thread touches the coil being wound, on the side the thread comes from (the far side, so the top disc hides the join). About the coil's outer radius (0.205).")]
        [SerializeField, Min(0f)] private float _spoolEntryRadius = 0.2f;

        [Tooltip("Gentle sideways sway, metres per metre of thread. Keep tiny so it hangs like yarn, not a snake.")]
        [SerializeField, Min(0f)] private float _sway = 0.025f;

        [Tooltip("Sway speed (cycles per second).")]
        [SerializeField, Min(0f)] private float _swaySpeed = 0.35f;

        [Header("Wind Wave")]
        [Tooltip("Wind wave settings shared by every thread (Data/ThreadWave): size, how many waves, speed and gusts. Empty = no wave.")]
        [SerializeField] private ThreadWaveConfig _wave;

        [Header("Motion")]
        [Tooltip("Seconds (time constant) the thread's end takes to glide to the next cube when the spool moves on, so it slides across the figure instead of jumping. 0 = jump at once. Bigger = softer, but trails further behind fast pulls.")]
        [SerializeField, Min(0f)] private float _followTime = 0.045f;

        [Tooltip("Seconds the thread takes to shoot from the cube down to the spool when a spool starts pulling (tip leads, fast then easing in, like the reference). The spool reacts when it lands. 0 = appears at once.")]
        [SerializeField, Min(0f)] private float _attachDuration = 0.12f;

        [Tooltip("Seconds the loose end takes to snap into the spool.")]
        [SerializeField, Min(0.01f)] private float _retractDuration = 0.16f;

        [Tooltip("How fast the yarn twist rolls toward the spool (texture repeats per second).")]
        [SerializeField] private float _scrollSpeed = 6f;

        [Tooltip("Twist repeats per metre of thread.")]
        [SerializeField, Min(0.01f)] private float _twistPerMetre = 9f;

        private const float TwoPi = Mathf.PI * 2f;
        private const float Half = 0.5f;
        private const float MinLength = 0.0001f;

        private Mesh _mesh;
        private Vector3[] _vertices;
        private Vector3[] _normals;
        private Vector4[] _tangents;
        private Vector2[] _uvs;
        private Color32[] _colors;
        private Vector3[] _centres;
        private float[] _distances;
        private int _ringSize;

        private YarnCube _from;
        private Transform _to;
        private Vector3 _looseEnd;
        private Vector3 _lastFrom;
        private Vector3 _lastExit = Vector3.back;
        private Vector3 _looseExit = Vector3.back;
        private Vector3 _entryDir = Vector3.forward;
        private Transform _space;
        private Vector3 _endLocal;
        private Vector3 _exitLocal;
        private bool _hasEnd;
        private Phase _phase;
        private float _elapsed;
        private float _seed;
        private Action<ThreadLine> _onDone;
        private Action<ThreadLine> _onAttached;

        /// <summary>World direction from the spool axis to where the thread touches the yarn (the spool turns its yarn's end there).</summary>
        public Vector3 EntryDirection => _entryDir;

        private void Awake()
        {
            BuildMesh();
            _renderer.enabled = false;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }

        /// <summary>Attaches the thread between a cube and the spool's entry point.</summary>
        /// <summary>Attaches the thread: it shoots from the cube down to the spool, then onAttached fires (the spool reacts).</summary>
        public void Play(YarnCube from, Transform to, Color color, Action<ThreadLine> onDone, Action<ThreadLine> onAttached)
        {
            _to = to;
            _onDone = onDone;
            _onAttached = onAttached;
            _seed = UnityEngine.Random.value * 10f;
            _elapsed = 0f;
            _phase = _attachDuration > 0f ? Phase.Growing : Phase.Attached;
            _hasEnd = false;
            SetColor(color);
            Retarget(from);
            UpdateTube();
            _renderer.enabled = true;
            enabled = true;
        }

        /// <summary>The spool moves on to the next cube: the thread's end glides there (see Follow Time).</summary>
        public void Retarget(YarnCube from)
        {
            _from = from;
            if (from != null)
            {
                _space = from.transform.parent;
            }
        }

        /// <summary>The spool stopped pulling: the loose end snaps into the spool, then onDone fires.</summary>
        public void Retract()
        {
            if (_phase != Phase.Attached && _phase != Phase.Growing)
            {
                return;
            }

            _looseEnd = _lastFrom;
            _looseExit = _lastExit;
            _from = null;
            _elapsed = 0f;
            _phase = Phase.Retracting;
        }

        /// <summary>Hides at once (level unload). No callback.</summary>
        public void Stop()
        {
            _phase = Phase.Idle;
            enabled = false;
            _renderer.enabled = false;
            _from = null;
            _to = null;
            _space = null;
            _onDone = null;
            _onAttached = null;
        }

        private void LateUpdate()
        {
            if (_phase == Phase.Growing)
            {
                _elapsed += Time.deltaTime;
                if (_elapsed >= _attachDuration)
                {
                    _phase = Phase.Attached;
                    _onAttached?.Invoke(this);
                }
            }
            else if (_phase == Phase.Retracting)
            {
                _elapsed += Time.deltaTime;
                if (_elapsed >= _retractDuration)
                {
                    Action<ThreadLine> done = _onDone;
                    Stop();
                    done?.Invoke(this);
                    return;
                }
            }

            UpdateTube();
        }

        private void BuildMesh()
        {
            _ringSize = _sides + 1;
            int vertexCount = (_segments + 1) * _ringSize;
            _vertices = new Vector3[vertexCount];
            _normals = new Vector3[vertexCount];
            _tangents = new Vector4[vertexCount];
            _uvs = new Vector2[vertexCount];
            _colors = new Color32[vertexCount];
            _centres = new Vector3[_segments + 1];
            _distances = new float[_segments + 1];

            int[] triangles = new int[_segments * _sides * 6];
            int t = 0;
            for (int s = 0; s < _segments; s++)
            {
                for (int k = 0; k < _sides; k++)
                {
                    int a = (s * _ringSize) + k;
                    int b = a + _ringSize;
                    triangles[t++] = a;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = b + 1;
                    triangles[t++] = b;
                }
            }

            _mesh = new Mesh { name = "ThreadTube" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.triangles = triangles;
            _meshFilter.sharedMesh = _mesh;
        }

        /// <summary>Vertex colours are NOT gamma-converted by Unity in a Linear project, so convert here to match materials.</summary>
        private void SetColor(Color color)
        {
            Color32 c = QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
            for (int i = 0; i < _colors.Length; i++)
            {
                _colors[i] = c;
            }

            _mesh.colors32 = _colors;
        }

        private void UpdateTube()
        {
            if (_to == null)
            {
                return;
            }

            ComputeCurve();
            BuildRings();
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.tangents = _tangents;
            _mesh.uv = _uvs;
            _mesh.RecalculateBounds();
        }

        /// <summary>
        /// Centre line: out of the cube's open side, sag, then straight into the spool (cubic Bezier). It touches the
        /// coil being wound on the side it comes from, so it slips in behind the top disc with no bend - like real yarn
        /// pulled taut onto a bobbin.
        /// </summary>
        private void ComputeCurve()
        {
            Vector3 start;
            Vector3 exit;
            float reach = _exitReach * _slack;
            float wave = 1f;
            float reveal = 1f;
            Vector3 end;
            if (_phase == Phase.Retracting)
            {
                end = EntryPoint();
                float t = Mathf.Clamp01(_elapsed / _retractDuration);
                start = Vector3.Lerp(_looseEnd, end, t * t);
                exit = _looseExit;
                reach *= 1f - t;
                wave = 1f - t;
            }
            else
            {
                FollowCube();
                start = _lastFrom;
                exit = _lastExit;
                AimEntry(start);
                end = EntryPoint();
                if (_phase == Phase.Growing)
                {
                    float g = Mathf.Clamp01(_elapsed / _attachDuration);
                    reveal = 1f - ((1f - g) * (1f - g));
                }
            }

            float length = Vector3.Distance(start, end);
            float sway = Mathf.Sin(((Time.time * _swaySpeed) + _seed) * TwoPi) * _sway * _slack * length;
            Vector3 c1 = start + (exit * (reach * length)) + (Vector3.down * (_dropFromFigure * _slack * length)) + (Vector3.right * sway);
            Vector3 c2 = Vector3.Lerp(end, start, _dropIntoSpool) - (Vector3.right * sway);

            Vector3 side = Vector3.Cross(end - start, Vector3.forward);
            side = side.sqrMagnitude > MinLength ? side.normalized : Vector3.right;
            float amplitude = _wave != null ? _wave.Amplitude * wave * Mathf.Min(1f, length) * GustFactor() : 0f;
            float phase = _wave != null ? ((Time.time * _wave.Speed) + _seed) * TwoPi : 0f;

            for (int i = 0; i <= _segments; i++)
            {
                float t = reveal * i / _segments;
                float a = 1f - t;
                Vector3 point = (a * a * a * start) + (3f * a * a * t * c1) + (3f * a * t * t * c2) + (t * t * t * end);
                SetCentre(i, point + (side * WaveOffset(t, phase, amplitude)));
            }
        }

        /// <summary>Sideways offset of a travelling wave; zero at both ends (sin envelope) so the cube and spool ends stay put.</summary>
        private float WaveOffset(float t, float phase, float amplitude)
        {
            if (amplitude <= 0f)
            {
                return 0f;
            }

            float envelope = Mathf.Sin(t * Mathf.PI);
            return envelope * amplitude * Mathf.Sin((t * _wave.Count * TwoPi) - phase);
        }

        /// <summary>Slow breathing of the wave size, so the breeze feels alive instead of a fixed loop.</summary>
        private float GustFactor()
        {
            float gust = (Mathf.Sin(((Time.time * _wave.GustSpeed) + (_seed * Half)) * TwoPi) * Half) + Half;
            return 1f - (_wave.GustStrength * gust);
        }

        /// <summary>The thread touches the coil on the side it comes from (flat direction around the spool axis).</summary>
        private void AimEntry(Vector3 start)
        {
            Vector3 flat = Vector3.ProjectOnPlane(start - _to.position, _to.up);
            if (flat.sqrMagnitude > MinLength)
            {
                _entryDir = flat.normalized;
            }
        }

        private Vector3 EntryPoint() => _to.position + (_entryDir * _spoolEntryRadius);

        private void SetCentre(int index, Vector3 point)
        {
            _distances[index] = index > 0 ? _distances[index - 1] + Vector3.Distance(point, _centres[index - 1]) : 0f;
            _centres[index] = point;
        }

        /// <summary>
        /// Moves the thread's end toward the current cube's open side. Kept in the figure's local space, so it turns
        /// with the figure at once and only the hop from cube to cube is smoothed (it slides, it never jumps).
        /// </summary>
        private void FollowCube()
        {
            if (_from == null)
            {
                return;
            }

            Vector3 targetEnd = ToSpacePoint(_from.ExitPoint);
            Vector3 targetExit = ToSpaceDirection(_from.ExitDirection);
            if (!_hasEnd || _followTime <= 0f)
            {
                _endLocal = targetEnd;
                _exitLocal = targetExit;
                _hasEnd = true;
            }
            else
            {
                float k = 1f - Mathf.Exp(-Time.deltaTime / _followTime);
                _endLocal = Vector3.Lerp(_endLocal, targetEnd, k);
                Vector3 exit = Vector3.Lerp(_exitLocal, targetExit, k);
                _exitLocal = exit.sqrMagnitude > MinLength ? exit.normalized : targetExit;
            }

            _lastFrom = _space != null ? _space.TransformPoint(_endLocal) : _endLocal;
            _lastExit = _space != null ? _space.TransformDirection(_exitLocal) : _exitLocal;
        }

        private Vector3 ToSpacePoint(Vector3 world) => _space != null ? _space.InverseTransformPoint(world) : world;

        private Vector3 ToSpaceDirection(Vector3 world) => _space != null ? _space.InverseTransformDirection(world) : world;

        /// <summary>Puts a ring of vertices around every centre point; normals point out, so lighting makes it round.</summary>
        private void BuildRings()
        {
            float radius = _thickness * Half;
            // The curve is in world space; the mesh lives under this object, which may sit under a moved parent.
            Matrix4x4 toLocal = transform.worldToLocalMatrix;
            float scroll = Time.time * _scrollSpeed;
            float total = _distances[_segments];
            Vector3 previousNormal = Vector3.forward;
            for (int i = 0; i <= _segments; i++)
            {
                Vector3 tangent = i < _segments ? _centres[i + 1] - _centres[i] : _centres[i] - _centres[i - 1];
                tangent = tangent.sqrMagnitude > MinLength ? tangent.normalized : Vector3.down;

                // Keep the ring frame stable along the curve (no twisting flips).
                Vector3 normal = Vector3.ProjectOnPlane(previousNormal, tangent);
                if (normal.sqrMagnitude < MinLength)
                {
                    normal = Vector3.ProjectOnPlane(Vector3.forward, tangent);
                }

                normal.Normalize();
                previousNormal = normal;
                Vector3 binormal = Vector3.Cross(tangent, normal);
                float v = ((total - _distances[i]) * _twistPerMetre) + scroll;

                for (int k = 0; k <= _sides; k++)
                {
                    float around = (float)k / _sides;
                    float angle = around * TwoPi;
                    Vector3 outward = (normal * Mathf.Cos(angle)) + (binormal * Mathf.Sin(angle));
                    int index = (i * _ringSize) + k;
                    Vector3 localTangent = toLocal.MultiplyVector(tangent);
                    _vertices[index] = toLocal.MultiplyPoint3x4(_centres[i] + (outward * radius));
                    _normals[index] = toLocal.MultiplyVector(outward);
                    _tangents[index] = new Vector4(localTangent.x, localTangent.y, localTangent.z, 1f);
                    _uvs[index] = new Vector2(v, around);
                }
            }
        }
    }
}
