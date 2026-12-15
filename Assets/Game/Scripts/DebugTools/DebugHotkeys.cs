using ThreadPuzzle.Gameplay;
using ThreadPuzzle.Levels;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThreadPuzzle.DebugTools
{
    /// <summary>
    /// Test shortcuts while playing: R = restart level, F = force fail, W = force win.
    /// Only works in the Editor and Development builds; in a release build the component does nothing.
    /// </summary>
    public sealed class DebugHotkeys : MonoBehaviour
    {
        [Tooltip("Ends the level as win / fail.")]
        [SerializeField] private GameplayController _gameplay;

        [Tooltip("Restarts the current level.")]
        [SerializeField] private LevelManager _levelManager;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.rKey.wasPressedThisFrame)
            {
                _levelManager.Retry();
            }
            else if (keyboard.fKey.wasPressedThisFrame)
            {
                _gameplay.ForceFail();
            }
            else if (keyboard.wKey.wasPressedThisFrame)
            {
                _gameplay.ForceWin();
            }
        }
#else
        private void Awake() => enabled = false;
#endif
    }
}
