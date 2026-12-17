using ThreadPuzzle.Boosters;
using ThreadPuzzle.Tutorial;
using ThreadPuzzle.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.EditorTools.UI
{
    /// <summary>
    /// Hard-level look of the HUD (coloured level pill, gear and power-up boxes, a small word under the pill) and the data of
    /// the intro panels for the current feature set (Mystery 4, Frozen 10, Linked 17, Yarn Basket 23, Key and Lock 30,
    /// Bomb 41; Shuffle unlocks on 8). HUD parts that already exist are left alone; the panel data is rewritten.
    /// </summary>
    public static partial class YarnUiBuilder
    {
        private const string HudPrefabPath = "Assets/Game/Prefabs/UI/Canvas_HUD.prefab";
        private const string TutorialsPath = "Assets/Game/Data/FeatureTutorials.asset";
        private const string BoostersPath = "Assets/Game/Data/BoosterCatalog.asset";
        private const int ShuffleUnlock = 8;

        // feature id (FeatureId), level, title, text, picture
        private static readonly (int Feature, int Level, string Title, string Body, string Picture)[] Intros =
        {
            (0, 4, "Mystery Spool", "A cloth hides the colour. It flies off when the spool reaches the front.", "feat_mystery"),
            (1, 10, "Frozen Spool", "Send that many spools to the rack to break the ice.", "feat_frozen"),
            (3, 17, "Linked Spools", "Tied spools go to the rack together - you need 2 free slots.", "feat_linked"),
            (7, 23, "Yarn Basket", "More spools wait inside. One hops out each time you take the one in front.", "feat_basket"),
            (4, 30, "Key & Lock", "Bring the key spool to the front - its key flies over and opens the lock.", "feat_key"),
            (6, 41, "Bomb Spool", "Its number drops by 1 with every spool you send. Send it to the rack before it hits 0!", "feat_rush")
        };

        [MenuItem("Thread Puzzle/UI/Build Hard-Level HUD + Intro Panels Data")]
        private static void BuildDifficultyFromMenu() => Debug.Log("[YarnUiBuilder] " + BuildDifficulty());

        public static string BuildDifficulty()
        {
            ImportSprites();
            _font = UiFont();
            _outline = PlumOutline(_font);
            string log = Edit("Canvas_HUD", HardHud) ? "hard-level HUD built; " : "";
            log += Edit("Canvas_HUD", HardTheme) ? "gear + power-up boxes turn with the level; " : "";
            log += IntroData();
            TutorialController tutorials = Find<TutorialController>();
            BoosterController bar = Find<BoosterController>();
            if (tutorials != null && bar != null)
            {
                Wire(tutorials, ("_boosterBar", bar));
                EditorSceneManager.MarkSceneDirty(tutorials.gameObject.scene);
                log += "tutorials know the power-up bar; ";
            }

            AssetDatabase.SaveAssets();
            return log;
        }

        private static bool HardHud(Transform root)
        {
            HudView hud = root.GetComponent<HudView>();
            Transform pill = root.Find("LevelPill");
            if (hud == null || pill == null || pill.Find("DifficultyTag") != null)
            {
                return false;
            }

            GameObject tagGo = new("DifficultyTag", typeof(RectTransform), typeof(TextMeshProUGUI)) { layer = root.gameObject.layer };
            tagGo.transform.SetParent(pill, false);
            Centre(tagGo.transform, new Vector2(0f, -68f), new Vector2(420f, 46f));
            Label(tagGo.transform, "HARD", 36f, true);
            TMP_Text tag = tagGo.GetComponent<TMP_Text>();
            tag.raycastTarget = false;
            tag.textWrappingMode = TextWrappingModes.NoWrap;
            tagGo.SetActive(false);

            // The warning in the middle of the screen (DifficultySplash) is built by "Build Coins, Buy Panel + HUD Party".
            Wire(hud, ("_pill", pill.GetComponent<Image>()), ("_difficultyTag", tag));
            SerializedObject so = new(hud);
            SetSprites(so.FindProperty("_pillSprites"), "level_bar", "level_bar_hard", "level_bar_super");
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        /// <summary>On hard levels the gear button and the power-up boxes turn red / violet too, like the pill (one look).</summary>
        private static bool HardTheme(Transform root)
        {
            HudView hud = root.GetComponent<HudView>();
            BoosterController bar = root.GetComponent<BoosterController>();
            Transform gear = root.Find("SettingsButton");
            SerializedObject so = new(hud);
            if (hud == null || bar == null || gear == null || so.FindProperty("_settingsImage").objectReferenceValue != null)
            {
                return false;
            }

            Wire(hud, ("_settingsImage", gear.GetComponent<Image>()), ("_boosters", bar));
            so.Update();
            SetSprites(so.FindProperty("_settingsSprites"), "button_settings", "button_settings_hard", "button_settings_super");
            so.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject boxes = new(bar);
            SetSprites(boxes.FindProperty("_boxSprites"), "booster_box", "booster_box_hard", "booster_box_super");
            boxes.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        private static void SetSprites(SerializedProperty list, params string[] names)
        {
            list.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = names[i] != null ? Sprite(names[i]) : null;
            }
        }

        private static string IntroData()
        {
            Object catalog = AssetDatabase.LoadAssetAtPath<Object>(TutorialsPath);
            SerializedObject so = new(catalog);
            SerializedProperty list = so.FindProperty("_tutorials");
            list.arraySize = Intros.Length;
            for (int i = 0; i < Intros.Length; i++)
            {
                SerializedProperty entry = list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("_feature").enumValueIndex = Intros[i].Feature;
                entry.FindPropertyRelative("_level").intValue = Intros[i].Level;
                entry.FindPropertyRelative("_title").stringValue = Intros[i].Title;
                entry.FindPropertyRelative("_body").stringValue = Intros[i].Body;
                entry.FindPropertyRelative("_icon").objectReferenceValue = Sprite(Intros[i].Picture);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject boosters = new(AssetDatabase.LoadAssetAtPath<Object>(BoostersPath));
            SerializedProperty defs = boosters.FindProperty("_boosters");
            for (int i = 0; defs != null && i < defs.arraySize; i++)
            {
                SerializedProperty def = defs.GetArrayElementAtIndex(i);
                if (def.FindPropertyRelative("_type").enumValueIndex == (int)BoosterType.Shuffle)
                {
                    def.FindPropertyRelative("_unlockLevel").intValue = ShuffleUnlock;
                }
            }

            boosters.ApplyModifiedPropertiesWithoutUndo();
            return "intro panels set; ";
        }
    }
}
