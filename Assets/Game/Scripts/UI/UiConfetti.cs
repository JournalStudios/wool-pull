using System;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.UI
{
    /// <summary>How one burst of party pieces flies (a confetti cannon, a firework, a star's sparkle).</summary>
    [Serializable]
    public sealed class ConfettiStyle
    {
        [Tooltip("Pieces in one burst. Keep small: every piece is drawn each frame while it lives.")]
        [SerializeField, Range(1, 40)] private int _count = 24;

        [Tooltip("Width of the fan the pieces fly out in, in degrees (360 = all around, like a firework).")]
        [SerializeField, Range(0f, 360f)] private float _spread = 50f;

        [Tooltip("Slowest / fastest start speed, canvas pixels per second.")]
        [SerializeField] private Vector2 _speed = new(900f, 1600f);

        [Tooltip("Pull downward, canvas pixels per second squared. Higher = falls sooner.")]
        [SerializeField, Min(0f)] private float _gravity = 1500f;

        [Tooltip("Air drag per second. Higher = the burst stops sooner and paper floats down slowly.")]
        [SerializeField, Min(0f)] private float _drag = 1.4f;

        [Tooltip("Shortest / longest life of a piece in seconds.")]
        [SerializeField] private Vector2 _life = new(1.8f, 2.8f);

        [Tooltip("Smallest / biggest piece, canvas pixels.")]
        [SerializeField] private Vector2 _size = new(22f, 38f);

        [Tooltip("Fastest turn, degrees per second (each piece picks its own, either way).")]
        [SerializeField, Min(0f)] private float _spin = 360f;

        [Tooltip("Paper flips per second (the piece narrows and widens like it tumbles). 0 = flat, for sparks.")]
        [SerializeField, Min(0f)] private float _flutter = 2.5f;

        [Tooltip("Side-to-side sway while falling, canvas pixels per second. 0 = none.")]
        [SerializeField, Min(0f)] private float _sway = 60f;

        [Tooltip("First piece shape in the strip (0 ribbon, 1 pom-pom, 2 star, 3 streamer).")]
        [SerializeField, Min(0)] private int _firstShape;

        [Tooltip("Last piece shape in the strip (same numbers).")]
        [SerializeField, Min(0)] private int _lastShape = 3;

        [Tooltip("Share of its life at the end over which a piece fades and shrinks away (0.3 = the last 30%).")]
        [SerializeField, Range(0.05f, 1f)] private float _fade = 0.3f;

        public int Count => _count;
        public float Spread => _spread;
        public Vector2 Speed => _speed;
        public float Gravity => _gravity;
        public float Drag => _drag;
        public Vector2 Life => _life;
        public Vector2 Size => _size;
        public float Spin => _spin;
        public float Flutter => _flutter;
        public float Sway => _sway;
        public int FirstShape => _firstShape;
        public int LastShape => _lastShape;
        public float Fade => _fade;
    }

    /// <summary>
    /// Party pieces on a canvas: ONE graphic draws every piece (one mesh, one draw call, a fixed pool, real time). Bursts are
    /// fired with <see cref="Emit"/>; pieces fly, tumble, float down and fade. Costs nothing while no piece is alive.
    /// Put it on its own nested Canvas so its per-frame mesh never rebuilds the rest of the screen.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UiConfetti : MaskableGraphic
    {
        private const float Tau = Mathf.PI * 2f;
        private const float Half = 0.5f;
        private const float MinFlip = 0.18f;
        private const float MaxStep = 1f / 20f;
        private const int QuadCorners = 4;

        [Tooltip("Strip of white piece shapes side by side (yarn_confetti); each piece is tinted.")]
        [SerializeField] private Sprite _pieces;

        [Tooltip("Shapes in the strip.")]
        [SerializeField, Min(1)] private int _shapeCount = 4;

        [Tooltip("Most pieces alive at once; a burst that does not fit is cut short.")]
        [SerializeField, Range(16, 256)] private int _maxPieces = 192;

        private struct Piece
        {
            public Vector2 Position;
            public Vector2 Velocity;
            public float Rotation;
            public float Spin;
            public float Size;
            public float Life;
            public float Age;
            public float Phase;
            public float Flutter;
            public float Sway;
            public float Gravity;
            public float Drag;
            public float Fade;
            public int Shape;
            public Color32 Color;
        }

        private Piece[] _items = Array.Empty<Piece>();
        private int _alive;
        private bool _drawn;

        public override Texture mainTexture => _pieces != null ? _pieces.texture : s_WhiteTexture;

        /// <summary>
        /// Fires one burst from <paramref name="origin"/> (this object's own space) toward <paramref name="direction"/>
        /// (degrees, 90 = up). Each piece takes one of <paramref name="colorCount"/> colours starting at <paramref name="firstColor"/>.
        /// </summary>
        public void Emit(ConfettiStyle style, Vector2 origin, float direction, Color[] colors, int firstColor, int colorCount)
        {
            if (style == null || colors == null || colors.Length == 0)
            {
                return;
            }

            if (_items.Length != _maxPieces)
            {
                _items = new Piece[_maxPieces];
                _alive = 0;
            }

            int lastShape = Mathf.Min(style.LastShape, _shapeCount - 1);
            int firstShape = Mathf.Min(style.FirstShape, lastShape);
            for (int i = 0; i < style.Count && _alive < _items.Length; i++)
            {
                float angle = (direction + UnityEngine.Random.Range(-style.Spread, style.Spread) * Half) * Mathf.Deg2Rad;
                float speed = UnityEngine.Random.Range(style.Speed.x, style.Speed.y);
                Color color = colors[(firstColor + UnityEngine.Random.Range(0, Mathf.Max(1, colorCount))) % colors.Length];
                _items[_alive++] = new Piece
                {
                    Position = origin,
                    Velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                    Rotation = UnityEngine.Random.Range(0f, Tau),
                    Spin = UnityEngine.Random.Range(-style.Spin, style.Spin) * Mathf.Deg2Rad,
                    Size = UnityEngine.Random.Range(style.Size.x, style.Size.y),
                    Life = UnityEngine.Random.Range(style.Life.x, style.Life.y),
                    Phase = UnityEngine.Random.Range(0f, Tau),
                    Flutter = style.Flutter * Tau * UnityEngine.Random.Range(0.7f, 1.3f),
                    Sway = style.Sway,
                    Gravity = style.Gravity,
                    Drag = style.Drag,
                    Fade = style.Fade,
                    Shape = UnityEngine.Random.Range(firstShape, lastShape + 1),
                    Color = color
                };
            }

            SetVerticesDirty();
        }

        /// <summary>Every piece gone at once (screen closed).</summary>
        public void Clear()
        {
            _alive = 0;
            SetVerticesDirty();
        }

        private void Update()
        {
            if (_alive == 0)
            {
                return;
            }

            float step = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            for (int i = _alive - 1; i >= 0; i--)
            {
                ref Piece piece = ref _items[i];
                piece.Age += step;
                if (piece.Age >= piece.Life)
                {
                    _items[i] = _items[--_alive];
                    continue;
                }

                piece.Velocity *= Mathf.Exp(-piece.Drag * step);
                piece.Velocity.y -= piece.Gravity * step;
                piece.Phase += piece.Flutter * step;
                piece.Position += piece.Velocity * step;
                piece.Position.x += Mathf.Sin(piece.Phase * Half) * piece.Sway * step;
                piece.Rotation += piece.Spin * step;
            }

            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            _drawn = _alive > 0;
            float cell = 1f / _shapeCount;
            for (int i = 0; i < _alive; i++)
            {
                ref Piece piece = ref _items[i];
                float left = Mathf.Clamp01((piece.Life - piece.Age) / (piece.Life * piece.Fade));
                float half = piece.Size * Half * Mathf.Lerp(0.6f, 1f, left);
                float flip = piece.Flutter > 0f ? Mathf.Max(MinFlip, Mathf.Abs(Mathf.Cos(piece.Phase))) : 1f;
                float cos = Mathf.Cos(piece.Rotation);
                float sin = Mathf.Sin(piece.Rotation);
                Vector2 right = new Vector2(cos, sin) * (half * flip);
                Vector2 up = new Vector2(-sin, cos) * half;
                Color32 color = piece.Color;
                color.a = (byte)(color.a * left);
                float u = piece.Shape * cell;
                int first = i * QuadCorners;
                vh.AddVert(piece.Position - right - up, color, new Vector4(u, 0f));
                vh.AddVert(piece.Position - right + up, color, new Vector4(u, 1f));
                vh.AddVert(piece.Position + right + up, color, new Vector4(u + cell, 1f));
                vh.AddVert(piece.Position + right - up, color, new Vector4(u + cell, 0f));
                vh.AddTriangle(first, first + 1, first + 2);
                vh.AddTriangle(first + 2, first + 3, first);
            }
        }

        protected override void OnDisable()
        {
            _alive = 0;
            base.OnDisable();
        }
    }
}
