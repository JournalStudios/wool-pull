using ThreadPuzzle.Levels;
using UnityEngine;

namespace ThreadPuzzle.Visuals
{
    /// <summary>
    /// Puts the background's floor edge (shader "ThreadPuzzle/Background Floor", _FloorStart) between the rack and the
    /// spool tray, wherever they land on this phone's screen: once per level load, never per frame. The floor's colours
    /// and softness are on the background material.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class BackgroundFloor : MonoBehaviour
    {
        private static readonly int FloorStartId = Shader.PropertyToID("_FloorStart");

        [Tooltip("Scene link: raises LevelLoaded; its current level gives the rack and tray anchors.")]
        [SerializeField] private LevelManager _levelManager;

        [Tooltip("Camera that shows the level (the floor edge is placed on its screen).")]
        [SerializeField] private Camera _camera;

        [Tooltip("Where between the rack row (0) and the tray's front row (1) the floor's edge sits. 0.5 = halfway.")]
        [SerializeField, Range(0f, 1f)] private float _between = 0.5f;

        [Tooltip("Metres added above the tray's front row anchor (the spools' tops stand higher than their anchor).")]
        [SerializeField] private float _trayTop = 0.25f;

        private Renderer _renderer;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            if (_levelManager != null)
            {
                _levelManager.LevelLoaded += HandleLevelLoaded;
            }
        }

        private void OnDisable()
        {
            if (_levelManager != null)
            {
                _levelManager.LevelLoaded -= HandleLevelLoaded;
            }
        }

        private void Start() => Place();

        private void HandleLevelLoaded(int level) => Place();

        private void Place()
        {
            LevelHandler level = _levelManager != null ? _levelManager.Current : null;
            if (level == null || level.RackAnchor == null || level.TrayAnchor == null || _camera == null)
            {
                return;
            }

            Vector3 rack = level.RackAnchor.position;
            Vector3 tray = level.TrayAnchor.position + (Vector3.up * _trayTop);
            Vector3 edge = Vector3.Lerp(rack, tray, _between);
            float fromTop = 1f - _camera.WorldToViewportPoint(edge).y;
            _renderer.GetPropertyBlock(_block);
            _block.SetFloat(FloorStartId, fromTop);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
