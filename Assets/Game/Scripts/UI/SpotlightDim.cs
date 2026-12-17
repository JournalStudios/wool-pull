using System;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// From Sand Truck. Full-screen dim with a soft rounded "spotlight" hole over each highlighted thing (Spotlight Dim
    /// shader). Holes open with a small pop and their glow ring breathes (real time). Taps inside a hole pass through to
    /// the world; taps anywhere else are swallowed. Holes are in root-canvas units. View only, zero allocation per frame.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class SpotlightDim : MonoBehaviour, ICanvasRaycastFilter
    {
        public const int MaxHoles = 4;
        private const float Tau = Mathf.PI * 2f;
        private const float BackOvershoot = 1.70158f;
        private const float Half = 0.5f;

        private static readonly int HoleRectId = Shader.PropertyToID("_HoleRect");
        private static readonly int HoleShapeId = Shader.PropertyToID("_HoleShape");
        private static readonly int HoleCountId = Shader.PropertyToID("_HoleCount");
        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static readonly int PulseId = Shader.PropertyToID("_Pulse");

        [Header("Wiring")]
        [Tooltip("The full-screen dim image (uses the 'ThreadPuzzle/UI/Spotlight Dim' shader - a runtime copy of its material is made).")]
        [SerializeField] private Graphic _graphic;

        [Header("Holes")]
        [Tooltip("Extra room around each highlighted thing, in canvas pixels (1080x1920 reference): X = left / right, Y = top / bottom. Bigger = wider spotlight.")]
        [SerializeField] private Vector2 _padding = new(12f, 4f);

        [Tooltip("Corner roundness of each spotlight, in canvas pixels. Very big = a pill / circle.")]
        [SerializeField, Min(0f)] private float _cornerRadius = 72f;

        [Header("Animation (real time)")]
        [Tooltip("Seconds the dim takes to fade in / out.")]
        [SerializeField, Min(0.01f)] private float _fadeTime = 0.22f;

        [Tooltip("Seconds each spotlight takes to pop open.")]
        [SerializeField, Min(0.01f)] private float _openTime = 0.35f;

        [Tooltip("Glow ring breaths per second.")]
        [SerializeField, Min(0f)] private float _pulseSpeed = 1.1f;

        [Tooltip("Glow brightness at the dimmest point of a breath (0-1; 1 = no breathing).")]
        [SerializeField, Range(0f, 1f)] private float _pulseMin = 0.45f;

        [Tooltip("Spotlight size change during a breath (0.04 = +/-4%).")]
        [SerializeField, Range(0f, 0.2f)] private float _breath = 0.03f;

        private readonly Vector4[] _rects = new Vector4[MaxHoles];
        private readonly Vector4[] _shapes = new Vector4[MaxHoles];
        private Material _material;
        private RectTransform _canvasRect;
        private Action _onClosed;
        private int _holeCount;
        private float _time;
        private float _fade;
        private bool _closing;

        /// <summary>Extra room drawn around each spotlight, in canvas pixels.</summary>
        public Vector2 Padding => _padding;

        /// <summary>Root canvas rect: hole centres are in its local space.</summary>
        public RectTransform CanvasRect
        {
            get
            {
                if (_canvasRect == null && _graphic != null && _graphic.canvas != null)
                {
                    _canvasRect = (RectTransform)_graphic.canvas.rootCanvas.transform;
                }

                return _canvasRect;
            }
        }

        public void Clear() => _holeCount = 0;

        /// <summary>Adds a lit spotlight (centre + half size in canvas units, before padding). Taps inside it reach the world.</summary>
        public void AddHole(Vector2 centre, Vector2 halfSize)
        {
            if (_holeCount >= MaxHoles)
            {
                return;
            }

            _rects[_holeCount] = new Vector4(centre.x, centre.y, halfSize.x + _padding.x, halfSize.y + _padding.y);
            _holeCount++;
        }

        /// <summary>Fades the dim in and pops the holes open.</summary>
        public void Open()
        {
            EnsureMaterial();
            _closing = false;
            _onClosed = null;
            _time = 0f;
            _fade = 0f;
            Push();
        }

        /// <summary>Fades out (taps pass through meanwhile), then calls <paramref name="onClosed"/>.</summary>
        public void Close(Action onClosed)
        {
            _closing = true;
            _onClosed = onClosed;
        }

        private void Update()
        {
            if (_material == null)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            _time += dt;
            float step = dt / _fadeTime;
            _fade = _closing ? Mathf.Max(0f, _fade - step) : Mathf.Min(1f, _fade + step);
            Push();
            if (_closing && _fade <= 0f)
            {
                _closing = false;
                Action done = _onClosed;
                _onClosed = null;
                done?.Invoke();
            }
        }

        private void Push()
        {
            float wave = Half + (Half * Mathf.Sin(_time * _pulseSpeed * Tau));
            float size = 1f + (_breath * (wave - Half) * 2f);
            float open = BackOut(Mathf.Clamp01(_time / _openTime)) * size;
            for (int i = 0; i < _holeCount; i++)
            {
                _shapes[i] = new Vector4(_cornerRadius, open, 0f, 0f);
            }

            _material.SetVectorArray(HoleRectId, _rects);
            _material.SetVectorArray(HoleShapeId, _shapes);
            _material.SetFloat(HoleCountId, _holeCount);
            _material.SetFloat(FadeId, _fade);
            _material.SetFloat(PulseId, Mathf.Lerp(_pulseMin, 1f, wave));
        }

        private static float BackOut(float t)
        {
            float u = t - 1f;
            return 1f + (u * u * (((BackOvershoot + 1f) * u) + BackOvershoot));
        }

        private void EnsureMaterial()
        {
            if (_material != null || _graphic == null)
            {
                return;
            }

            // One copy per dim (made once): the hole arrays must not leak into the shared material asset.
            _material = new Material(_graphic.material);
            _graphic.material = _material;
        }

        /// <summary>Taps inside a hole reach the world; taps on the dim are swallowed.</summary>
        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            if (_closing)
            {
                return false; // fading out after the tap: never block the next one
            }

            if (CanvasRect == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, screenPoint, eventCamera, out Vector2 local))
            {
                return true;
            }

            for (int i = 0; i < _holeCount; i++)
            {
                Vector4 r = _rects[i];
                if (Mathf.Abs(local.x - r.x) <= r.z && Mathf.Abs(local.y - r.y) <= r.w)
                {
                    return false;
                }
            }

            return true;
        }

        private void OnDestroy()
        {
            if (_material != null)
            {
                Destroy(_material);
            }
        }
    }
}
