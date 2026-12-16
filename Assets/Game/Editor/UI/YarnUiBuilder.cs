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
    /// Puts the yarn UI (Sand Truck layout, our knitted look) on the open Gameplay scene: HUD, power-ups, Settings, Win,
    /// Fail and the NEW FEATURE popup. Scripts and wiring stay; only sprites, sizes, positions and labels change.
    /// Positions are the mockup's pixels inside each panel sprite (from its top-left corner), every image native size.
    /// Runs once: a scene that already has the look is left alone, so later hand edits are safe.
    /// </summary>
    public static class YarnUiBuilder
    {
        private const string Art = "Assets/Game/Art/UI/Yarn/yarn_";
        private const string FontPath = "Assets/Game/Art/Fonts/LilitaOne SDF.asset";
        private const string OutlinePath = "Assets/Game/Art/Fonts/LilitaOne Outline.mat";
        private const string PlumPath = "Assets/Game/Art/Fonts/LilitaOne Outline Plum.mat";
        private const string DoneMarker = "YarnBallLeft";
        private const float BoosterStep = 196f;
        private static readonly Color Ink = new(0.36f, 0.10f, 0.23f);
        private static readonly Color Dim = new(0.10f, 0.03f, 0.07f, 0.8f);
        private static readonly string[] BoosterIcons = { "icon_slot", "icon_undo", "icon_shuffle" };
        private static readonly string[] FeaturePictures = { "feat_mystery", "feat_frozen", "feat_chained", "feat_linked", "feat_key", "feat_hidden" };

        private static TMP_FontAsset _font;
        private static Material _outline;

        [MenuItem("Thread Puzzle/UI/Apply Yarn UI (Sand Truck layout)")]
        private static void ApplyFromMenu() => Debug.Log("[YarnUiBuilder] " + Apply());

        public static string Apply()
        {
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            _outline = PlumOutline();
            HudView hud = Find<HudView>();
            SettingsPanel settings = Find<SettingsPanel>();
            WinScreen win = Find<WinScreen>();
            FailScreen fail = Find<FailScreen>();
            TutorialPopup feature = Find<TutorialPopup>();
            if (_font == null || _outline == null || hud == null || settings == null || win == null || fail == null || feature == null)
            {
                return "open the Gameplay scene first (a screen or the font is missing)";
            }

            if (settings.transform.Find("Panel/" + DoneMarker) != null)
            {
                return "skipped - already built";
            }

            ImportSprites();
            Hud(hud.transform);
            Settings(settings.transform);
            Win(win);
            Fail(fail);
            Feature(feature.transform);
            Catalogs();
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
            return "yarn UI applied";
        }

        /// <summary>White text with a dark plum outline, same as the words drawn on the ribbons (the old navy outline stays for other uses).</summary>
        private static Material PlumOutline()
        {
            Material plum = AssetDatabase.LoadAssetAtPath<Material>(PlumPath);
            Material source = AssetDatabase.LoadAssetAtPath<Material>(OutlinePath);
            if (plum != null || source == null)
            {
                return plum;
            }

            plum = new Material(source);
            plum.SetColor("_OutlineColor", new Color(0.137f, 0.031f, 0.094f));
            plum.SetColor("_UnderlayColor", new Color(0.137f, 0.031f, 0.094f, 0.85f));
            AssetDatabase.CreateAsset(plum, PlumPath);
            return plum;
        }

        // ---------------------------------------------------------------- screens

        private static void Hud(Transform hud)
        {
            Set(hud.Find("LevelPill"), "level_bar");
            Label(hud.Find("LevelPill/LevelText"), null, 50f, true);
            Transform gear = hud.Find("SettingsButton");
            Set(gear, "button_settings");
            ((RectTransform)gear).anchoredPosition = new Vector2(-90f, -130f);
            Remove(gear.Find("Icon"));

            Transform bar = hud.Find("BoosterBar");
            for (int i = 0; i < bar.childCount; i++)
            {
                Transform booster = bar.GetChild(i);
                Set(booster, "booster_box");
                ((RectTransform)booster).anchoredPosition = new Vector2((i - ((bar.childCount - 1) * 0.5f)) * BoosterStep, 0f);
                Set(booster.Find("Icon"), BoosterIcons[Mathf.Min(i, BoosterIcons.Length - 1)]);
                Remove(booster.Find("Lock/LockIcon"));
                RectTransform plate = NewImage("LevelPlate", booster.Find("Lock"), "booster_level_bar", new Vector2(0f, -60f));
                plate.SetAsFirstSibling();
                Transform level = booster.Find("Lock/LockLevel");
                Label(level, null, 30f, true);
                ((RectTransform)level).anchoredPosition = new Vector2(0f, -58f);
                Vector2 corner = new(54f, -54f);
                Set(booster.Find("Count"), "booster_count");
                ((RectTransform)booster.Find("Count")).anchoredPosition = corner;
                Label(booster.Find("Count/Value"), null, 36f, false);
                Set(booster.Find("Plus"), "booster_plus");
                ((RectTransform)booster.Find("Plus")).anchoredPosition = corner;
                Wire(booster.GetComponent<BoosterButtonView>(), ("_unlockedSprite", Sprite("booster_box")), ("_lockedSprite", Sprite("booster_locked")));
            }

            Transform hand = hud.Find("TutorialHand/Hand");
            Set(hand, "hand");
            RectTransform handRect = (RectTransform)hand;
            // Fingertip of the art, as a share of the picture: it has to sit on the parent's pivot.
            handRect.pivot = new Vector2(0.17f, 0.95f);
            handRect.anchoredPosition = Vector2.zero;
        }

        private static void Settings(Transform screen)
        {
            RectTransform panel = Panel(screen, "panel_settings");
            Title(panel, "SETTINGS");
            Transform close = panel.Find("CloseButton");
            Set(close, "close");
            Place(close, panel, 806f, 96f);
            close.SetAsLastSibling();
            Transform card = panel.Find("Card");
            string[] toggles = { "SoundToggle", "MusicToggle", "VibrationToggle" };
            string[] icons = { "sound", "music", "haptics" };
            for (int i = 0; i < toggles.Length; i++)
            {
                Transform toggle = card.Find(toggles[i]);
                toggle.SetParent(panel, false);
                Set(toggle, icons[i]);
                Place(toggle, panel, 424f + ((i - 1) * 205f), 337f);
                Remove(toggle.Find("Icon"));
                Transform slash = toggle.Find("OffSlash");
                Set(slash, "red_line");
                ((RectTransform)slash).anchoredPosition = new Vector2(0f, 28f);
                Sprite sprite = Sprite(icons[i]);
                Wire(toggle.GetComponent<SettingsToggleView>(), ("_onSprite", sprite), ("_offSprite", sprite));
            }

            Remove(card);
            ActionButton(panel.Find("RestartButton"), panel, "button_teal", "RESTART", 592f);
            Balls(panel, "teal", "yellow");
        }

        private static void Fail(FailScreen screen)
        {
            RectTransform panel = Panel(screen.transform, "panel_fail");
            Remove(panel.Find("Header"));
            Wire(screen, ("_header", null));
            Transform card = panel.Find("Card");
            Transform title = card.Find("Title");
            title.SetParent(panel, false);
            TitleText(title, panel, "OUT OF SPACE!");
            Transform note = card.Find("Subtitle");
            note.SetParent(panel, false);
            Label(note, "THE RACK IS FULL!", 50f, false);
            Place(note, panel, 424f, 564f, new Vector2(700f, 80f));
            Remove(card);
            Place(NewImage("Picture", panel, "pic_fail", Vector2.zero), panel, 424f, 366f);
            ActionButton(panel.Find("ReviveButton"), panel, "button_teal", "+1 SLOT", 700f);
            ActionButton(panel.Find("RetryButton"), panel, "button_green", "RETRY", 886f);
            Balls(panel, "pink", "teal");
        }

        private static void Feature(Transform screen)
        {
            RectTransform panel = Panel(screen, "panel_feature");
            Transform header = panel.Find("Header");
            Remove(header.Find("HeaderText"));
            Set(header, "banner_feature");
            Place(header, panel, 424f, 110f);
            Transform card = panel.Find("Card");
            Transform icon = card.Find("Icon");
            icon.SetParent(panel, false);
            Set(icon, FeaturePictures[0]);
            Place(icon, panel, 424f, 436f, new Vector2(572f, 312f));
            icon.GetComponent<Image>().preserveAspect = true;
            Transform title = card.Find("Title");
            title.SetParent(panel, false);
            Label(title, null, 68f, false);
            Place(title, panel, 424f, 690f, new Vector2(740f, 90f));
            Transform body = card.Find("Body");
            body.SetParent(panel, false);
            Label(body, null, 42f, false);
            Place(body, panel, 424f, 824f, new Vector2(720f, 170f));
            Remove(card);
            header.SetAsLastSibling();
            ActionButton(panel.Find("OkButton"), panel, "button_green", "GOT IT!", 1006f);
            Balls(panel, "yellow", "pink");
        }

        private static void Win(WinScreen screen)
        {
            Transform root = screen.transform;
            root.Find("Dim").GetComponent<Image>().color = Dim;
            RectTransform panel = (RectTransform)root.Find("Panel");
            Object.DestroyImmediate(panel.GetComponent<Image>());
            panel.sizeDelta = new Vector2(890f, 1500f);

            RectTransform flares = NewImage("Flares", panel, "flares", new Vector2(0f, -130f));
            flares.SetAsFirstSibling();
            Transform header = panel.Find("Header");
            Set(header, "banner_win");
            ((RectTransform)header).anchoredPosition = new Vector2(0f, 560f);
            Transform level = header.Find("HeaderText");
            level.SetParent(panel, false);
            Label(level, null, 72f, true);
            Centre(level, new Vector2(0f, 395f), new Vector2(700f, 100f));

            NewImage("StarsInlet", panel, "stars_inlet", new Vector2(0f, 215f));
            RectTransform[] stars =
            {
                NewImage("Star_Left", panel, "star_left", new Vector2(-242f, 205f)),
                NewImage("Star_Big", panel, "star_big", new Vector2(-2f, 233f)),
                NewImage("Star_Right", panel, "star_right", new Vector2(239f, 205f))
            };
            SerializedObject so = new(screen);
            SerializedProperty list = so.FindProperty("_stars");
            list.arraySize = stars.Length;
            for (int i = 0; i < stars.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = stars[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            NewImage("Ball_Pink", panel, "ball_pink", new Vector2(8f, -60f));
            NewImage("Ball_Teal", panel, "ball_teal", new Vector2(-88f, -190f));
            NewImage("Ball_Yellow", panel, "ball_yellow", new Vector2(104f, -190f));
            Remove(panel.Find("Card"));
            Transform next = panel.Find("NextButton");
            Set(next, "button_green");
            ((RectTransform)next).anchoredPosition = new Vector2(0f, -440f);
            Label(next.Find("Label"), "CONTINUE", 74f, true);
        }

        private static void Catalogs()
        {
            BoosterCatalog boosters = AssetDatabase.LoadAssetAtPath<BoosterCatalog>("Assets/Game/Data/BoosterCatalog.asset");
            SetIcons(boosters, "_boosters", BoosterIcons);
            FeatureTutorialCatalog tutorials = AssetDatabase.LoadAssetAtPath<FeatureTutorialCatalog>("Assets/Game/Data/FeatureTutorials.asset");
            SetIcons(tutorials, "_tutorials", FeaturePictures);
            AssetDatabase.SaveAssets();
        }

        private static void SetIcons(Object catalog, string listName, string[] sprites)
        {
            SerializedObject so = new(catalog);
            SerializedProperty list = so.FindProperty(listName);
            for (int i = 0; i < list.arraySize && i < sprites.Length; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("_icon").objectReferenceValue = Sprite(sprites[i]);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- parts

        private static RectTransform Panel(Transform screen, string sprite)
        {
            screen.Find("Dim").GetComponent<Image>().color = Dim;
            Transform panel = screen.Find("Panel");
            Set(panel, sprite);
            return (RectTransform)panel;
        }

        private static void Title(RectTransform panel, string word)
        {
            Transform header = panel.Find("Header");
            Transform label = header.Find("HeaderText");
            label.SetParent(panel, false);
            Remove(header);
            TitleText(label, panel, word);
        }

        private static void TitleText(Transform label, RectTransform panel, string word)
        {
            Label(label, word, 70f, true);
            Place(label, panel, 424f, 76f, new Vector2(600f, 110f));
        }

        private static void ActionButton(Transform button, RectTransform panel, string sprite, string word, float y)
        {
            Set(button, sprite);
            Place(button, panel, 424f, y);
            Label(button.Find("Label"), word, 70f, true);
        }

        private static void Balls(RectTransform panel, string left, string right)
        {
            float bottom = panel.sizeDelta.y - 62f;
            RectTransform a = NewImage(DoneMarker, panel, "ball_small_" + left, Vector2.zero);
            Place(a, panel, 34f, bottom);
            RectTransform b = NewImage("YarnBallRight", panel, "ball_small_" + right, Vector2.zero);
            Place(b, panel, 822f, bottom + 10f);
        }

        private static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        private static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");

        private static void Set(Transform target, string sprite)
        {
            Image image = target.GetComponent<Image>();
            image.sprite = Sprite(sprite);
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.SetNativeSize();
        }

        private static RectTransform NewImage(string name, Transform parent, string sprite, Vector2 position)
        {
            GameObject go = new(name, typeof(RectTransform), typeof(Image)) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            Set(go.transform, sprite);
            go.GetComponent<Image>().raycastTarget = false;
            RectTransform rect = (RectTransform)go.transform;
            rect.anchoredPosition = position;
            return rect;
        }

        /// <summary>Centres a child on a pixel of the panel sprite (x from the left, y from the top).</summary>
        private static void Place(Transform child, RectTransform panel, float x, float y, Vector2? size = null)
        {
            RectTransform rect = (RectTransform)child;
            Centre(rect, new Vector2(x - (panel.sizeDelta.x * 0.5f), (panel.sizeDelta.y * 0.5f) - y), size ?? rect.sizeDelta);
        }

        private static void Centre(Transform child, Vector2 position, Vector2 size)
        {
            RectTransform rect = (RectTransform)child;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void Label(Transform target, string word, float size, bool outlined)
        {
            TMP_Text text = target.GetComponent<TMP_Text>();
            text.font = _font;
            text.fontSharedMaterial = outlined ? _outline : _font.material;
            text.color = outlined ? Color.white : Ink;
            text.fontSize = size;
            text.enableAutoSizing = false;
            text.alignment = TextAlignmentOptions.Center;
            if (word != null)
            {
                text.text = word;
            }
        }

        private static void Remove(Transform target)
        {
            if (target != null)
            {
                Object.DestroyImmediate(target.gameObject);
            }
        }

        private static void Wire(Object target, params (string Field, Object Value)[] values)
        {
            SerializedObject so = new(target);
            foreach ((string field, Object value) in values)
            {
                so.FindProperty(field).objectReferenceValue = value;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ImportSprites()
        {
            string folder = Art.Substring(0, Art.LastIndexOf('/'));
            AssetDatabase.Refresh();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single && !importer.mipmapEnabled)
                {
                    continue;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
        }
    }
}
