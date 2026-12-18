using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.Tutorial
{
    /// <summary>One "show me" step: on its level the screen dims, a spotlight + hand sit on the spool to tap and a banner says what to do.</summary>
    [Serializable]
    public sealed class CoachStep
    {
        [Tooltip("Short unique name; saved as 'tut_Coach_<Id>' once the player did it (shows once per device).")]
        [SerializeField] private string _id = "TapSpool";

        [Tooltip("Level number where this step shows.")]
        [SerializeField, Min(1)] private int _level = 1;

        [Tooltip("Banner text, two short lines at most. Rich text works, e.g. <color=#2F499E>spool</color>.")]
        [SerializeField, TextArea] private string _text = "";

        public string Id => _id;
        public int Level => _level;
        public string Text => _text;
    }

    /// <summary>All "show me" steps (ONE canvas, Canvas_Coach, plays them).</summary>
    [CreateAssetMenu(fileName = "CoachTutorials", menuName = "Thread Puzzle/Coach Tutorials")]
    public sealed class CoachTutorialCatalog : ScriptableObject
    {
        [Tooltip("Steps, any order; one per level.")]
        [SerializeField] private List<CoachStep> _steps = new();

        public int Count => _steps.Count;

        public CoachStep Get(int index) => _steps[index];

        /// <summary>The step shown on this level, or null.</summary>
        public CoachStep ForLevel(int level)
        {
            for (int i = 0; i < _steps.Count; i++)
            {
                if (_steps[i].Level == level)
                {
                    return _steps[i];
                }
            }

            return null;
        }
    }
}
