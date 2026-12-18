using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Fades a group of opaque meshes out (the padlock after it opened): while fading, each material is swapped for its
    /// see-through twin (same colour, Surface = Transparent) and the alpha is set per material through one shared
    /// property block; Restore puts the opaque materials back. Twins are listed once (Opaque[i] -> Faded[i]).
    /// Renderer arrays are cached on first use (pooled spool), no allocation per fade frame.
    /// </summary>
    public sealed class FadeGroup : MonoBehaviour
    {
        [Tooltip("Opaque materials used by these meshes.")]
        [SerializeField] private Material[] _opaque = System.Array.Empty<Material>();

        [Tooltip("Their see-through twins, in the same order (same colour, Surface = Transparent).")]
        [SerializeField] private Material[] _faded = System.Array.Empty<Material>();

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Renderer[] _renderers = System.Array.Empty<Renderer>();
        private Material[][] _rest;
        private Material[][] _fade;
        private Color[][] _colors;
        private MaterialPropertyBlock _block;
        private bool _captured;
        private bool _fading;

        /// <summary>Alpha of the whole group (1 = solid, opaque materials; below 1 = see-through twins).</summary>
        public void SetAlpha(float alpha)
        {
            Capture();
            if (alpha >= 1f)
            {
                Restore();
                return;
            }

            if (!_fading)
            {
                _fading = true;
                for (int i = 0; i < _renderers.Length; i++)
                {
                    _renderers[i].sharedMaterials = _fade[i];
                }
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                for (int m = 0; m < _colors[i].Length; m++)
                {
                    Color color = _colors[i][m];
                    color.a *= alpha;
                    _block.SetColor(BaseColorId, color);
                    _renderers[i].SetPropertyBlock(_block, m);
                }
            }
        }

        /// <summary>Back to the solid opaque look.</summary>
        public void Restore()
        {
            Capture();
            if (!_fading)
            {
                return;
            }

            _fading = false;
            for (int i = 0; i < _renderers.Length; i++)
            {
                _renderers[i].sharedMaterials = _rest[i];
                for (int m = 0; m < _rest[i].Length; m++)
                {
                    _renderers[i].SetPropertyBlock(null, m);
                }
            }
        }

        private void Capture()
        {
            if (_captured)
            {
                return;
            }

            _captured = true;
            _block = new MaterialPropertyBlock();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _rest = new Material[_renderers.Length][];
            _fade = new Material[_renderers.Length][];
            _colors = new Color[_renderers.Length][];
            for (int i = 0; i < _renderers.Length; i++)
            {
                _rest[i] = _renderers[i].sharedMaterials;
                _fade[i] = new Material[_rest[i].Length];
                _colors[i] = new Color[_rest[i].Length];
                for (int m = 0; m < _rest[i].Length; m++)
                {
                    int twin = System.Array.IndexOf(_opaque, _rest[i][m]);
                    _fade[i][m] = twin >= 0 && twin < _faded.Length ? _faded[twin] : _rest[i][m];
                    _colors[i][m] = _fade[i][m] != null && _fade[i][m].HasProperty(BaseColorId) ? _fade[i][m].GetColor(BaseColorId) : Color.white;
                }
            }
        }
    }
}
