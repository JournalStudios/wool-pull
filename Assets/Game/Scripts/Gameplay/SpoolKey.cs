using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// The key a tray spool carries (Key and Lock): it hangs on the front of the spool's waist, still, clear of the number
    /// on top. When the spool reaches the front of its column the game takes the key from here and a KeyFlyer carries it
    /// to a locked spool. Pure view.
    /// </summary>
    public sealed class SpoolKey : MonoBehaviour
    {
        public void Show(bool on) => gameObject.SetActive(on);
    }
}
