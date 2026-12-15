using UnityEngine;
using UnityEngine.InputSystem;

namespace ThreadPuzzle.Cheats
{
    /// <summary>
    /// EDITOR ONLY: a key (F12) opens / closes the cheat panel straight away, without the taps and the password.
    /// Put it on an object that is always active. In builds it switches itself off at once (no cost, players can't use it).
    /// </summary>
    public sealed class CheatHotkey : MonoBehaviour
    {
        [Tooltip("The developer menu the key opens.")]
        [SerializeField] private CheatMenu _menu;

        [Tooltip("EDITOR ONLY: key that opens / closes the cheat panel directly. Does nothing in builds.")]
        [SerializeField] private Key _key = Key.F12;

        private void Awake()
        {
            if (!Application.isEditor)
            {
                enabled = false;
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || _menu == null || !keyboard[_key].wasPressedThisFrame)
            {
                return;
            }

            _menu.ToggleDirect();
        }
    }
}
