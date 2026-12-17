using ThreadPuzzle.Audio;
using ThreadPuzzle.Boosters;
using ThreadPuzzle.Economy;
using ThreadPuzzle.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.EditorTools.UI
{
    /// <summary>
    /// The shared coin bar (Sand Truck layout): Canvas_Currency sits above every popup, is OFF during gameplay and shows
    /// only while a screen that needs coins is open (win, buy panel - each has a CoinBarRequester). On the win screen's
    /// CONTINUE the won coins fly from the reward line into it (CoinFlyEffect) and it counts up. Removes the coin bar
    /// from the HUD. Parts that already exist are left alone.
    /// </summary>
    public static partial class YarnUiBuilder
    {
        private const string CurrencyCanvas = "Canvas_Currency";
        private const int CurrencyOrder = 28;   // above Win (10), Settings (20), the buy panel (22) and the intro panels (25)
        private const int SpinFrames = 12;
        private static readonly Vector2 CoinBarPlace = new(152f, -130f);

        [MenuItem("Thread Puzzle/UI/Build Coin Bar (shared, flying coins)")]
        private static void BuildCurrencyFromMenu() => Debug.Log("[YarnUiBuilder] " + BuildCurrency());

        public static string BuildCurrency()
        {
            ImportSprites();
            _font = UiFont();
            _outline = PlumOutline(_font);
            string log = CurrencyPrefab() ? "Canvas_Currency made; " : "";
            log += Edit("Canvas_HUD", NoHudCoins) ? "coin bar off the HUD; " : "";
            log += Edit("Canvas_Win", WinRequests) ? "win screen asks for the bar; " : "";
            log += Edit(BuyCanvas, Requests) ? "buy panel asks for the bar; " : "";
            log += CoinSound() ? "coin sound; " : "";
            log += CurrencyLinks();
            AssetDatabase.SaveAssets();
            return log;
        }

        private static bool CurrencyPrefab()
        {
            string path = UiPrefabs + CurrencyCanvas + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                return false;
            }

            GameObject hud = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabs + "Canvas_HUD.prefab");
            GameObject root = new(CurrencyCanvas, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup)) { layer = hud.layer };
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CurrencyOrder;
            EditorUtility.CopySerialized(hud.GetComponent<CanvasScaler>(), root.GetComponent<CanvasScaler>());
            CanvasGroup group = root.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            RectTransform bar = NewImage("CoinBar", root.transform, "coin_bar", Vector2.zero);
            bar.anchorMin = bar.anchorMax = new Vector2(0f, 1f);
            bar.anchoredPosition = CoinBarPlace;
            RectTransform icon = NewImage("Coin", bar, "coin_small", new Vector2(-88f, 1f));
            TMP_Text count = NewLabel("CoinText", bar, new Vector2(26f, 2f), new Vector2(150f, 70f), "150", 46f, true);

            RectTransform flight = Stretched("FlyingCoins", root.transform);
            RectTransform template = NewImage("CoinTemplate", flight, "coin_spin_00", Vector2.zero);
            template.gameObject.SetActive(false);

            CoinCounterView counter = root.AddComponent<CoinCounterView>();
            Wire(counter, ("_label", count), ("_punchTarget", bar), ("_coinIcon", icon));
            CoinFlyEffect fly = root.AddComponent<CoinFlyEffect>();
            Wire(fly, ("_coinTemplate", template), ("_counter", counter));
            SerializedObject so = new(fly);
            SerializedProperty frames = so.FindProperty("_spinFrames");
            frames.arraySize = SpinFrames;
            for (int i = 0; i < SpinFrames; i++)
            {
                frames.GetArrayElementAtIndex(i).objectReferenceValue = Sprite("coin_spin_" + i.ToString("00"));
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            CoinBarVisibility visibility = root.AddComponent<CoinBarVisibility>();
            Wire(visibility, ("_group", group));
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return true;
        }

        private static bool NoHudCoins(Transform root)
        {
            Transform bar = root.Find("CoinBar");
            bool found = bar != null; // checked BEFORE removing: a destroyed object compares equal to null
            Remove(bar);
            return found;
        }

        private static bool WinRequests(Transform root)
        {
            bool changed = Requests(root);
            WinScreen screen = root.GetComponent<WinScreen>();
            SerializedObject so = new(screen);
            SerializedProperty icon = so.FindProperty("_rewardIcon");
            Transform coin = root.Find("Panel/RewardCoin");
            if (icon.objectReferenceValue == null && coin != null)
            {
                icon.objectReferenceValue = coin;
                so.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }

            return changed;
        }

        private static bool Requests(Transform root)
        {
            if (root.GetComponent<CoinBarRequester>() != null)
            {
                return false;
            }

            root.gameObject.AddComponent<CoinBarRequester>();
            return true;
        }

        private static bool CoinSound()
        {
            AudioLibrarySO library = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(LibraryPath);
            AssetDatabase.ImportAsset(SfxFolder + "coin.wav");
            SerializedObject so = new(library);
            bool changed = Sound(so.FindProperty("_coin"), 0.7f, 0.06f, "coin");
            if (changed)
            {
                so.FindProperty("_coin").FindPropertyRelative("minInterval").floatValue = 0.04f;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }

        /// <summary>Open Gameplay scene: an (off) instance of Canvas_Currency and its scene links.</summary>
        private static string CurrencyLinks()
        {
            GameUIController ui = Find<GameUIController>();
            if (ui == null)
            {
                return "open the Gameplay scene to link the coin bar; ";
            }

            CoinBarVisibility bar = Find<CoinBarVisibility>();
            if (bar == null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabs + CurrencyCanvas + ".prefab");
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, ui.transform);
                instance.SetActive(false);
                bar = instance.GetComponent<CoinBarVisibility>();
            }

            CoinCounterView counter = bar.GetComponent<CoinCounterView>();
            CoinFlyEffect fly = bar.GetComponent<CoinFlyEffect>();
            Wire(counter, ("_wallet", ui.GetComponent<CoinWallet>()));
            Wire(ui, ("_coinCounter", counter), ("_coinFly", fly));
            GameFeedback feedback = Find<GameFeedback>();
            if (feedback != null)
            {
                Wire(feedback, ("_coinFly", fly));
            }

            foreach (CoinBarRequester requester in Object.FindObjectsByType<CoinBarRequester>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Wire(requester, ("_coinBar", bar));
            }

            EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
            return "scene linked (save the scene); ";
        }
    }
}
