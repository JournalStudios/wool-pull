using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.Tutorial
{
    /// <summary>Level features that get an intro the first time they appear.</summary>
    public enum FeatureId
    {
        Mystery,
        Frozen,
        Chained,
        Linked,
        KeyLock,
        Hidden,
        Rush,
        Basket,
        Double
    }

    /// <summary>One feature intro: which level shows it, the popup text / icon.</summary>
    [Serializable]
    public sealed class FeatureTutorial
    {
        [Tooltip("Which feature this intro explains (also picks what the hand points at).")]
        [SerializeField] private FeatureId _feature;

        [Tooltip("Level number where the intro shows (once per device).")]
        [SerializeField, Min(1)] private int _level = 1;

        [Tooltip("Popup title, e.g. 'Frozen Spool'.")]
        [SerializeField] private string _title = "New!";

        [Tooltip("One or two short lines that explain the rule.")]
        [SerializeField, TextArea] private string _body = "";

        [Tooltip("Icon shown on the popup card.")]
        [SerializeField] private Sprite _icon;

        public FeatureId Feature => _feature;
        public int Level => _level;
        public string Title => _title;
        public string Body => _body;
        public Sprite Icon => _icon;
    }

    /// <summary>All feature intros (ONE popup fills itself from this list).</summary>
    [CreateAssetMenu(fileName = "FeatureTutorials", menuName = "Thread Puzzle/Feature Tutorials")]
    public sealed class FeatureTutorialCatalog : ScriptableObject
    {
        [Tooltip("Feature intros, any order.")]
        [SerializeField] private List<FeatureTutorial> _tutorials = new();

        public int Count => _tutorials.Count;

        public FeatureTutorial Get(int index) => _tutorials[index];

        /// <summary>The intro shown on this level, or null.</summary>
        public FeatureTutorial ForLevel(int level)
        {
            for (int i = 0; i < _tutorials.Count; i++)
            {
                if (_tutorials[i].Level == level)
                {
                    return _tutorials[i];
                }
            }

            return null;
        }
    }
}
