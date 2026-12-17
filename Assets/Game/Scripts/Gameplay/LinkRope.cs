using System;
using DG.Tweening;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// The rope between two linked spools, tied to the plunger on each (same rope as Sand Truck's connected trucks). A small
    /// Verlet rope hangs and swings as the spools move; it is drawn as two twisted halves, each in its own spool's colour,
    /// so when it snaps the middle simply opens and both halves shrink into their plungers. Lives on the LEFT spool of the
    /// pair. Zero allocation per frame; sleeps while nothing moves.
    /// </summary>
    public sealed class LinkRope : MonoBehaviour
    {
        [Header("Parts")]
        [Tooltip("Mesh of the half tied to the left spool.")]
        [SerializeField] private MeshFilter _meshA;

        [Tooltip("Renderer of the half tied to the left spool (gets its colour).")]
        [SerializeField] private MeshRenderer _rendererA;

        [Tooltip("Mesh of the half tied to the right spool.")]
        [SerializeField] private MeshFilter _meshB;

        [Tooltip("Renderer of the half tied to the right spool (gets its colour).")]
        [SerializeField] private MeshRenderer _rendererB;

        [Header("Rope")]
        [Tooltip("Rope length = distance between the two plungers x this. 1 = pulled straight, ~1.1 hangs in a soft curve.")]
        [SerializeField, Min(1f)] private float _slack = 1.16f;

        [Tooltip("Deepest the rope may hang below the straight line (metres), however far apart the spools are.")]
        [SerializeField, Min(0f)] private float _maxSag = 0.14f;

        [Tooltip("Ropes longer than this (metres) hang less and less, so a rope to a far spool passes above the ones in between.")]
        [SerializeField, Min(0.01f)] private float _fullSagLength = 0.55f;

        [Tooltip("Seconds the rope length takes to follow a new distance. A little lag gives a stretch-and-settle jiggle.")]
        [SerializeField, Min(0f)] private float _lengthFollowTime = 0.12f;

        [Tooltip("Simulation points per half (more = smoother swing, a bit more CPU).")]
        [SerializeField, Range(3, 12)] private int _particlesPerHalf = 6;

        [Header("Swing")]
        [Tooltip("Gravity pulling the rope down (m/s2).")]
        [SerializeField] private float _gravity = 9.81f;

        [Tooltip("Speed kept per step. Higher = swings longer.")]
        [SerializeField, Range(0.8f, 1f)] private float _damping = 0.94f;

        [Tooltip("Correction passes per frame. Higher = stiffer, less stretchy.")]
        [SerializeField, Range(1, 16)] private int _iterations = 8;

        [Tooltip("Bending stiffness. Higher = smooth curve, low = it kinks like a chain.")]
        [SerializeField, Range(0f, 1f)] private float _bendStiffness = 0.6f;

        [Header("Look")]
        [Tooltip("Strands twisted around each other. 3 = real rope.")]
        [SerializeField, Range(2, 4)] private int _strands = 3;

        [Tooltip("Radius of one strand (metres).")]
        [SerializeField, Min(0.002f)] private float _strandRadius = 0.0165f;

        [Tooltip("How far each strand winds out from the middle (metres); about 1.15 x Strand Radius.")]
        [SerializeField, Min(0f)] private float _helixRadius = 0.019f;

        [Tooltip("Metres of rope per full twist. Smaller = tighter.")]
        [SerializeField, Min(0.02f)] private float _twistLength = 0.15f;

        [Tooltip("Sides around one strand.")]
        [SerializeField, Range(3, 10)] private int _sides = 6;

        [Tooltip("Smoothing steps between two simulation points.")]
        [SerializeField, Range(1, 6)] private int _smoothSteps = 3;

        [Tooltip("How much the rope colours are lifted toward white (0 = exact spool colour).")]
        [SerializeField, Range(0f, 1f)] private float _lighten = 0.12f;

        [Tooltip("Brightness of the rope colours (the scene light makes it brighter than the spools; 1 = unchanged).")]
        [SerializeField, Range(0.3f, 1f)] private float _brightness = 0.8f;

        [Header("Tug and snap")]
        [Tooltip("Kick of the rope when a linked spool can't go (metres per step).")]
        [SerializeField] private float _tugKick = 0.02f;

        [Tooltip("Upward flick of the two broken ends (metres per step).")]
        [SerializeField] private float _snapKick = 0.03f;

        [Tooltip("Seconds between the break and the halves starting to shrink.")]
        [SerializeField, Min(0f)] private float _breakPause = 0.08f;

        [Tooltip("Seconds each half takes to shrink into its plunger.")]
        [SerializeField, Min(0.01f)] private float _shrinkTime = 0.3f;

        private const float MaxStep = 1f / 30f;
        private const float MinDistance = 0.0001f;
        private const float MinVisibleLength = 0.01f;
        private const float HalfWay = 0.5f;
        private const float JoinOverlap = 0.004f; // metres each half reaches past the middle, so no gap shows between the two colours
        private const float SagLengthFactor = 8f / 3f;
        private const float SleepMotionSq = 0.0003f * 0.0003f;
        private const int SleepAfterFrames = 20;
        private const int SettleSteps = 60;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Vector3[] _position = Array.Empty<Vector3>();
        private Vector3[] _previous = Array.Empty<Vector3>();
        private Vector3[] _path = Array.Empty<Vector3>();
        private float[] _pathTwist = Array.Empty<float>();
        private MaterialPropertyBlock _colorBlock;
        private RopeTube _tubeA;
        private RopeTube _tubeB;
        private LinkPlunger _a;
        private LinkPlunger _b;
        private Tween _snapTween;
        private TweenCallback _finishSnap;
        private Vector3 _lastAnchorA;
        private Vector3 _lastAnchorB;
        private int _count;
        private int _half;
        private int _stillFrames;
        private float _segment;
        private float _retract;
        private bool _cut;

        public bool IsTied => _a != null && !_cut;

        private void OnDestroy()
        {
            _snapTween?.Kill();
            if (_tubeA != null)
            {
                Destroy(_tubeA.Mesh);
                Destroy(_tubeB.Mesh);
            }
        }

        /// <summary>Ties the rope between two plungers, already hanging at rest.</summary>
        public void Bind(LinkPlunger a, LinkPlunger b, Color colorA, Color colorB)
        {
            _snapTween?.Kill();
            _a = a;
            _b = b;
            _cut = false;
            _retract = 0f;
            EnsureBuffers();
            Paint(_rendererA, _a, RopeColor(colorA));
            Paint(_rendererB, _b, RopeColor(colorB));

            Vector3 from = _a.TiePoint;
            Vector3 to = _b.TiePoint;
            _segment = TargetSegment(from, to);
            for (int i = 0; i < _count; i++)
            {
                _position[i] = Vector3.Lerp(from, to, i / (float)(_count - 1));
                _previous[i] = _position[i];
            }

            for (int i = 0; i < SettleSteps; i++)
            {
                Simulate(MaxStep);
            }

            SetVisible(true);
            Wake();
            Draw();
        }

        /// <summary>Gone at once, plungers too (pool, level unloaded).</summary>
        public void Unbind()
        {
            _snapTween?.Kill();
            if (_a != null)
            {
                _a.Hide(false);
                _b.Hide(false);
            }

            Clear();
        }

        /// <summary>A linked spool was refused: the rope jiggles (physics, so spam never stacks).</summary>
        public void Tug()
        {
            if (!IsTied)
            {
                return;
            }

            Wake();
            for (int i = 1; i < _count - 1; i++)
            {
                _previous[i] -= Vector3.up * (_tugKick * Mathf.Sin(Mathf.PI * i / (_count - 1)));
            }
        }

        /// <summary>The pair reached the rack: the rope breaks in the middle, each half shrinks into its plunger, the plungers pop off.</summary>
        public void Snap()
        {
            if (!IsTied)
            {
                return;
            }

            _cut = true;
            Wake();
            _previous[_half - 1] -= Vector3.up * _snapKick;
            _previous[_half] -= Vector3.up * _snapKick;
            _finishSnap ??= FinishSnap;
            _snapTween = DOVirtual.Float(0f, 1f, _shrinkTime, SetRetract).SetDelay(_breakPause).SetEase(Ease.InQuad).OnComplete(_finishSnap);
        }

        private void SetRetract(float value) => _retract = value;

        private void FinishSnap()
        {
            _a.Hide(true);
            _b.Hide(true);
            Clear();
        }

        private void Clear()
        {
            _a = null;
            _b = null;
            _cut = false;
            SetVisible(false);
            enabled = false;
        }

        private void SetVisible(bool value)
        {
            _rendererA.enabled = value;
            _rendererB.enabled = value;
        }

        private void Paint(MeshRenderer half, LinkPlunger plunger, Color color)
        {
            _colorBlock ??= new MaterialPropertyBlock();
            _colorBlock.SetColor(BaseColorId, color);
            half.SetPropertyBlock(_colorBlock);
            plunger.PaintKnot(_colorBlock);
        }

        private Color RopeColor(Color spool)
        {
            Color color = Color.Lerp(spool, Color.white, _lighten) * _brightness;
            color.a = 1f;
            return color;
        }

        private void Wake()
        {
            enabled = true;
            _stillFrames = 0;
        }

        private void LateUpdate()
        {
            if (_a == null)
            {
                enabled = false;
                return;
            }

            // Settled: nothing is simulated or drawn until a spool moves (compared with where the rope was last drawn).
            bool moved = _cut || (_a.TiePoint - _lastAnchorA).sqrMagnitude > SleepMotionSq || (_b.TiePoint - _lastAnchorB).sqrMagnitude > SleepMotionSq;
            if (moved)
            {
                _stillFrames = 0;
            }
            else if (_stillFrames >= SleepAfterFrames)
            {
                return;
            }

            float step = Mathf.Min(Time.deltaTime, MaxStep);
            if (step > 0f)
            {
                if (!_cut)
                {
                    FollowLength(step);
                }

                Simulate(step);
            }

            Pin();
            Draw();
            _stillFrames = MaxMotionSq() > SleepMotionSq ? 0 : _stillFrames + 1;
        }

        private float MaxMotionSq()
        {
            float max = 0f;
            for (int i = 1; i < _count - 1; i++)
            {
                max = Mathf.Max(max, (_position[i] - _previous[i]).sqrMagnitude);
            }

            return max;
        }

        private void Simulate(float step)
        {
            Vector3 fall = Vector3.down * (_gravity * step * step);
            for (int i = 1; i < _count - 1; i++)
            {
                Vector3 current = _position[i];
                _position[i] = current + ((current - _previous[i]) * _damping) + fall;
                _previous[i] = current;
            }

            for (int pass = 0; pass < _iterations; pass++)
            {
                Pin();
                for (int i = 0; i < _count - 1; i++)
                {
                    if (!_cut || i != _half - 1)
                    {
                        Satisfy(i, i + 1, _segment, 1f);
                    }
                }

                // Every second point keeps (almost) two segments apart, so the rope stays a smooth curve.
                for (int i = 0; i < _count - 2; i++)
                {
                    if (!_cut || (i != _half - 2 && i != _half - 1))
                    {
                        Satisfy(i, i + 2, _segment * 2f, _bendStiffness);
                    }
                }
            }
        }

        private void FollowLength(float step)
        {
            float target = TargetSegment(_a.TiePoint, _b.TiePoint);
            _segment = _lengthFollowTime > 0f ? Mathf.Lerp(_segment, target, 1f - Mathf.Exp(-step / _lengthFollowTime)) : target;
        }

        /// <summary>A rope of span d with extra length e dips about sqrt(3de/8): the extra is capped so it never hangs deeper than Max Sag.</summary>
        private float TargetSegment(Vector3 from, Vector3 to)
        {
            float distance = Mathf.Max(Vector3.Distance(from, to), MinDistance);
            float sag = _maxSag * Mathf.Min(1f, _fullSagLength / distance);
            float extra = Mathf.Min(distance * (_slack - 1f), SagLengthFactor * sag * sag / distance);
            return (distance + extra) / (_count - 1);
        }

        private void Satisfy(int i, int j, float rest, float stiffness)
        {
            Vector3 delta = _position[j] - _position[i];
            float distance = delta.magnitude;
            if (distance < MinDistance)
            {
                return;
            }

            Vector3 correction = delta * ((distance - rest) / distance * stiffness);
            if (i == 0)
            {
                _position[j] -= correction;
            }
            else if (j == _count - 1)
            {
                _position[i] += correction;
            }
            else
            {
                _position[i] += correction * HalfWay;
                _position[j] -= correction * HalfWay;
            }
        }

        private void Pin()
        {
            _position[0] = _a.TiePoint;
            _position[_count - 1] = _b.TiePoint;
        }

        private void Draw()
        {
            _lastAnchorA = _a.TiePoint;
            _lastAnchorB = _b.TiePoint;
            float keep = 1f - _retract;
            int last = _count - 1;
            Vector3 middle = (_position[_half - 1] + _position[_half]) * HalfWay;
            float middleTwist = (_half - HalfWay) * _segment;
            Vector3 overlap = (_position[_half] - _position[_half - 1]).normalized * JoinOverlap;

            DrawHalf(_tubeA, _rendererA, 0, 1, _half - 1, middle + overlap, keep, 0f, middleTwist, false);
            DrawHalf(_tubeB, _rendererB, last, -1, _half, middle - overlap, keep, last * _segment, middleTwist, true);
        }

        /// <summary>One half from its plunger to the middle (or, once broken, only the part that has not shrunk yet).</summary>
        private void DrawHalf(RopeTube tube, MeshRenderer half, int start, int direction, int end, Vector3 middle, float keep, float startTwist,
            float middleTwist, bool reversed)
        {
            float length = 0f;
            for (int i = start; i != end; i += direction)
            {
                length += Vector3.Distance(_position[i], _position[i + direction]);
            }

            if (!_cut)
            {
                length += Vector3.Distance(_position[end], middle);
            }

            length *= keep;
            bool visible = length > MinVisibleLength;
            half.enabled = visible;
            if (!visible)
            {
                return;
            }

            Transform space = half.transform;
            for (int k = 0; k <= _half; k++)
            {
                float share = (float)k / _half;
                int slot = reversed ? _half - k : k;
                _path[slot] = space.InverseTransformPoint(PointAlong(start, direction, end, middle, length * share));
                _pathTwist[slot] = Mathf.Lerp(startTwist, middleTwist, share * keep);
            }

            tube.Build(_path, _pathTwist, _strandRadius, _helixRadius, _twistLength);
        }

        private Vector3 PointAlong(int start, int direction, int end, Vector3 middle, float distance)
        {
            for (int i = start; i != end; i += direction)
            {
                float link = Vector3.Distance(_position[i], _position[i + direction]);
                if (distance <= link)
                {
                    return link > MinDistance ? Vector3.Lerp(_position[i], _position[i + direction], distance / link) : _position[i];
                }

                distance -= link;
            }

            return _cut ? _position[end] : Vector3.MoveTowards(_position[end], middle, distance);
        }

        private void EnsureBuffers()
        {
            if (_tubeA != null)
            {
                return;
            }

            _half = _particlesPerHalf;
            _count = _half * 2;
            _position = new Vector3[_count];
            _previous = new Vector3[_count];
            _path = new Vector3[_half + 1];
            _pathTwist = new float[_half + 1];
            _tubeA = new RopeTube(_half + 1, _smoothSteps, _sides, _strands);
            _tubeB = new RopeTube(_half + 1, _smoothSteps, _sides, _strands);
            _meshA.sharedMesh = _tubeA.Mesh;
            _meshB.sharedMesh = _tubeB.Mesh;
        }
    }
}
