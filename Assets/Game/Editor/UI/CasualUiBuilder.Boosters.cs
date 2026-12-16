using ThreadPuzzle.Boosters;
using ThreadPuzzle.Gameplay;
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
    /// Power-up buttons: a row of 3 round buttons along the bottom edge of the HUD (tray and camera untouched; on
    /// 3-row levels the lowest, faded spool may sit a little behind them), the BoosterCatalog asset and the wiring.
    /// Skipped when already built.
    /// </summary>
    public static partial class CasualUiBuilder
    {
        private const string CatalogPath = "Assets/Game/Data/BoosterCatalog.asset";
        private const float BoosterBottomY = 100f;
        private const float BoosterStep = 180f;
        private const int BoosterButtons = 3;

        private static readonly string[] BoosterSprites =
        {
            "ui_btn_round", "ui_btn_round_locked", "ui_badge_count", "ui_badge_plus",
            "ui_icon_lock", "ui_icon_slot", "ui_icon_undo", "ui_icon_shuffle"
        };

        [MenuItem("Thread Puzzle/UI/Build Power-up Buttons")]
        private static void BuildBoostersFromMenu() => Debug.Log("[CasualUiBuilder] " + BuildBoosters());

        public static string BuildBoosters()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            _outline = AssetDatabase.LoadAssetAtPath<Material>(OutlinePath);
            HudView hud = Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            GameplayController gameplay = Object.FindAnyObjectByType<GameplayController>(FindObjectsInactive.Include);
            LevelManager levels = Object.FindAnyObjectByType<LevelManager>(FindObjectsInactive.Include);
            if (_font == null || hud == null || gameplay == null || levels == null)
            {
                return "missing font / HUD / GameplayController / LevelManager";
            }

            if (hud.transform.Find("BoosterBar") != null)
            {
                return "power-ups skipped (already built)";
            }

            ImportBoosterSprites();
            BoosterCatalog catalog = LoadOrCreateCatalog();
            RectTransform bar = New("BoosterBar", hud.transform);
            Anchor(bar, new Vector2(0.5f, 0f), new Vector2(0f, BoosterBottomY));
            BoosterButtonView[] views = new BoosterButtonView[BoosterButtons];
            for (int i = 0; i < BoosterButtons; i++)
            {
                views[i] = BoosterButton(bar, i);
            }

            BoosterController controller = hud.GetComponent<BoosterController>();
            if (controller == null)
            {
                controller = hud.gameObject.AddComponent<BoosterController>();
            }

            SerializedObject so = new(controller);
            so.FindProperty("_catalog").objectReferenceValue = catalog;
            so.FindProperty("_gameplay").objectReferenceValue = gameplay;
            so.FindProperty("_levelManager").objectReferenceValue = levels;
            SerializedProperty buttons = so.FindProperty("_buttons");
            buttons.arraySize = views.Length;
            for (int i = 0; i < views.Length; i++)
            {
                buttons.GetArrayElementAtIndex(i).objectReferenceValue = views[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
            EditorSceneManager.SaveScene(hud.gameObject.scene);
            return "power-ups built";
        }

        private static BoosterButtonView BoosterButton(Transform bar, int index)
        {
            RectTransform root = Native("Booster_" + index, bar, "ui_btn_round");
            root.anchoredPosition = new Vector2((index - ((BoosterButtons - 1) * 0.5f)) * BoosterStep, 0f);
            Button button = root.gameObject.AddComponent<Button>();
            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();

            RectTransform icon = Native("Icon", root, "ui_icon_slot");
            icon.anchoredPosition = new Vector2(0f, 4f);
            icon.GetComponent<Image>().raycastTarget = false;

            RectTransform lockGroup = New("Lock", root);
            RectTransform lockIcon = Native("LockIcon", lockGroup, "ui_icon_lock");
            lockIcon.anchoredPosition = new Vector2(0f, 14f);
            lockIcon.GetComponent<Image>().raycastTarget = false;
            TMP_Text lockText = Text("LockLevel", lockGroup, "LVL 1", 34f);
            ((RectTransform)lockText.transform).sizeDelta = new Vector2(140f, 44f);
            ((RectTransform)lockText.transform).anchoredPosition = new Vector2(0f, -36f);
            StyleOutline(lockText, 34f);

            RectTransform count = Native("Count", root, "ui_badge_count");
            count.anchoredPosition = new Vector2(-50f, -46f);
            count.GetComponent<Image>().raycastTarget = false;
            TMP_Text countText = Text("Value", count, "3", 34f);
            Stretch((RectTransform)countText.transform, new Vector2(0f, 2f));
            StyleOutline(countText, 34f);

            RectTransform plus = Native("Plus", root, "ui_badge_plus");
            plus.anchoredPosition = new Vector2(-50f, -46f);
            plus.GetComponent<Image>().raycastTarget = false;

            BoosterButtonView view = root.gameObject.AddComponent<BoosterButtonView>();
            SerializedObject so = new(view);
            so.FindProperty("_button").objectReferenceValue = button;
            so.FindProperty("_group").objectReferenceValue = group;
            so.FindProperty("_background").objectReferenceValue = root.GetComponent<Image>();
            so.FindProperty("_icon").objectReferenceValue = icon.GetComponent<Image>();
            so.FindProperty("_countBadge").objectReferenceValue = count.gameObject;
            so.FindProperty("_countText").objectReferenceValue = countText;
            so.FindProperty("_plusBadge").objectReferenceValue = plus.gameObject;
            so.FindProperty("_lockGroup").objectReferenceValue = lockGroup.gameObject;
            so.FindProperty("_lockText").objectReferenceValue = lockText;
            so.FindProperty("_unlockedSprite").objectReferenceValue = Sprite("ui_btn_round");
            so.FindProperty("_lockedSprite").objectReferenceValue = Sprite("ui_btn_round_locked");
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static BoosterCatalog LoadOrCreateCatalog()
        {
            BoosterCatalog catalog = AssetDatabase.LoadAssetAtPath<BoosterCatalog>(CatalogPath);
            if (catalog != null)
            {
                return catalog;
            }

            catalog = ScriptableObject.CreateInstance<BoosterCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
            SerializedObject so = new(catalog);
            SerializedProperty list = so.FindProperty("_boosters");
            AddBooster(list, BoosterType.ExtraSlot, "+1 Slot", "ui_icon_slot", 3);
            AddBooster(list, BoosterType.Pick, "Pick", "ui_icon_undo", 3);
            AddBooster(list, BoosterType.Shuffle, "Shuffle", "ui_icon_shuffle", 8);
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static void AddBooster(SerializedProperty list, BoosterType type, string name, string icon, int unlockLevel)
        {
            const int StartCount = 3;
            list.arraySize++;
            SerializedProperty entry = list.GetArrayElementAtIndex(list.arraySize - 1);
            entry.FindPropertyRelative("_type").enumValueIndex = (int)type;
            entry.FindPropertyRelative("_displayName").stringValue = name;
            entry.FindPropertyRelative("_icon").objectReferenceValue = Sprite(icon);
            entry.FindPropertyRelative("_unlockLevel").intValue = unlockLevel;
            entry.FindPropertyRelative("_startCount").intValue = StartCount;
        }

        /// <summary>New sprites come in as plain textures: make them UI sprites without mipmaps, like the rest of Art/UI.</summary>
        private static void ImportBoosterSprites()
        {
            for (int i = 0; i < BoosterSprites.Length; i++)
            {
                string path = Art + BoosterSprites[i] + ".png";
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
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
