using ThreadPuzzle.Levels;
using ThreadPuzzle.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.EditorTools.UI
{
    /// <summary>
    /// Hard / Super Hard intro = Sand Truck's (developer's choice 2026-12-18, replaces the skull splash): its flame ribbon
    /// banners and blinking screen edges (Art/UI/Difficulty, copied from Sand Truck) on Canvas_DifficultyIntro, driven by
    /// DifficultyIntroView with Sand Truck's own timings; art per difficulty in Data/DifficultyLook. Also gives the
    /// small HARD / SUPER HARD word under the level pill a WHITE outline + underlay. Existing parts are left alone.
    /// </summary>
    public static partial class YarnUiBuilder
    {
        private const string IntroCanvas = "Canvas_DifficultyIntro";
        private const string LookPath = "Assets/Game/Data/DifficultyLook.asset";
        private const string DifficultyArt = "Assets/Game/Art/UI/Difficulty/";
        private const string WhiteOutlinePath = "Assets/Game/Art/Fonts/LilitaOne Outline White.mat";
        private const float TagOutline = 0.13f;          // white outline of the HARD / SUPER HARD word (titles: 0.26)
        private const float TagUnderlayDrop = -0.12f;    // its underlay: a hint below the letters (titles: -0.35)
        private const float TagUnderlayDilate = 0.06f;   // (titles: 0.2)
        private const int IntroOrder = 23; // Sand Truck's order: above the HUD, Win / Fail and Settings, below the intro panels
        private static readonly Vector2 HardBannerAt = new(0f, 139.5f);   // Sand Truck's places (1080x1920 reference)
        private static readonly Vector2 SuperBannerAt = new(2f, 163f);

        [MenuItem("Thread Puzzle/UI/Build Hard-Level Intro (Sand Truck)")]
        private static void BuildIntroFromMenu() => Debug.Log("[YarnUiBuilder] " + BuildDifficultyIntro());

        public static string BuildDifficultyIntro()
        {
            _font = UiFont();
            _outline = PlumOutline(_font);
            ImportDifficultyArt();
            string log = LookData() ? "look data; " : "";
            log += IntroPrefab() ? "Canvas_DifficultyIntro made; " : "";
            log += Edit("Canvas_HUD", HudTagAndSplash) ? "HUD: skull splash gone, white word outline; " : "";
            log += IntroLinks();
            AssetDatabase.SaveAssets();
            return log;
        }

        private static void ImportDifficultyArt()
        {
            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { DifficultyArt.TrimEnd('/') }))
            {
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (importer.textureType == TextureImporterType.Sprite && !importer.mipmapEnabled)
                {
                    continue;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }

        private static Sprite DifficultySprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(DifficultyArt + name + ".png");

        private static bool LookData()
        {
            if (AssetDatabase.LoadAssetAtPath<DifficultyLookConfig>(LookPath) != null)
            {
                return false;
            }

            DifficultyLookConfig config = ScriptableObject.CreateInstance<DifficultyLookConfig>();
            AssetDatabase.CreateAsset(config, LookPath);
            SerializedObject so = new(config);
            SerializedProperty looks = so.FindProperty("_looks");
            looks.arraySize = 2;
            SetLook(looks.GetArrayElementAtIndex(0), LevelDifficulty.Hard, "hard_banner", HardBannerAt, "hard_edges");
            SetLook(looks.GetArrayElementAtIndex(1), LevelDifficulty.SuperHard, "superhard_banner", SuperBannerAt, "superhard_edges");
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        private static void SetLook(SerializedProperty look, LevelDifficulty difficulty, string banner, Vector2 at, string edges)
        {
            look.FindPropertyRelative("_difficulty").enumValueIndex = (int)difficulty;
            look.FindPropertyRelative("_banner").objectReferenceValue = DifficultySprite(banner);
            look.FindPropertyRelative("_bannerPosition").vector2Value = at;
            look.FindPropertyRelative("_edgeGlow").objectReferenceValue = DifficultySprite(edges);
        }

        /// <summary>Canvas_DifficultyIntro, laid out like Sand Truck's: the shared Dim, the edge glow, the banner.</summary>
        private static bool IntroPrefab()
        {
            string path = UiPrefabs + IntroCanvas + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                return false;
            }

            GameObject hud = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabs + "Canvas_HUD.prefab");
            GameObject root = new(IntroCanvas, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup)) { layer = hud.layer };
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = IntroOrder;
            EditorUtility.CopySerialized(hud.GetComponent<CanvasScaler>(), root.GetComponent<CanvasScaler>());

            RectTransform dimGroup = Stretched("DimGroup", root.transform);    // the Dim instance stays untouched; this group fades it
            CanvasGroup dim = dimGroup.gameObject.AddComponent<CanvasGroup>();
            GameObject dimPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabs + "Dim.prefab");
            PrefabUtility.InstantiatePrefab(dimPrefab, dimGroup);

            RectTransform edges = Stretched("EdgeGlow", root.transform);
            Image glow = edges.gameObject.AddComponent<Image>();
            glow.sprite = DifficultySprite("hard_edges");
            glow.raycastTarget = false;

            GameObject bannerGo = new("Banner", typeof(RectTransform), typeof(Image)) { layer = root.layer };
            bannerGo.transform.SetParent(root.transform, false);
            Image banner = bannerGo.GetComponent<Image>();
            banner.sprite = DifficultySprite("hard_banner");
            banner.raycastTarget = false;
            banner.SetNativeSize();
            ((RectTransform)bannerGo.transform).anchoredPosition = HardBannerAt;

            DifficultyIntroView view = root.AddComponent<DifficultyIntroView>();
            Wire(view, ("_group", root.GetComponent<CanvasGroup>()), ("_dim", dim), ("_edgeGlow", glow), ("_banner", banner));
            SerializedObject so = new(view);
            so.FindProperty("_bannerOutScale").floatValue = 1.08f; // Sand Truck's prefab values
            so.FindProperty("_fadeIn").floatValue = 0.2f;
            so.FindProperty("_blinkTime").floatValue = 0.34f;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return true;
        }

        /// <summary>HUD: the skull splash goes; the word under the pill gets a white outline + underlay (its face keeps the level colour).</summary>
        private static bool HudTagAndSplash(Transform root)
        {
            bool changed = false;
            Transform splash = root.Find("DifficultySplash");
            if (splash != null)
            {
                Object.DestroyImmediate(splash.gameObject);
                changed = true;
            }

            Transform tag = root.Find("LevelPill/DifficultyTag");
            Material white = WhiteOutline(_font);
            if (tag != null && tag.TryGetComponent(out TMP_Text text) && text.fontSharedMaterial != white)
            {
                text.fontSharedMaterial = white;
                changed = true;
            }

            return changed;
        }

        /// <summary>The plum outline material with a white outline and underlay instead (for coloured words on the HUD).</summary>
        private static Material WhiteOutline(TMP_FontAsset font)
        {
            Material white = AssetDatabase.LoadAssetAtPath<Material>(WhiteOutlinePath);
            if (white == null)
            {
                white = new Material(_outline);
                AssetDatabase.CreateAsset(white, WhiteOutlinePath);
            }

            white.shader = _outline.shader;
            white.CopyPropertiesFromMaterial(_outline);
            white.SetColor("_OutlineColor", Color.white);
            white.SetColor("_UnderlayColor", Color.white);
            // Thin like Sand Truck's tag text: this word is small (36 pt), the plum values are made for 70 pt titles.
            white.SetFloat("_OutlineWidth", TagOutline);
            white.SetFloat("_UnderlayOffsetY", TagUnderlayDrop);
            white.SetFloat("_UnderlayDilate", TagUnderlayDilate);
            EditorUtility.SetDirty(white);
            return white;
        }

        /// <summary>Open Gameplay scene: an (off) instance of the intro canvas and the links to it.</summary>
        private static string IntroLinks()
        {
            GameUIController ui = Find<GameUIController>();
            if (ui == null)
            {
                return "open the Gameplay scene to link the intro; ";
            }

            DifficultyIntroView view = Find<DifficultyIntroView>();
            if (view == null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabs + IntroCanvas + ".prefab");
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, ui.transform);
                instance.SetActive(false);
                view = instance.GetComponent<DifficultyIntroView>();
            }

            Wire(ui, ("_difficultyIntro", view), ("_difficultyLooks", AssetDatabase.LoadAssetAtPath<DifficultyLookConfig>(LookPath)));
            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            return "scene linked (save the scene); ";
        }
    }
}
