using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Double colour spool (from Level 40, like Sand Truck's duo truck): the bobbin is split down the middle - LEFT half
    /// the first colour, RIGHT half the second - and it takes cubes of BOTH colours, half its count each, in any order.
    /// Its yarn winds in two bands: the first colour in the upper band, the second in the lower one. The badge shows
    /// both halves added together; it pops when both halves are full.
    /// </summary>
    public sealed partial class Spool
    {
        [Header("Double colour")]
        [Tooltip("Filter of the spool body (the bobbin). A double colour spool swaps in the split bobbin below, a normal one gets its own mesh back.")]
        [SerializeField] private MeshFilter _bodyFilter;

        [Tooltip("Renderer of the spool body. A double colour spool gets two materials on it (left half, right half).")]
        [SerializeField] private MeshRenderer _bodyRenderer;

        [Tooltip("The bobbin cut down the middle: part 0 = left half (first colour), part 1 = right half (second colour). Built by Thread Puzzle/Art/Build Double Colour Spool.")]
        [SerializeField] private Mesh _splitBody;

        private const int NoColor = -1;
        private const int FirstBand = 0;
        private const int SecondBand = 1;

        private readonly Material[] _duoPlastic = new Material[2];
        private readonly Material[] _duoFade = new Material[2];
        private readonly Material[] _single = new Material[1];
        private Mesh _plainBody;
        private int _firstCapacity;
        private int _firstReserved;
        private int _firstFilled;
        private int _lastBand;

        /// <summary>Second colour of a double colour spool, -1 on a normal spool.</summary>
        public int SecondColor { get; private set; } = NoColor;

        public bool IsDuo => SecondColor != NoColor;

        /// <summary>Colour of the thread hooked to this spool right now (-1 = none).</summary>
        public int ThreadColor { get; set; } = NoColor;

        /// <summary>True when this spool still has room for a cube of this colour.</summary>
        public bool Wants(int color) => BandFor(color) != NoColor;

        /// <summary>
        /// The colours this spool may pull next, the one it pulled last first (keeps the strand going): order 0 or 1.
        /// -1 = nothing there (a normal spool has only order 0; a full half is skipped).
        /// </summary>
        public int OpenColor(int order)
        {
            int band = order == 0 ? _lastBand : 1 - _lastBand;
            int color = band == FirstBand ? ColorIndex : SecondColor;
            return color != NoColor && BandFor(color) == band ? color : NoColor;
        }

        /// <summary>Turns this spool into a double colour spool (call right after Setup). The second half takes 'count' cubes of 'color'.</summary>
        public void SetDuo(int color, int count, Material plastic, Material fade, Material firstWound, Material secondWound)
        {
            if (count <= 0 || color == ColorIndex || _bodyFilter == null || _bodyRenderer == null || _splitBody == null)
            {
                Debug.LogWarning($"[Spool] Double colour spool {ColorIndex}/{color} can't be built - it stays a normal spool.");
                return;
            }

            SecondColor = color;
            _firstCapacity = Capacity;
            Capacity += count;
            _duoPlastic[FirstBand] = _plasticMaterial;
            _duoPlastic[SecondBand] = plastic;
            _duoFade[FirstBand] = _plasticFadeMaterial;
            _duoFade[SecondBand] = fade != null ? fade : plastic;
            _bodyFilter.sharedMesh = _splitBody;
            _winding.ResetYarn(_firstCapacity, firstWound, count, secondWound);
            ApplyPlastic();
            _shownCount = -1;
            RefreshBadge();
        }

        /// <summary>Back to a plain one-colour spool (pooled spools are reused).</summary>
        private void ResetDuo()
        {
            if (_bodyFilter != null && _plainBody == null)
            {
                _plainBody = _bodyFilter.sharedMesh;
            }

            if (IsDuo && _bodyFilter != null)
            {
                _bodyFilter.sharedMesh = _plainBody;
                _single[0] = _plasticMaterial;
                _bodyRenderer.sharedMaterials = _single;
            }

            SecondColor = NoColor;
            ThreadColor = NoColor;
            _firstCapacity = Capacity;
            _firstReserved = 0;
            _firstFilled = 0;
            _lastBand = FirstBand;
        }

        /// <summary>Glossy plastic (or the see-through one while waiting) on the body: one colour, or left / right halves.</summary>
        private void ApplyPlastic()
        {
            Material material = _isDimmed ? _plasticFadeMaterial : _plasticMaterial;
            for (int i = 0; i < _colorRenderers.Length; i++)
            {
                if (IsDuo && _colorRenderers[i] == _bodyRenderer)
                {
                    _bodyRenderer.sharedMaterials = _isDimmed ? _duoFade : _duoPlastic;
                    continue;
                }

                _colorRenderers[i].sharedMaterial = material;
            }
        }

        /// <summary>Band (0 first colour, 1 second) that still has room for a cube of this colour, or -1.</summary>
        private int BandFor(int color)
        {
            if (color == ColorIndex && _firstReserved < _firstCapacity)
            {
                return FirstBand;
            }

            return IsDuo && color == SecondColor && Reserved - _firstReserved < Capacity - _firstCapacity ? SecondBand : NoColor;
        }

        /// <summary>A cube of this colour is on its way: count it in its band.</summary>
        private int ReserveBand(int color)
        {
            int band = BandFor(color);
            band = band == NoColor ? FirstBand : band;
            if (band == FirstBand)
            {
                _firstReserved++;
            }

            Reserved++;
            _lastBand = band;
            return band;
        }

        /// <summary>A cube of this colour landed: count it in its band.</summary>
        private void FillBand(int color)
        {
            bool first = color == ColorIndex && _firstFilled < _firstReserved;
            if (first)
            {
                _firstFilled++;
            }

            Filled++;
        }

        private void ShowProgress()
        {
            _winding.SetProgress(FirstBand, _firstFilled, _firstReserved);
            _winding.SetProgress(SecondBand, Filled - _firstFilled, Reserved - _firstReserved);
        }
    }
}
