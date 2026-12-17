using ThreadPuzzle.Boosters;
using ThreadPuzzle.Economy;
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
    /// Coins and the buy panel, plus the HUD's party pieces: the coin counter, the confetti cannons that fire the moment
    /// a level is won, the hard-level warning in the middle of the screen, the win screen's reward line, the buy panel
    /// (Canvas_BoosterBuy, made from the intro panel's layout) and its links in the open Gameplay scene. Every part is
    /// skipped when it is already there, so hand tuning on the prefabs is safe.
    /// </summary>
    public static partial class YarnUiBuilder
    {
        private const string BuyCanvas = "Canvas_BoosterBuy";
        private const string EconomyPath = "Assets/Game/Data/Economy.asset";
        private const int PartyOrder = 15;  // above the win screen (10): the confetti keeps falling over it
        private const int BuyOrder = 22;    // above Settings, below the intro panels
        private static readonly Color Warning = new(0.86f, 0.16f, 0.22f);

        // power-up type (BoosterType index), big picture, price in coins
        private static readonly (int Type, string Picture, int Price)[] Shop = { (0, "pic_slot", 150), (1, "pic_pick", 120), (2, "pic_shuffle", 80) };

        [MenuItem("Thread Puzzle/UI/Build Coins, Buy Panel + HUD Party")]
        private static void BuildEconomyFromMenu() => Debug.Log("[YarnUiBuilder] " + BuildEconomy());

        public static string BuildEconomy()
        {
            ImportSprites();
            _font = UiFont();
            _outline = PlumOutline(_font);
            string log = Edit("Canvas_HUD", HudParty) ? "HUD parts; " : "";
            log += Edit("Canvas_Win", WinReward) ? "win reward; " : "";
            log += BuyPanel() ? "buy panel; " : "";
            log += ShopData();
            log += SceneLinks();
            AssetDatabase.SaveAssets();
            return log;
        }

        private static bool HudParty(Transform root)
        {
            HudView hud = root.GetComponent<HudView>();
            bool changed = false;
            if (root.Find("CoinBar") == null)
            {
                RectTransform bar = NewImage("CoinBar", root, "coin_bar", Vector2.zero);
                bar.anchorMin = bar.anchorMax = new Vector2(0f, 1f);
                bar.anchoredPosition = new Vector2(152f, -130f);
                bar.SetSiblingIndex(1);
                NewImage("Coin", bar, "coin_small", new Vector2(-88f, 1f));
                TMP_Text count = NewLabel("CoinText", bar, new Vector2(26f, 2f), new Vector2(150f, 70f), "150", 46f, true);
                Wire(hud, ("_coinText", count));
                changed = true;
            }

            if (root.Find("DifficultySplash") == null)
            {
                Remove(root.Find("DifficultyBanner")); // the older ribbon that dropped in under the pill
                RectTransform splash = Stretched("DifficultySplash", root);
                RectTransform edges = Stretched("Vignette", splash);
                Image vignette = edges.gameObject.AddComponent<Image>();
                vignette.sprite = Sprite("vignette");
                vignette.raycastTarget = false;
                RectTransform emblem = NewImage("Emblem", splash, "emblem_hard", new Vector2(0f, 140f));
                DifficultyBanner show = splash.gameObject.AddComponent<DifficultyBanner>();
                Wire(show, ("_ribbon", emblem.GetComponent<Image>()), ("_vignette", vignette));
                splash.gameObject.SetActive(false);
                Wire(hud, ("_banner", show));
                SerializedObject so = new(hud);
                SetSprites(so.FindProperty("_bannerSprites"), null, "emblem_hard", "emblem_super");
                SerializedProperty colours = so.FindProperty("_difficultyColors");
                colours.arraySize = 3;
                colours.GetArrayElementAtIndex(1).colorValue = new Color(1f, 0.30f, 0.22f);  // danger red (word under the pill + screen edges)
                colours.GetArrayElementAtIndex(2).colorValue = new Color(0.70f, 0.42f, 1f);  // violet
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            if (root.Find("Party") == null)
            {
                RectTransform party = Stretched("Party", root);
                Canvas canvas = party.gameObject.AddComponent<Canvas>(); // own batch: its mesh changes every frame while pieces fly
                canvas.overrideSorting = true;
                canvas.sortingOrder = PartyOrder;
                UiConfetti confetti = party.gameObject.AddComponent<UiConfetti>();
                confetti.raycastTarget = false;
                Wire(confetti, ("_pieces", Sprite("confetti")));
                Wire(hud, ("_party", confetti));
                // the same paper, colours and cannon places as the win screen's own volley
                WinScreen win = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabs + "Canvas_Win.prefab").GetComponent<WinScreen>();
                SerializedObject from = new(win);
                SerializedObject to = new(hud);
                foreach (string field in new[] { "_cannon", "_partyColors", "_cannonOrigin", "_cannonAngle" })
                {
                    to.CopyFromSerializedProperty(from.FindProperty(field));
                }

                to.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            return changed;
        }

        private static bool WinReward(Transform root)
        {
            RectTransform panel = (RectTransform)root.Find("Panel");
            if (panel.Find("RewardText") != null)
            {
                return false;
            }

            NewImage("RewardCoin", panel, "coin_small", new Vector2(-66f, -302f));
            TMP_Text reward = NewLabel("RewardText", panel, new Vector2(64f, -300f), new Vector2(180f, 80f), "+20", 62f, true);
            reward.alignment = TextAlignmentOptions.Left;
            WinScreen screen = root.GetComponent<WinScreen>();
            Wire(screen, ("_rewardText", reward));
            SerializedObject so = new(screen);
            so.FindProperty("_cannonVolleys").intValue = 1; // the first volley now fires on the HUD the moment the level is won
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        /// <summary>Canvas_BoosterBuy: the intro panel's canvas (same panel, dim, corner spools) with the buy content.</summary>
        private static bool BuyPanel()
        {
            string path = UiPrefabs + BuyCanvas + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(UiPrefabs + "Canvas_Tutorial.prefab");
            root.name = BuyCanvas;
            root.GetComponent<Canvas>().sortingOrder = BuyOrder;
            TutorialPopup old = root.GetComponent<TutorialPopup>();
            SerializedObject before = new(old);
            Object group = before.FindProperty("_group").objectReferenceValue;
            Object config = before.FindProperty("_config").objectReferenceValue;
            Object.DestroyImmediate(old);

            RectTransform panel = (RectTransform)root.transform.Find("Panel");
            Set(panel.Find("Header"), "banner_buy");
            Image picture = panel.Find("Icon").GetComponent<Image>();
            picture.name = "Picture";
            Set(picture.transform, "pic_pick");
            TMP_Text name = panel.Find("Title").GetComponent<TMP_Text>();
            name.name = "Name";
            name.text = "Pick x1";
            TMP_Text balance = panel.Find("Body").GetComponent<TMP_Text>();
            balance.name = "Balance";
            Centre(balance.transform, new Vector2(38f, -206f), new Vector2(520f, 60f));
            Label(balance.transform, "You have 150", 44f, false);
            balance.textWrappingMode = TextWrappingModes.NoWrap;
            NewImage("BalanceCoin", panel, "coin_small", new Vector2(-186f, -204f));
            TMP_Text message = NewLabel("Message", panel, new Vector2(0f, -290f), new Vector2(700f, 90f), "Not enough coins - win levels to earn more!", 34f, false);
            message.color = Warning;
            message.textWrappingMode = TextWrappingModes.Normal;
            message.gameObject.SetActive(false);

            Transform buy = panel.Find("OkButton");
            buy.name = "BuyButton";
            TMP_Text price = buy.Find("Label").GetComponent<TMP_Text>();
            price.name = "Price";
            Centre(price.transform, new Vector2(44f, 2f), new Vector2(300f, 110f));
            price.text = "120";
            NewImage("Coin", buy, "coin", new Vector2(-104f, 4f));

            RectTransform close = NewImage("CloseButton", panel, "close", new Vector2(356f, 330f));
            close.GetComponent<Image>().raycastTarget = true;
            Button closeButton = close.gameObject.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();

            BoosterBuyPopup popup = root.AddComponent<BoosterBuyPopup>();
            Wire(popup, ("_group", group), ("_panel", panel), ("_config", config), ("_picture", picture), ("_nameText", name), ("_priceText", price),
                ("_balanceText", balance), ("_message", message), ("_buyButton", buy.GetComponent<Button>()), ("_closeButton", closeButton));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            return true;
        }

        private static TMP_Text NewLabel(string name, Transform parent, Vector2 position, Vector2 size, string word, float fontSize, bool outlined)
        {
            GameObject go = new(name, typeof(RectTransform), typeof(TextMeshProUGUI)) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            Centre(go.transform, position, size);
            Label(go.transform, word, fontSize, outlined);
            TMP_Text text = go.GetComponent<TMP_Text>();
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        /// <summary>Big pictures and prices in the BoosterCatalog (a price that was changed by hand is kept), and the Economy asset.</summary>
        private static string ShopData()
        {
            if (AssetDatabase.LoadAssetAtPath<EconomyConfig>(EconomyPath) == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<EconomyConfig>(), EconomyPath);
            }

            SerializedObject boosters = new(AssetDatabase.LoadAssetAtPath<Object>(BoostersPath));
            SerializedProperty defs = boosters.FindProperty("_boosters");
            bool changed = false;
            for (int i = 0; i < defs.arraySize; i++)
            {
                SerializedProperty def = defs.GetArrayElementAtIndex(i);
                foreach ((int type, string picture, int price) in Shop)
                {
                    if (def.FindPropertyRelative("_type").enumValueIndex == type && def.FindPropertyRelative("_picture").objectReferenceValue == null)
                    {
                        def.FindPropertyRelative("_picture").objectReferenceValue = Sprite(picture);
                        def.FindPropertyRelative("_price").intValue = price;
                        def.FindPropertyRelative("_buyAmount").intValue = 1;
                        changed = true;
                    }
                }
            }

            boosters.ApplyModifiedPropertiesWithoutUndo();
            return changed ? "shop prices + pictures; " : "";
        }

        /// <summary>Open Gameplay scene: the wallet on the UI root, an (off) instance of the buy panel, and the links between them.</summary>
        private static string SceneLinks()
        {
            GameUIController ui = Find<GameUIController>();
            BoosterController bar = Find<BoosterController>();
            if (ui == null || bar == null)
            {
                return "open the Gameplay scene to link the wallet; ";
            }

            if (!ui.TryGetComponent(out CoinWallet wallet))
            {
                wallet = ui.gameObject.AddComponent<CoinWallet>();
            }

            EconomyConfig economy = AssetDatabase.LoadAssetAtPath<EconomyConfig>(EconomyPath);
            Wire(wallet, ("_config", economy));
            BoosterBuyPopup popup = Find<BoosterBuyPopup>();
            if (popup == null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabs + BuyCanvas + ".prefab");
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, bar.transform.parent);
                instance.SetActive(false);
                popup = instance.GetComponent<BoosterBuyPopup>();
            }

            Wire(ui, ("_wallet", wallet), ("_economy", economy));
            Wire(bar, ("_wallet", wallet), ("_buyPopup", popup));
            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            return "scene linked (save the scene); ";
        }
    }
}
