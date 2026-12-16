using System;
using UnityEngine;

namespace ThreadPuzzle.Core
{
    /// <summary>One yarn colour: its name, editor colour and the shared material used by cubes, spools and threads.</summary>
    [Serializable]
    public struct YarnColorEntry
    {
        [Tooltip("Colour name used in tools and tutorial text (e.g. Red).")]
        [SerializeField] private string _name;

        [Tooltip("Colour shown in the Figure Painter grid.")]
        [SerializeField] private Color _color;

        [Tooltip("Knitted material for the figure's yarn cubes. One shared material per colour keeps the SRP Batcher happy.")]
        [SerializeField] private Material _material;

        [Tooltip("Wound-yarn material for the yarn rolled on a spool.")]
        [SerializeField] private Material _woundMaterial;

        [Tooltip("Glossy plastic material for the spool body and flanges.")]
        [SerializeField] private Material _plasticMaterial;

        [Tooltip("Same plastic colour but see-through: used by spools waiting at the back of the tray.")]
        [SerializeField] private Material _plasticFadeMaterial;

        public string Name => _name;
        public Color Color => _color;
        public Material Material => _material;
        public Material WoundMaterial => _woundMaterial != null ? _woundMaterial : _material;
        public Material PlasticMaterial => _plasticMaterial != null ? _plasticMaterial : _material;
        public Material PlasticFadeMaterial => _plasticFadeMaterial != null ? _plasticFadeMaterial : PlasticMaterial;

        public YarnColorEntry(string name, Color color, Material material, Material woundMaterial, Material plasticMaterial,
            Material plasticFadeMaterial)
        {
            _name = name;
            _color = color;
            _material = material;
            _woundMaterial = woundMaterial;
            _plasticMaterial = plasticMaterial;
            _plasticFadeMaterial = plasticFadeMaterial;
        }
    }

    /// <summary>All yarn colours of the game. Cubes and spools store only the index into this list.</summary>
    [CreateAssetMenu(fileName = "YarnPalette", menuName = "Thread Puzzle/Yarn Palette")]
    public sealed class YarnPalette : ScriptableObject
    {
        [Tooltip("Yarn colours. The list index is the colour id saved in figures and spool columns - don't reorder after levels exist.")]
        [SerializeField] private YarnColorEntry[] _colors = Array.Empty<YarnColorEntry>();

        [Tooltip("Grey knit material shown on HIDDEN cubes until a neighbouring cube is pulled out and their real colour shows.")]
        [SerializeField] private Material _hiddenMaterial;

        public Material HiddenMaterial => _hiddenMaterial;

        public int Count => _colors.Length;

        public bool IsValid(int index) => index >= 0 && index < _colors.Length;

        public Material GetMaterial(int index) => IsValid(index) ? _colors[index].Material : null;

        public Material GetWoundMaterial(int index) => IsValid(index) ? _colors[index].WoundMaterial : null;

        public Material GetPlasticMaterial(int index) => IsValid(index) ? _colors[index].PlasticMaterial : null;

        public Material GetPlasticFadeMaterial(int index) => IsValid(index) ? _colors[index].PlasticFadeMaterial : null;

        public Color GetColor(int index) => IsValid(index) ? _colors[index].Color : Color.magenta;

        public string GetName(int index) => IsValid(index) ? _colors[index].Name : "?";

#if UNITY_EDITOR
        /// <summary>Editor-only setup helper.</summary>
        public void EditorSetColors(YarnColorEntry[] colors) => _colors = colors;

        public YarnColorEntry EditorGetEntry(int index) => _colors[index];
#endif
    }
}
