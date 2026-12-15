using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.Levels
{
    /// <summary>
    /// Sits on the root of a level prefab and only EXPOSES that level's parts and layout.
    /// Every per-level tweak is made here on the prefab, never in code.
    /// </summary>
    public sealed class LevelHandler : MonoBehaviour
    {
        private const int UseConfigDefault = 0;

        [Header("Figure")]
        [Tooltip("The voxel figure painted with the Figure Painter.")]
        [SerializeField] private FigureData _figureData;

        [Tooltip("Pivot the figure is built under and rotated around. Its position is the figure's centre.")]
        [SerializeField] private Transform _figurePivot;

        [Tooltip("Size of one yarn cube in metres.")]
        [SerializeField, Min(0.01f)] private float _cubeSize = 0.3f;

        [Header("Spool Tilt")]
        [Tooltip("Degrees the spools lean their top toward the camera (negative = top toward camera), so the wound yarn shows.")]
        [SerializeField] private float _spoolPitch = -22f;

        [Tooltip("Degrees the spools turn sideways so one flange face shows (3/4 view).")]
        [SerializeField] private float _spoolYaw = 20f;

        [Header("Rack")]
        [Tooltip("Centre of the rack row. Slots line up along this transform's right axis.")]
        [SerializeField] private Transform _rackAnchor;

        [Tooltip("Rack slots for this level. 0 = use GameConfig default.")]
        [SerializeField, Min(0)] private int _rackSlotOverride = UseConfigDefault;

        [Tooltip("Distance in metres between two rack slots.")]
        [SerializeField, Min(0.01f)] private float _rackSlotSpacing = 0.75f;

        [Header("Tray")]
        [Tooltip("Position of the FRONT row's centre. Columns go along its right axis, rows go along its down axis.")]
        [SerializeField] private Transform _trayAnchor;

        [Tooltip("Distance in metres between two tray columns.")]
        [SerializeField, Min(0.01f)] private float _trayColumnSpacing = 0.85f;

        [Tooltip("Distance in metres between two spools of the same column.")]
        [SerializeField, Min(0.01f)] private float _trayRowSpacing = 0.85f;

        [Tooltip("Spool columns. Use 'Generate Spool Columns' in this inspector, then tweak by hand if needed.")]
        [SerializeField] private List<SpoolColumn> _columns = new();

        public FigureData FigureData => _figureData;
        public Transform FigurePivot => _figurePivot;
        public float CubeSize => _cubeSize;
        public Transform RackAnchor => _rackAnchor;
        public float RackSlotSpacing => _rackSlotSpacing;
        public Transform TrayAnchor => _trayAnchor;
        public float TrayColumnSpacing => _trayColumnSpacing;
        public float TrayRowSpacing => _trayRowSpacing;
        public int ColumnCount => _columns.Count;

        public SpoolColumn GetColumn(int index) => _columns[index];

        public int GetRackSlots(int configDefault) => _rackSlotOverride > UseConfigDefault ? _rackSlotOverride : configDefault;

        /// <summary>World rotation of a spool placed on this anchor: anchor, then lean toward camera, then sideways turn.</summary>
        public Quaternion GetSpoolRotation(Transform anchor) =>
            anchor.rotation * Quaternion.Euler(_spoolPitch, 0f, 0f) * Quaternion.Euler(0f, _spoolYaw, 0f);

#if UNITY_EDITOR
        public List<SpoolColumn> EditorColumns => _columns;

        public void EditorSetFigure(FigureData data) => _figureData = data;
#endif
    }
}
