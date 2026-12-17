using System;
using ThreadPuzzle.Audio;
using ThreadPuzzle.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ThreadPuzzle.EditorTools.UI
{
    /// <summary>
    /// One-time upgrade of the popup PREFABS (never the scene): the win screen gets turning light rays, a glow and the
    /// party graphic (stars sparkle, confetti cannons, fireworks) with its sounds; Settings / Fail / New Feature get full
    /// spools on their bottom corners instead of wool balls. Each part is skipped when it is already there.
    /// </summary>
    public static partial class YarnUiBuilder
    {
        private const string UiPrefabs = "Assets/Game/Prefabs/UI/";
        private const string SfxFolder = "Assets/Game/Audio/SFX/";
        private const string LibraryPath = "Assets/Game/Data/AudioLibrary.asset";
        private const string BallPrefix = "yarn_ball_small_";
        private static readonly Vector2 LightCentre = new(0f, -130f); // behind the three spools
        private static readonly string[] CornerPanels = { "Canvas_Settings", "Canvas_Fail", "Canvas_Tutorial" };
        private static readonly Color[] PartyColors =
        {
            new(1f, 0.80f, 0.25f), new(0.24f, 0.80f, 0.80f), new(0.95f, 0.22f, 0.52f),
            new(0.66f, 0.46f, 0.95f), new(0.50f, 0.85f, 0.38f), new(1f, 0.95f, 0.84f)
        };

        [MenuItem("Thread Puzzle/UI/Apply Win Celebration + Corner Spools")]
        private static void ApplyCelebrationFromMenu() => Debug.Log("[YarnUiBuilder] " + ApplyCelebration());

        public static string ApplyCelebration()
        {
            ImportSprites();
            string log = Edit("Canvas_Win", WinCelebration) ? "win screen upgraded; " : "win screen already done; ";
            foreach (string panel in CornerPanels)
            {
                log += Edit(panel, CornerSpools) ? panel + " spools; " : "";
            }

            log += WinSounds() ? "win sounds set; " : "";
            AssetDatabase.SaveAssets();
            return log;
        }

        private static bool Edit(string canvas, Func<Transform, bool> change)
        {
            string path = UiPrefabs + canvas + ".prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            bool changed = change(root.transform);
            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }

            PrefabUtility.UnloadPrefabContents(root);
            return changed;
        }

        private static bool WinCelebration(Transform root)
        {
            RectTransform panel = (RectTransform)root.Find("Panel");
            Transform old = panel.Find("Flares");
            if (old == null)
            {
                return false;
            }

            Object.DestroyImmediate(old.gameObject);
            RectTransform glow = NewImage("Glow", panel, "glow", LightCentre);
            RectTransform big = NewImage("RaysBig", panel, "rays_big", LightCentre);
            RectTransform small = NewImage("RaysSmall", panel, "rays_small", LightCentre);
            small.SetAsFirstSibling();
            big.SetAsFirstSibling();
            glow.SetAsFirstSibling();

            Remove(root.Find("Confetti"));
            RectTransform party = Stretched("Party", root);
            party.gameObject.AddComponent<Canvas>(); // own batch: its mesh changes every frame while pieces fly
            UiConfetti confetti = party.gameObject.AddComponent<UiConfetti>();
            confetti.raycastTarget = false;
            Wire(confetti, ("_pieces", Sprite("confetti")));

            WinScreen screen = root.GetComponent<WinScreen>();
            Wire(screen, ("_raysBig", big), ("_raysSmall", small), ("_glow", glow), ("_party", confetti));
            SerializedObject so = new(screen);
            so.FindProperty("_starDelay").floatValue = 0.3f;
            so.FindProperty("_starStep").floatValue = 0.22f;
            SerializedProperty colors = so.FindProperty("_partyColors");
            colors.arraySize = PartyColors.Length;
            for (int i = 0; i < PartyColors.Length; i++)
            {
                colors.GetArrayElementAtIndex(i).colorValue = PartyColors[i];
            }

            Style(so.FindProperty("_starSparkle"), 10, 360f, new Vector2(240f, 520f), 500f, 3f, new Vector2(0.45f, 0.75f), new Vector2(16f, 30f), 240f, 0f, 0f, 1, 2, 0.6f);
            Style(so.FindProperty("_cannon"), 24, 46f, new Vector2(1900f, 3900f), 1100f, 1.5f, new Vector2(2.4f, 3.6f), new Vector2(30f, 54f), 420f, 2.6f, 70f, 0, 3, 0.25f);
            Style(so.FindProperty("_firework"), 30, 360f, new Vector2(380f, 900f), 330f, 2.6f, new Vector2(0.75f, 1.2f), new Vector2(18f, 34f), 200f, 0f, 0f, 1, 2, 0.55f);
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        private static void Style(SerializedProperty style, int count, float spread, Vector2 speed, float gravity, float drag, Vector2 life, Vector2 size,
            float spin, float flutter, float sway, int firstShape, int lastShape, float fade)
        {
            style.FindPropertyRelative("_count").intValue = count;
            style.FindPropertyRelative("_spread").floatValue = spread;
            style.FindPropertyRelative("_speed").vector2Value = speed;
            style.FindPropertyRelative("_gravity").floatValue = gravity;
            style.FindPropertyRelative("_drag").floatValue = drag;
            style.FindPropertyRelative("_life").vector2Value = life;
            style.FindPropertyRelative("_size").vector2Value = size;
            style.FindPropertyRelative("_spin").floatValue = spin;
            style.FindPropertyRelative("_flutter").floatValue = flutter;
            style.FindPropertyRelative("_sway").floatValue = sway;
            style.FindPropertyRelative("_firstShape").intValue = firstShape;
            style.FindPropertyRelative("_lastShape").intValue = lastShape;
            style.FindPropertyRelative("_fade").floatValue = fade;
        }

        /// <summary>Wool balls on a popup's bottom corners become full spools of the same colour (place and size untouched).</summary>
        private static bool CornerSpools(Transform root)
        {
            bool changed = false;
            foreach (string name in new[] { DoneMarker, "YarnBallRight" })
            {
                Transform corner = root.Find("Panel/" + name);
                Image image = corner != null ? corner.GetComponent<Image>() : null;
                if (image == null || image.sprite == null || !image.sprite.name.StartsWith(BallPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                Sprite spool = Sprite("spool_small_" + image.sprite.name.Substring(BallPrefix.Length));
                if (spool != null)
                {
                    image.sprite = spool;
                    image.SetNativeSize();
                    changed = true;
                }
            }

            return changed;
        }

        private static bool WinSounds()
        {
            AudioLibrarySO library = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(LibraryPath);
            if (library == null)
            {
                return false;
            }

            SerializedObject so = new(library);
            bool changed = Sound(so.FindProperty("_winStar"), 0.7f, 0f, "win_star_1", "win_star_2", "win_star_3");
            changed |= Sound(so.FindProperty("_winConfetti"), 0.75f, 0.03f, "win_confetti");
            changed |= Sound(so.FindProperty("_winFirework"), 0.6f, 0.06f, "win_firework_1", "win_firework_2");
            so.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        private static bool Sound(SerializedProperty sound, float volume, float variance, params string[] clips)
        {
            SerializedProperty list = sound.FindPropertyRelative("clips");
            if (list.arraySize > 0 && list.GetArrayElementAtIndex(0).objectReferenceValue != null)
            {
                return false;
            }

            list.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxFolder + clips[i] + ".wav");
            }

            sound.FindPropertyRelative("volume").floatValue = volume;
            sound.FindPropertyRelative("pitch").floatValue = 1f;
            sound.FindPropertyRelative("pitchVariance").floatValue = variance;
            sound.FindPropertyRelative("minInterval").floatValue = 0f;
            return true;
        }
    }
}
