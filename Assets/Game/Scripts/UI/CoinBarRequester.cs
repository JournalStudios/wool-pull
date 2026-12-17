using UnityEngine;

namespace ThreadPuzzle.UI
{
    /// <summary>
    /// On a screen's root (Canvas_Win, Canvas_BoosterBuy): the shared coin bar shows while this screen is open and goes
    /// again when it closes. The link to the bar is a scene link (set on the scene instance).
    /// </summary>
    public sealed class CoinBarRequester : MonoBehaviour
    {
        [Tooltip("The shared coin bar (CoinBarVisibility on Canvas_Currency in the scene).")]
        [SerializeField] private CoinBarVisibility _coinBar;

        private void OnEnable()
        {
            if (_coinBar != null)
            {
                _coinBar.Request(this);
            }
        }

        private void OnDisable()
        {
            if (_coinBar != null)
            {
                _coinBar.Release(this);
            }
        }
    }
}
