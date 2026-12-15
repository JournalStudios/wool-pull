using UnityEngine;
using UnityEngine.EventSystems;

namespace ThreadPuzzle.Cheats
{
    /// <summary>
    /// Hidden opener: put on the HUD level label (its text must be a raycast target). Taps in a row, each within the
    /// window of the previous one, open the cheat password window.
    /// </summary>
    public sealed class CheatTapTrigger : MonoBehaviour, IPointerClickHandler
    {
        [Tooltip("Cheat menu to open.")]
        [SerializeField] private CheatMenu _menu;

        [Tooltip("Taps in a row needed to open the password window.")]
        [SerializeField, Min(1)] private int _tapsNeeded = 8;

        [Tooltip("Max seconds (real time) between two taps; slower taps start the count again.")]
        [SerializeField, Min(0.1f)] private float _tapWindow = 0.6f;

        private int _taps;
        private float _lastTap;

        public void OnPointerClick(PointerEventData eventData)
        {
            float now = Time.unscaledTime;
            _taps = now - _lastTap <= _tapWindow ? _taps + 1 : 1;
            _lastTap = now;
            if (_taps < _tapsNeeded)
            {
                return;
            }

            _taps = 0;
            _menu.OpenPassword();
        }
    }
}
