using ThreadPuzzle.Economy;
using ThreadPuzzle.Lives;
using ThreadPuzzle.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.EditorTools
{
    /// <summary>
    /// Thread Puzzle/UI/Build Lives (Sand Truck): makes Canvas_LifeLost + Canvas_OutOfLives from the buy panel's look
    /// (same panel, ribbon, close, green button, shared Dim), the Data/LivesConfig asset, the revive price on the Fail
    /// screen, and wires everything in the open Gameplay scene. Skips what already exists - never overwrites a prefab.
    /// </summary>
    public static class LivesUiBuilder
    {
        private const string Prefabs = "Assets/Game/Prefabs/UI/";
        private const string Source = Prefabs + "Canvas_BoosterBuy.prefab";
        private const string LifeLostPath = Prefabs + "Canvas_LifeLost.prefab";
        private const string OutOfLivesPath = Prefabs + "Canvas_OutOfLives.prefab";
        private const string ConfigPath = "Assets/Game/Data/LivesConfig.asset";
        private const string Yarn = "Assets/Game/Art/UI/Yarn/";
        private const string LivesArt = "Assets/Game/Art/UI/Lives/";
        private const int LifeLostSorting = 21;   // above Settings (20): the restart confirm opens from there
        private const int OutOfLivesSorting = 22; // like the buy panel
        private const float PictureY = 142.5f;
        private static readonly Vector2 HalfPivot = new(0.48f, 0.12f); // bottom tip of the heart halves

        [MenuItem("Thread Puzzle/UI/Build Lives (Life Lost + Out of Lives)")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[LivesUiBuilder] Stop Play first.");
                return;
            }

            LivesConfig config = Config();
            if (!System.IO.File.Exists(LifeLostPath)) BuildLifeLost();
            if (!System.IO.File.Exists(OutOfLivesPath)) BuildOutOfLives();
            AddRevivePrice();
            AddCheatButtons();
            WireScene(config);
            AssetDatabase.SaveAssets();
            Debug.Log("[LivesUiBuilder] Lives built.");
        }

        private static LivesConfig Config()
        {
            LivesConfig config = AssetDatabase.LoadAssetAtPath<LivesConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<LivesConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            return config;
        }

        // ---------------- Canvas_LifeLost ----------------

        private static void BuildLifeLost()
        {
            GameObject root = CopyBase(LifeLostPath, "Canvas_LifeLost", LifeLostSorting);
            Transform panel = root.transform.Find("Panel");
            Transform content = panel.Find("Content");
            RemoveExtras(content);
            Image ribbon = panel.Find("Header/Ribbon").GetComponent<Image>();
            ribbon.sprite = Sprite(Yarn + "yarn_banner_lifelost");

            Transform heart = content.Find("Picture");
            heart.name = "HeartWhole";
            SetSprite(heart, LivesArt + "heart_whole");
            TMP_Text heartLabel = WhiteLabel(panel.Find("Footer/BuyButton/Price"), heart, "Label", "-1", 100f, new Vector2(0f, 6f));
            RectTransform left = Half(content, "HeartLeft", LivesArt + "heart_half_left");
            RectTransform right = Half(content, "HeartRight", LivesArt + "heart_half_right");

            TMP_Text message = content.Find("Name").GetComponent<TMP_Text>();
            message.name = "Message";
            message.text = "4 LIVES LEFT";
            message.fontSize = 58f;

            Button restart = MakeTextButton(panel.Find("Footer/BuyButton"), "RestartButton", "RESTART");
            Button close = panel.Find("Header/CloseButton").GetComponent<Button>();

            LifeLostPanel view = root.AddComponent<LifeLostPanel>();
            CopyScreen(root, view);
            Wire(view, ("_ribbon", ribbon), ("_failedRibbon", Sprite(Yarn + "yarn_banner_lifelost")),
                ("_confirmRibbon", Sprite(Yarn + "yarn_banner_restart")), ("_message", message),
                ("_heartWhole", heart.gameObject), ("_heartLabel", heartLabel), ("_heartLeft", left),
                ("_heartRight", right), ("_restartButton", restart), ("_closeButton", close));
            Save(root, LifeLostPath);
        }

        // ---------------- Canvas_OutOfLives ----------------

        private static void BuildOutOfLives()
        {
            GameObject root = CopyBase(OutOfLivesPath, "Canvas_OutOfLives", OutOfLivesSorting);
            Transform panel = root.transform.Find("Panel");
            Transform content = panel.Find("Content");
            RemoveExtras(content);
            panel.Find("Header/Ribbon").GetComponent<Image>().sprite = Sprite(Yarn + "yarn_banner_outoflives");

            Transform heart = content.Find("Picture");
            heart.name = "Heart";
            SetSprite(heart, LivesArt + "heart_broken");
            TMP_Text heartLabel = WhiteLabel(panel.Find("Footer/BuyButton/Price"), heart, "Label", "0", 100f, new Vector2(0f, 6f));

            TMP_Text caption = content.Find("Name").GetComponent<TMP_Text>();
            caption.name = "Caption";
            caption.text = "NEXT LIFE IN";
            caption.fontSize = 50f;
            ((RectTransform)caption.transform).anchoredPosition = new Vector2(0f, -96f);

            RectTransform row = new GameObject("TimerRow", typeof(RectTransform)).GetComponent<RectTransform>();
            row.SetParent(content, false);
            row.anchorMin = Vector2.zero;
            row.anchorMax = Vector2.one;
            row.sizeDelta = Vector2.zero;
            // Sand bar like the heart's picture box (yarn_timer_bar), the stopwatch on its left end, navy time centred in the rest.
            NewImage(row, "Pill", Yarn + "yarn_timer_bar", new Vector2(20f, -196f));
            NewImage(row, "Stopwatch", LivesArt + "stopwatch", new Vector2(-107f, -189f));
            TMP_Text timer = Object.Instantiate(caption.gameObject, row).GetComponent<TMP_Text>();
            timer.name = "Timer";
            timer.color = new Color(0x1E / 255f, 0x2F / 255f, 0x5A / 255f); // navy ink: white would not read on the sand bar
            Material emboss = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Fonts/LilitaOne Ink White Emboss.mat");
            if (emboss != null)
            {
                timer.fontSharedMaterial = emboss; // a thin white lip under the digits, as if pressed into the sand
            }
            timer.text = "29:59";
            timer.fontSize = 68f;
            timer.alignment = TextAlignmentOptions.Center;
            RectTransform timerRect = (RectTransform)timer.transform;
            timerRect.anchorMin = timerRect.anchorMax = timerRect.pivot = new Vector2(0.5f, 0.5f);
            timerRect.sizeDelta = new Vector2(210f, 92f);
            timerRect.anchoredPosition = new Vector2(43f, -193f);

            Transform full = panel.Find("Footer/BuyButton");
            full.name = "FullButton";
            TMP_Text price = full.Find("Price").GetComponent<TMP_Text>();
            price.text = "800";
            TMP_Text word = WhiteLabel(price.transform, full, "Label", "REFILL", 62f, new Vector2(-122f, 6f));
            ((RectTransform)word.transform).sizeDelta = new Vector2(240f, 110f);
            ((RectTransform)full.Find("Coin")).anchoredPosition = new Vector2(46f, 4f);
            ((RectTransform)price.transform).anchoredPosition = new Vector2(168f, 2f);
            ((RectTransform)price.transform).sizeDelta = new Vector2(150f, 110f);

            OutOfLivesPanel view = root.AddComponent<OutOfLivesPanel>();
            CopyScreen(root, view);
            Wire(view, ("_heartLabel", heartLabel), ("_timerLabel", timer), ("_fullButton", full.GetComponent<Button>()),
                ("_priceLabel", price), ("_closeButton", panel.Find("Header/CloseButton").GetComponent<Button>()));
            Save(root, OutOfLivesPath);
        }

        // ---------------- shared pieces ----------------

        /// <summary>Copies the buy panel prefab (Dim, Panel, Header / Content / Footer) and drops its script.</summary>
        private static GameObject CopyBase(string path, string name, int sorting)
        {
            AssetDatabase.CopyAsset(Source, path);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            root.name = name;
            root.GetComponent<Canvas>().sortingOrder = sorting;
            return root;
        }

        /// <summary>The copied screen's UIScreen links (group, panel, config, header) go onto the new script.</summary>
        private static void CopyScreen(GameObject root, UIScreen target)
        {
            Boosters.BoosterBuyPopup old = root.GetComponent<Boosters.BoosterBuyPopup>();
            SerializedObject from = new(old);
            SerializedObject to = new(target);
            foreach (string field in new[] { "_group", "_panel", "_config", "_header" })
            {
                SerializedProperty source = from.FindProperty(field);
                SerializedProperty dest = to.FindProperty(field);
                if (source != null && dest != null) dest.objectReferenceValue = source.objectReferenceValue;
            }

            to.ApplyModifiedPropertiesWithoutUndo();
            Object.DestroyImmediate(old);
            CoinBarRequester requester = root.GetComponent<CoinBarRequester>();
            if (requester != null && target is LifeLostPanel)
            {
                Object.DestroyImmediate(requester); // no coins on the Life Lost panel
            }
        }

        /// <summary>The buy panel's balance line and red "not enough coins" line are not used here.</summary>
        private static void RemoveExtras(Transform content)
        {
            foreach (string name in new[] { "BalanceRow", "Message" })
            {
                Transform t = content.Find(name);
                if (t != null)
                {
                    Object.DestroyImmediate(t.gameObject);
                }
            }
        }

        private static Button MakeTextButton(Transform button, string name, string word)
        {
            button.name = name;
            Object.DestroyImmediate(button.Find("Coin").gameObject);
            Transform price = button.Find("Price");
            price.name = "Label";
            TMP_Text text = price.GetComponent<TMP_Text>();
            text.text = word;
            RectTransform rect = (RectTransform)price;
            rect.anchoredPosition = new Vector2(0f, 8f);
            rect.sizeDelta = new Vector2(500f, 110f);
            return button.GetComponent<Button>();
        }

        private static TMP_Text WhiteLabel(Transform template, Transform parent, string name, string word, float size, Vector2 position)
        {
            GameObject go = Object.Instantiate(template.gameObject, parent);
            go.name = name;
            TMP_Text text = go.GetComponent<TMP_Text>();
            text.text = word;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(240f, 140f);
            rect.anchoredPosition = position;
            return text;
        }

        /// <summary>A heart half at native size on the heart's place, pivot on the bottom tip (it tilts from there).</summary>
        private static RectTransform Half(Transform content, string name, string sprite)
        {
            RectTransform rect = NewImage(content, name, sprite, Vector2.zero);
            rect.pivot = HalfPivot;
            rect.anchoredPosition = new Vector2(0f, PictureY) + ((HalfPivot - new Vector2(0.5f, 0.5f)) * rect.sizeDelta);
            rect.gameObject.SetActive(false);
            return rect;
        }

        private static RectTransform NewImage(Transform parent, string name, string sprite, Vector2 position)
        {
            GameObject go = new(name, typeof(RectTransform), typeof(Image)) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.sprite = Sprite(sprite);
            image.raycastTarget = false;
            image.SetNativeSize();
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            return rect;
        }

        private static void SetSprite(Transform target, string sprite)
        {
            Image image = target.GetComponent<Image>();
            image.sprite = Sprite(sprite);
            image.SetNativeSize();
        }

        private static Sprite Sprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path + ".png");

        private static void Save(GameObject root, string path)
        {
            root.SetActive(true);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void Wire(Object target, params (string Field, Object Value)[] values)
        {
            SerializedObject so = new(target);
            foreach ((string field, Object value) in values)
            {
                SerializedProperty property = so.FindProperty(field);
                if (property == null)
                {
                    Debug.LogWarning("[LivesUiBuilder] No field " + field + " on " + target.GetType().Name);
                    continue;
                }

                property.objectReferenceValue = value;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- Fail screen: revive price ----------------

        /// <summary>Coin + price on the '+1 SLOT' button, the coin bar while the Fail screen is open. Skips if done.</summary>
        private static void AddRevivePrice()
        {
            string path = Prefabs + "Canvas_Fail.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Transform revive = root.transform.Find("Panel/Footer/ReviveButton");
            if (revive == null || revive.Find("Price") != null)
            {
                PrefabUtility.UnloadPrefabContents(root);
                return;
            }

            GameObject buy = PrefabUtility.LoadPrefabContents(Source);
            Transform buyButton = buy.transform.Find("Panel/Footer/BuyButton");
            TMP_Text label = revive.Find("Label").GetComponent<TMP_Text>();
            RectTransform labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.sizeDelta = new Vector2(250f, 110f);
            labelRect.anchoredPosition = new Vector2(-120f, 8f);
            label.fontSize = 60f;
            GameObject coin = Object.Instantiate(buyButton.Find("Coin").gameObject, revive);
            coin.name = "Coin";
            ((RectTransform)coin.transform).anchoredPosition = new Vector2(66f, 4f);
            GameObject price = Object.Instantiate(buyButton.Find("Price").gameObject, revive);
            price.name = "Price";
            RectTransform priceRect = (RectTransform)price.transform;
            priceRect.sizeDelta = new Vector2(130f, 110f);
            priceRect.anchoredPosition = new Vector2(186f, 2f);
            price.GetComponent<TMP_Text>().text = "150";
            PrefabUtility.UnloadPrefabContents(buy);

            if (root.GetComponent<CoinBarRequester>() == null) root.AddComponent<CoinBarRequester>();
            Wire(root.GetComponent<FailScreen>(), ("_revivePrice", price.GetComponent<TMP_Text>()));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ---------------- cheats ----------------

        /// <summary>Developer Menu: a "LIVES FULL" / "LIVES 0" row above CLOSE (the panel grows, CLOSE moves down). Skips if done.</summary>
        private static void AddCheatButtons()
        {
            const float Grow = 260f;
            const float RowY = -600f;
            const float CloseY = -740f;
            string path = Prefabs + "Canvas_Cheats.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            Transform panel = root.transform.Find("CheatPanel/Panel");
            Transform template = panel != null ? panel.Find("BoostersButton") : null;
            if (template == null || panel.Find("LivesFullButton") != null)
            {
                PrefabUtility.UnloadPrefabContents(root);
                return;
            }

            Cheats.CheatMenu menu = root.GetComponent<Cheats.CheatMenu>();
            RectTransform panelRect = (RectTransform)panel;
            panelRect.sizeDelta += new Vector2(0f, Grow);
            ((RectTransform)panel.Find("CloseButton")).anchoredPosition = new Vector2(0f, CloseY);
            CheatButton(template, "LivesFullButton", "Lives full", new Vector2(-210f, RowY), menu.RefillLives);
            CheatButton(template, "LivesEmptyButton", "Lives 0", new Vector2(210f, RowY), menu.EmptyLives);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void CheatButton(Transform template, string name, string word, Vector2 position, UnityAction call)
        {
            GameObject go = Object.Instantiate(template.gameObject, template.parent);
            go.name = name;
            ((RectTransform)go.transform).anchoredPosition = position;
            go.GetComponentInChildren<TMP_Text>(true).text = word;
            Button button = go.GetComponent<Button>();
            while (button.onClick.GetPersistentEventCount() > 0)
            {
                UnityEventTools.RemovePersistentListener(button.onClick, 0);
            }

            UnityEventTools.AddPersistentListener(button.onClick, call);
        }

        // ---------------- scene ----------------

        private static void WireScene(LivesConfig config)
        {
            GameUIController ui = Object.FindAnyObjectByType<GameUIController>(FindObjectsInactive.Include);
            if (ui == null)
            {
                Debug.LogWarning("[LivesUiBuilder] Open the Gameplay scene to wire the lives.");
                return;
            }

            GameObject uiRoot = ui.gameObject;
            LifeLostPanel lifeLost = Instance<LifeLostPanel>(uiRoot.transform, LifeLostPath);
            OutOfLivesPanel outOfLives = Instance<OutOfLivesPanel>(uiRoot.transform, OutOfLivesPath);

            if (!uiRoot.TryGetComponent(out LivesService service)) service = uiRoot.AddComponent<LivesService>();
            if (!uiRoot.TryGetComponent(out LivesController controller)) controller = uiRoot.AddComponent<LivesController>();
            Wire(service, ("_config", config));

            SerializedObject uiSo = new(ui);
            Object gameplay = uiSo.FindProperty("_gameplay").objectReferenceValue;
            Object levels = uiSo.FindProperty("_levelManager").objectReferenceValue;
            Object wallet = uiSo.FindProperty("_wallet").objectReferenceValue;
            Object counter = uiSo.FindProperty("_coinCounter").objectReferenceValue;
            Wire(controller, ("_config", config), ("_lives", service), ("_gameplay", gameplay), ("_levelManager", levels),
                ("_boosters", Object.FindAnyObjectByType<Boosters.BoosterController>(FindObjectsInactive.Include)),
                ("_wallet", wallet), ("_coinCounter", counter), ("_lifeLost", lifeLost), ("_outOfLives", outOfLives));
            Wire(ui, ("_lives", controller));

            CoinBarVisibility bar = Object.FindAnyObjectByType<CoinBarVisibility>(FindObjectsInactive.Include);
            foreach (CoinBarRequester requester in uiRoot.GetComponentsInChildren<CoinBarRequester>(true))
            {
                SerializedObject so = new(requester);
                if (so.FindProperty("_coinBar").objectReferenceValue == null) Wire(requester, ("_coinBar", bar));
            }

            Cheats.CheatMenu cheats = Object.FindAnyObjectByType<Cheats.CheatMenu>(FindObjectsInactive.Include);
            if (cheats != null) Wire(cheats, ("_lives", service));
            Cheats.QaAutoPlayer qa = uiRoot.GetComponent<Cheats.QaAutoPlayer>();
            if (qa != null) Wire(qa, ("_lives", service));
            EditorSceneManager.MarkSceneDirty(uiRoot.scene);
        }

        private static T Instance<T>(Transform uiRoot, string path) where T : Component
        {
            T existing = uiRoot.GetComponentInChildren<T>(true);
            if (existing != null)
            {
                return existing;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, uiRoot);
            go.SetActive(false);
            return go.GetComponent<T>();
        }
    }
}
