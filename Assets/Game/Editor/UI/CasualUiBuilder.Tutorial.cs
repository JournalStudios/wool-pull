using ThreadPuzzle.Cheats;
using ThreadPuzzle.Core;
using ThreadPuzzle.Gameplay;
using ThreadPuzzle.Levels;
using ThreadPuzzle.Tutorial;
using ThreadPuzzle.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ThreadPuzzle.EditorTools.UI
{
    /// <summary>
    /// Feature intros: the FeatureTutorials catalog, the "NEW!" popup canvas (one canvas filled per feature), the
    /// pointing hand on the HUD, the TutorialController wiring and a "Tutorials reset" cheat button. Skipped when built.
    /// </summary>
    public static partial class CasualUiBuilder
    {
        private const string TutorialCatalogPath = "Assets/Game/Data/FeatureTutorials.asset";
        private const int TutorialSortOrder = 25;
        private static readonly Vector2 HandPivot = new(0.267f, 0.94f);

        private static readonly string[] TutorialSprites =
        {
            "ui_feat_frozen", "ui_feat_chain", "ui_feat_link", "ui_feat_key", "ui_feat_hidden", "ui_feat_mystery", "ui_hand"
        };

        [MenuItem("Thread Puzzle/UI/Build Feature Tutorials")]
        private static void BuildTutorialFromMenu() => Debug.Log("[CasualUiBuilder] " + BuildTutorial());

        public static string BuildTutorial()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            _outline = AssetDatabase.LoadAssetAtPath<Material>(OutlinePath);
            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            HudView hud = Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            GameUIController ui = Object.FindAnyObjectByType<GameUIController>(FindObjectsInactive.Include);
            GameplayController gameplay = Object.FindAnyObjectByType<GameplayController>(FindObjectsInactive.Include);
            LevelManager levels = Object.FindAnyObjectByType<LevelManager>(FindObjectsInactive.Include);
            if (_font == null || hud == null || ui == null || gameplay == null || levels == null)
            {
                return "missing font / HUD / UI / gameplay / level manager";
            }

            if (ui.GetComponent<TutorialController>() != null)
            {
                return "tutorials skipped (already built)";
            }

            ImportSprites(TutorialSprites);
            FeatureTutorialCatalog catalog = LoadOrCreateTutorials();
            TutorialPopup popup = BuildTutorialPopup(hud.transform.parent, config);
            TutorialHand hand = BuildHand(hud.transform);

            TutorialController controller = ui.gameObject.AddComponent<TutorialController>();
            Set(controller, "_catalog", catalog);
            Set(controller, "_popup", popup);
            Set(controller, "_hand", hand);
            Set(controller, "_gameplay", gameplay);
            Set(controller, "_levelManager", levels);
            Set(controller, "_worldCamera", Get<Camera>(gameplay, "_viewCamera"));
            AddCheatButtons(controller);
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
            EditorSceneManager.SaveScene(hud.gameObject.scene);
            return "tutorials built";
        }

        private static TutorialPopup BuildTutorialPopup(Transform uiRoot, GameConfig config)
        {
            GameObject go = new("Canvas_Tutorial", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            go.transform.SetParent(uiRoot, false);
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = TutorialSortOrder;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform dim = New("Dim", go.transform);
            Stretch(dim, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = DimColor;

            RectTransform panel = Sliced("Panel", go.transform, "ui_frame", new Vector2(880f, 980f));
            TMP_Text header = Ribbon(panel, 450f);
            header.text = "NEW!";

            RectTransform card = Sliced("Card", panel, "ui_card", new Vector2(760f, 600f));
            card.anchoredPosition = new Vector2(0f, 60f);
            RectTransform icon = Native("Icon", card, "ui_feat_frozen");
            icon.anchoredPosition = new Vector2(0f, 160f);
            icon.GetComponent<Image>().raycastTarget = false;

            TMP_Text title = Text("Title", card, "Frozen Spool", 64f);
            ((RectTransform)title.transform).anchoredPosition = new Vector2(0f, 20f);
            ((RectTransform)title.transform).sizeDelta = new Vector2(700f, 90f);
            StyleCard(title, 64f, CardText);

            TMP_Text body = Text("Body", card, "", 44f);
            ((RectTransform)body.transform).anchoredPosition = new Vector2(0f, -150f);
            ((RectTransform)body.transform).sizeDelta = new Vector2(660f, 240f);
            StyleCard(body, 44f, CardSubText);
            body.textWrappingMode = TextWrappingModes.Normal;

            RectTransform ok = Sliced("OkButton", panel, "ui_btn_green", new Vector2(560f, 170f));
            ok.anchoredPosition = new Vector2(0f, -360f);
            Button okButton = ok.gameObject.AddComponent<Button>();
            ButtonLabel(ok, "GOT IT");

            TutorialPopup popup = go.AddComponent<TutorialPopup>();
            Set(popup, "_group", go.GetComponent<CanvasGroup>());
            Set(popup, "_panel", panel);
            Set(popup, "_config", config);
            Set(popup, "_header", header);
            Set(popup, "_icon", icon.GetComponent<Image>());
            Set(popup, "_title", title);
            Set(popup, "_body", body);
            Set(popup, "_okButton", okButton);
            go.SetActive(false);
            return popup;
        }

        private static TutorialHand BuildHand(Transform hud)
        {
            RectTransform root = New("TutorialHand", hud);
            Anchor(root, new Vector2(0.5f, 0.5f), Vector2.zero);
            RectTransform image = Native("Hand", root, "ui_hand");
            image.pivot = HandPivot;
            image.anchoredPosition = Vector2.zero;
            image.GetComponent<Image>().raycastTarget = false;
            TutorialHand hand = root.gameObject.AddComponent<TutorialHand>();
            Set(hand, "_hand", image);
            root.gameObject.SetActive(false);
            return hand;
        }

        private static FeatureTutorialCatalog LoadOrCreateTutorials()
        {
            FeatureTutorialCatalog catalog = AssetDatabase.LoadAssetAtPath<FeatureTutorialCatalog>(TutorialCatalogPath);
            if (catalog != null)
            {
                return catalog;
            }

            catalog = ScriptableObject.CreateInstance<FeatureTutorialCatalog>();
            AssetDatabase.CreateAsset(catalog, TutorialCatalogPath);
            SerializedObject so = new(catalog);
            SerializedProperty list = so.FindProperty("_tutorials");
            AddTutorial(list, FeatureId.Mystery, 11, "Mystery Spool", "Black spools hide their colour. It shows when the spool reaches the front.", "ui_feat_mystery");
            AddTutorial(list, FeatureId.Frozen, 13, "Frozen Spool", "Collect cubes to melt the ice. The number shows how many are still needed.", "ui_feat_frozen");
            AddTutorial(list, FeatureId.Chained, 20, "Chained Spool", "Take a spool from the column right next to it to break the chain.", "ui_feat_chain");
            AddTutorial(list, FeatureId.Linked, 27, "Linked Spools", "Tied spools go to the rack together - you need 2 free slots.", "ui_feat_link");
            AddTutorial(list, FeatureId.KeyLock, 34, "Key & Lock", "Pull out the cube with the key to open a locked spool.", "ui_feat_key");
            AddTutorial(list, FeatureId.Hidden, 41, "Hidden Cubes", "Grey cubes hide their colour. Pull a cube next to them to show it.", "ui_feat_hidden");
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static void AddTutorial(SerializedProperty list, FeatureId feature, int level, string title, string body, string icon)
        {
            list.arraySize++;
            SerializedProperty entry = list.GetArrayElementAtIndex(list.arraySize - 1);
            entry.FindPropertyRelative("_feature").enumValueIndex = (int)feature;
            entry.FindPropertyRelative("_level").intValue = level;
            entry.FindPropertyRelative("_title").stringValue = title;
            entry.FindPropertyRelative("_body").stringValue = body;
            entry.FindPropertyRelative("_icon").objectReferenceValue = Sprite(icon);
        }

        /// <summary>Cheat panel: the Power-ups button moves left and a "Tutorials reset" button joins it on the right.</summary>
        private static void AddCheatButtons(TutorialController tutorials)
        {
            CheatMenu menu = Object.FindAnyObjectByType<CheatMenu>(FindObjectsInactive.Include);
            if (menu == null)
            {
                return;
            }

            Set(menu, "_tutorials", tutorials);
            Transform boosters = FindDeep(menu.transform.root, "BoostersButton");
            if (boosters == null || FindDeep(menu.transform.root, "TutorialsButton") != null)
            {
                return;
            }

            ((RectTransform)boosters).anchoredPosition = new Vector2(-210f, -472f);
            GameObject copy = Object.Instantiate(boosters.gameObject, boosters.parent);
            copy.name = "TutorialsButton";
            ((RectTransform)copy.transform).anchoredPosition = new Vector2(210f, -472f);
            copy.GetComponentInChildren<TMP_Text>(true).text = "Tutorials reset";
            Button button = copy.GetComponent<Button>();
            while (button.onClick.GetPersistentEventCount() > 0)
            {
                UnityEventTools.RemovePersistentListener(button.onClick, 0);
            }

            UnityEventTools.AddPersistentListener(button.onClick, new UnityAction(menu.ResetTutorials));
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            return null;
        }

        private static void ImportSprites(string[] names)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (AssetImporter.GetAtPath(Art + names[i] + ".png") is not TextureImporter importer)
                {
                    continue;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }
    }
}
