using ThreadPuzzle.Audio;
using ThreadPuzzle.Core;
using ThreadPuzzle.Gameplay;
using ThreadPuzzle.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.EditorTools.UI
{
    /// <summary>
    /// One-shot restyle of the Gameplay scene UI into the casual purple / gold look: HUD level pill + gear, Win / Fail
    /// popups (frame, ribbon header, cream card, glossy buttons) and a new Settings popup (sound / music / vibration +
    /// restart). Each part is skipped when it is already built, so designer tweaks made afterwards are never overwritten.
    /// </summary>
    public static partial class CasualUiBuilder
    {
        private const string Art = "Assets/Game/Art/UI/";
        private const string FontPath = "Assets/Game/Art/Fonts/LilitaOne SDF.asset";
        private const string OutlinePath = "Assets/Game/Art/Fonts/LilitaOne Outline.mat";
        private const string ConfigPath = "Assets/Game/Data/GameConfig.asset";
        private const int SettingsSortOrder = 20;

        private static readonly Color CardText = new(0.36f, 0.11f, 0.66f);
        private static readonly Color CardSubText = new(0.48f, 0.35f, 0.6f);
        private static readonly Color DimColor = new(0.08f, 0.03f, 0.17f, 0.8f);

        private static TMP_FontAsset _font;
        private static Material _outline;

        [MenuItem("Thread Puzzle/UI/Apply Casual UI Style")]
        private static void ApplyFromMenu()
        {
            if (EditorUtility.DisplayDialog("Apply casual UI style?",
                    "Restyles HUD / Win / Fail and adds the Settings popup in the open Gameplay scene. Parts already built are skipped.",
                    "Apply", "Cancel"))
            {
                Apply();
            }
        }

        public static string Apply()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            _outline = AssetDatabase.LoadAssetAtPath<Material>(OutlinePath);
            GameConfig config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);

            HudView hud = Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            WinScreen win = Object.FindAnyObjectByType<WinScreen>(FindObjectsInactive.Include);
            FailScreen fail = Object.FindAnyObjectByType<FailScreen>(FindObjectsInactive.Include);
            GameUIController ui = Object.FindAnyObjectByType<GameUIController>(FindObjectsInactive.Include);
            GameFeedback feedback = Object.FindAnyObjectByType<GameFeedback>(FindObjectsInactive.Include);
            GameplayController gameplay = Object.FindAnyObjectByType<GameplayController>(FindObjectsInactive.Include);
            if (_font == null || hud == null || win == null || fail == null || ui == null)
            {
                return "missing font / HUD / Win / Fail / GameUIController";
            }

            string log = BuildHud(hud);
            log += BuildWin(win);
            log += BuildFail(fail);
            SettingsPanel panel = Object.FindAnyObjectByType<SettingsPanel>(FindObjectsInactive.Include);
            if (panel == null)
            {
                panel = BuildSettings(win.transform.parent, config);
                log += "settings built; ";
            }

            SettingsController controller = ui.GetComponent<SettingsController>();
            if (controller == null)
            {
                controller = ui.gameObject.AddComponent<SettingsController>();
            }

            Set(controller, "_gameplay", gameplay);
            Set(controller, "_hud", hud);
            Set(controller, "_panel", panel);
            Set(ui, "_settings", controller);
            if (feedback != null)
            {
                Set(feedback, "_settings", controller);
            }

            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
            EditorSceneManager.SaveScene(hud.gameObject.scene);
            return log;
        }

        // ---------- HUD ----------

        private static string BuildHud(HudView hud)
        {
            Transform root = hud.transform;
            if (root.Find("LevelPill") != null)
            {
                return "hud skipped; ";
            }

            Transform restart = root.Find("RestartButton");
            if (restart != null)
            {
                Object.DestroyImmediate(restart.gameObject);
            }

            TMP_Text level = Get<TMP_Text>(hud, "_levelText");
            RectTransform pill = Sliced("LevelPill", root, "ui_pill", new Vector2(440f, 124f));
            Anchor(pill, new Vector2(0.5f, 1f), new Vector2(0f, -130f));
            if (level != null)
            {
                level.transform.SetParent(pill, false);
                Stretch((RectTransform)level.transform, new Vector2(0f, 4f));
                StyleOutline(level, 62f);
            }

            RectTransform gear = Native("SettingsButton", root, "ui_btn_square");
            Anchor(gear, new Vector2(1f, 1f), new Vector2(-105f, -130f));
            Button button = gear.gameObject.AddComponent<Button>();
            RectTransform icon = Native("Icon", gear, "ui_icon_gear");
            icon.anchoredPosition = new Vector2(0f, 4f);
            icon.GetComponent<Image>().raycastTarget = false;
            Set(hud, "_settingsButton", button);
            return "hud built; ";
        }

        // ---------- Win / Fail ----------

        private static string BuildWin(WinScreen win)
        {
            RectTransform panel = Get<RectTransform>(win, "_panel");
            if (panel == null || panel.Find("Card") != null)
            {
                return "win skipped; ";
            }

            StylePopup(win.transform, panel, new Vector2(880f, 900f));
            TMP_Text header = Ribbon(panel, 410f);
            Set(win, "_header", header);

            RectTransform card = Sliced("Card", panel, "ui_card", new Vector2(760f, 520f));
            card.anchoredPosition = new Vector2(0f, 40f);
            TMP_Text title = panel.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                title.transform.SetParent(card, false);
                ((RectTransform)title.transform).anchoredPosition = new Vector2(0f, 170f);
                StyleCard(title, 74f, CardText);
                title.text = "Level Completed!";
            }

            RectTransform star = Native("Star", card, "ui_star");
            star.anchoredPosition = new Vector2(0f, -45f);
            star.GetComponent<Image>().raycastTarget = false;

            StyleButton(panel.Find("NextButton"), "ui_btn_green", new Vector2(560f, 170f), new Vector2(0f, -330f), "NEXT");
            return "win built; ";
        }

        private static string BuildFail(FailScreen fail)
        {
            RectTransform panel = Get<RectTransform>(fail, "_panel");
            if (panel == null || panel.Find("Card") != null)
            {
                return "fail skipped; ";
            }

            StylePopup(fail.transform, panel, new Vector2(880f, 1040f));
            TMP_Text header = Ribbon(panel, 480f);
            Set(fail, "_header", header);

            RectTransform card = Sliced("Card", panel, "ui_card", new Vector2(760f, 360f));
            card.anchoredPosition = new Vector2(0f, 170f);
            TMP_Text title = panel.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                title.transform.SetParent(card, false);
                ((RectTransform)title.transform).anchoredPosition = new Vector2(0f, 50f);
                StyleCard(title, 76f, CardText);
            }

            TMP_Text subtitle = panel.Find("Subtitle")?.GetComponent<TMP_Text>();
            if (subtitle != null)
            {
                subtitle.transform.SetParent(card, false);
                ((RectTransform)subtitle.transform).anchoredPosition = new Vector2(0f, -60f);
                StyleCard(subtitle, 48f, CardSubText);
            }

            StyleButton(panel.Find("ReviveButton"), "ui_btn_blue", new Vector2(560f, 170f), new Vector2(0f, -150f), "+1 SLOT");
            StyleButton(panel.Find("RetryButton"), "ui_btn_orange", new Vector2(560f, 170f), new Vector2(0f, -350f), "RETRY");
            return "fail built; ";
        }

        // ---------- Settings ----------

        private static SettingsPanel BuildSettings(Transform uiRoot, GameConfig config)
        {
            GameObject go = new("Canvas_Settings", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            go.transform.SetParent(uiRoot, false);
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = SettingsSortOrder;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform dim = New("Dim", go.transform);
            Stretch(dim, Vector2.zero);
            dim.gameObject.AddComponent<Image>().color = DimColor;

            RectTransform panel = Sliced("Panel", go.transform, "ui_frame", new Vector2(880f, 920f));
            TMP_Text header = Ribbon(panel, 420f);
            header.text = "Settings";

            RectTransform close = Native("CloseButton", panel, "ui_btn_close");
            close.anchoredPosition = new Vector2(405f, 445f);
            Button closeButton = close.gameObject.AddComponent<Button>();

            RectTransform card = Sliced("Card", panel, "ui_card", new Vector2(760f, 420f));
            card.anchoredPosition = new Vector2(0f, 60f);
            SettingsToggleView sound = Toggle(card, "Sound", "ui_icon_sound", -235f);
            SettingsToggleView music = Toggle(card, "Music", "ui_icon_music", 0f);
            SettingsToggleView vibration = Toggle(card, "Vibration", "ui_icon_vibrate", 235f);

            RectTransform restart = Sliced("RestartButton", panel, "ui_btn_orange", new Vector2(560f, 170f));
            restart.anchoredPosition = new Vector2(0f, -300f);
            Button restartButton = restart.gameObject.AddComponent<Button>();
            ButtonLabel(restart, "RESTART");

            SettingsPanel settings = go.AddComponent<SettingsPanel>();
            Set(settings, "_group", go.GetComponent<CanvasGroup>());
            Set(settings, "_panel", panel);
            Set(settings, "_config", config);
            Set(settings, "_header", header);
            Set(settings, "_closeButton", closeButton);
            Set(settings, "_sound", sound);
            Set(settings, "_music", music);
            Set(settings, "_vibration", vibration);
            Set(settings, "_restartButton", restartButton);
            go.SetActive(false);
            return settings;
        }

        private static SettingsToggleView Toggle(Transform card, string label, string icon, float x)
        {
            RectTransform root = Native(label + "Toggle", card, "ui_toggle_on");
            root.anchoredPosition = new Vector2(x, 45f);
            Button button = root.gameObject.AddComponent<Button>();
            RectTransform glyph = Native("Icon", root, icon);
            glyph.anchoredPosition = new Vector2(0f, 6f);
            glyph.GetComponent<Image>().raycastTarget = false;
            RectTransform slash = Native("OffSlash", root, "ui_off_slash");
            slash.anchoredPosition = new Vector2(0f, 6f);
            slash.GetComponent<Image>().raycastTarget = false;
            slash.gameObject.SetActive(false);

            TMP_Text text = Text("Label", card, label, 44f);
            ((RectTransform)text.transform).anchoredPosition = new Vector2(x, -110f);
            ((RectTransform)text.transform).sizeDelta = new Vector2(230f, 70f);
            StyleCard(text, 44f, CardText);

            SettingsToggleView view = root.gameObject.AddComponent<SettingsToggleView>();
            Set(view, "_button", button);
            Set(view, "_image", root.GetComponent<Image>());
            Set(view, "_onSprite", Sprite("ui_toggle_on"));
            Set(view, "_offSprite", Sprite("ui_toggle_off"));
            Set(view, "_offOverlay", slash.gameObject);
            return view;
        }

        // ---------- Pieces ----------

        private static void StylePopup(Transform screen, RectTransform panel, Vector2 size)
        {
            Image dim = screen.Find("Dim")?.GetComponent<Image>();
            if (dim != null)
            {
                dim.color = DimColor;
            }

            Image image = panel.GetComponent<Image>();
            image.sprite = Sprite("ui_frame");
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            panel.sizeDelta = size;
        }

        private static TMP_Text Ribbon(RectTransform panel, float y)
        {
            RectTransform ribbon = Sliced("Header", panel, "ui_ribbon", new Vector2(640f, 170f));
            ribbon.anchoredPosition = new Vector2(0f, y);
            ribbon.GetComponent<Image>().raycastTarget = false;
            TMP_Text text = Text("HeaderText", ribbon, "Level 1", 80f);
            Stretch((RectTransform)text.transform, new Vector2(0f, 8f));
            StyleOutline(text, 80f);
            return text;
        }

        private static void StyleButton(Transform button, string sprite, Vector2 size, Vector2 position, string label)
        {
            if (button == null)
            {
                return;
            }

            RectTransform rect = (RectTransform)button;
            Image image = button.GetComponent<Image>();
            image.sprite = Sprite(sprite);
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.text = label;
                Stretch((RectTransform)text.transform, new Vector2(0f, 8f));
                StyleOutline(text, 72f);
            }
        }

        private static void ButtonLabel(RectTransform button, string label)
        {
            TMP_Text text = Text("Label", button, label, 72f);
            Stretch((RectTransform)text.transform, new Vector2(0f, 8f));
            StyleOutline(text, 72f);
        }

        private static void StyleOutline(TMP_Text text, float size)
        {
            text.font = _font;
            if (_outline != null)
            {
                text.fontSharedMaterial = _outline;
            }

            text.fontSize = size;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static void StyleCard(TMP_Text text, float size, Color color)
        {
            text.font = _font;
            text.fontSharedMaterial = _font.material;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
        }

        private static TMP_Text Text(string name, Transform parent, string value, float size)
        {
            RectTransform rect = New(name, parent);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform Sliced(string name, Transform parent, string sprite, Vector2 size)
        {
            RectTransform rect = New(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = Sprite(sprite);
            image.type = Image.Type.Sliced;
            rect.sizeDelta = size;
            return rect;
        }

        /// <summary>Image at its sprite's native pixel size (CLAUDE.md: native size always).</summary>
        private static RectTransform Native(string name, Transform parent, string sprite)
        {
            RectTransform rect = New(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = Sprite(sprite);
            image.SetNativeSize();
            return rect;
        }

        private static RectTransform New(string name, Transform parent)
        {
            GameObject go = new(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
        }

        private static void Stretch(RectTransform rect, Vector2 offset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = offset;
        }

        private static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

        private static T Get<T>(Object target, string field) where T : Object
        {
            SerializedObject so = new(target);
            SerializedProperty property = so.FindProperty(field);
            return property != null ? property.objectReferenceValue as T : null;
        }

        private static void Set(Object target, string field, Object value)
        {
            SerializedObject so = new(target);
            SerializedProperty property = so.FindProperty(field);
            if (property == null)
            {
                Debug.LogWarning($"[CasualUiBuilder] {target.name} has no field {field}");
                return;
            }

            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
