using ThreadPuzzle.Boosters;
using ThreadPuzzle.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ThreadPuzzle.EditorTools
{
    /// <summary>
    /// Thread Puzzle/UI/Build Buy Panel Coin Toast: on Canvas_BoosterBuy the red "Not enough coins" line and the
    /// "You have N" balance line go (developer 2026-12-18: the coin bar at the top already shows the coins), the name
    /// line moves to the middle of the space they leave, and the "NOT ENOUGH COINS!" toast (yarn_toast_coins, RiseToast)
    /// is added under the panel. Skips if the toast already exists - never overwrites a designer's edits.
    /// </summary>
    public static class CoinToastBuilder
    {
        private const string PrefabPath = "Assets/Game/Prefabs/UI/Canvas_BoosterBuy.prefab";
        private const string ToastSprite = "Assets/Game/Art/UI/Yarn/yarn_toast_coins.png";
        private const string CoinSprite = "Assets/Game/Art/UI/Coin/st_coin_bar_icon.png";
        private const float PanelGap = 28f;      // plate top below the panel's bottom edge
        private const float PlateHeight = 140f;
        private const float PlateLift = 11f;     // the plate sits this far above the sprite's centre (shadow room below)
        private const float PictureBottom = -42f; // the picture box's lower edge on yarn_panel_feature
        private static readonly Color Title = new(0x1E / 255f, 0x2F / 255f, 0x5A / 255f);
        private static readonly Color Body = new(0x2B / 255f, 0x3A / 255f, 0x5E / 255f);

        [MenuItem("Thread Puzzle/UI/Build Buy Panel Coin Toast")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[CoinToastBuilder] Stop Play first.");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            if (root.transform.Find("CoinToast") != null)
            {
                PrefabUtility.UnloadPrefabContents(root);
                Debug.Log("[CoinToastBuilder] Toast already there - nothing changed.");
                return;
            }

            BoosterBuyPopup popup = root.GetComponent<BoosterBuyPopup>();
            RectTransform panel = (RectTransform)root.transform.Find("Panel");
            Transform content = panel.Find("Content");
            TMP_Text name = content.Find("Name").GetComponent<TMP_Text>();
            Remove(content.Find("BalanceRow"));
            Remove(content.Find("Message"));
            RectTransform buy = (RectTransform)panel.Find("Footer/BuyButton");
            float buttonTop = buy.anchoredPosition.y + (buy.sizeDelta.y * 0.5f);
            ((RectTransform)name.transform).anchoredPosition = new Vector2(0f, Mathf.Round((PictureBottom + buttonTop) * 0.5f));

            RectTransform toast = NewImage("CoinToast", root.transform, ToastSprite);
            float plateCentre = -(panel.sizeDelta.y * 0.5f) - PanelGap - (PlateHeight * 0.5f);
            toast.anchoredPosition = new Vector2(0f, plateCentre - PlateLift);
            toast.gameObject.AddComponent<CanvasGroup>();
            toast.gameObject.AddComponent<RiseToast>();

            float left = -(toast.sizeDelta.x * 0.5f) + 20f;  // the plate's left edge (20 px shadow room)
            RectTransform coin = NewImage("Coin", toast, CoinSprite);
            coin.anchoredPosition = new Vector2(left + 18f + (coin.sizeDelta.x * 0.5f), PlateLift);
            float textLeft = left + 18f + coin.sizeDelta.x + 8f;
            float textRight = -left - 16f;
            float textX = (textLeft + textRight) * 0.5f;
            Text(name, toast, "Title", "NOT ENOUGH COINS!", 46f, Title, new Vector2(textX, PlateLift + 20f), textRight - textLeft);
            Text(name, toast, "Hint", "Win levels to earn more", 30f, Body, new Vector2(textX, PlateLift - 26f), textRight - textLeft);
            toast.gameObject.SetActive(false);

            SerializedObject so = new(popup);
            so.FindProperty("_balanceText").objectReferenceValue = null;
            so.FindProperty("_message").objectReferenceValue = null;
            so.FindProperty("_toast").objectReferenceValue = toast.GetComponent<RiseToast>();
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[CoinToastBuilder] Buy panel toast built.");
        }

        private const string ToastPrefab = "Assets/Game/Prefabs/UI/CoinToast.prefab";

        /// <summary>
        /// The toast is used on several screens, so it becomes ONE prefab (Prefabs/UI/CoinToast): the buy panel's own
        /// toast turns into an instance of it, and the Fail screen (+1 SLOT) and Out of Lives (REFILL) get one each, under
        /// their panel. Each instance only sets its place. Skips screens that already have one.
        /// </summary>
        [MenuItem("Thread Puzzle/UI/Share Coin Toast (Fail + Out of Lives)")]
        public static void Share()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[CoinToastBuilder] Stop Play first.");
                return;
            }

            GameObject prefab = MakePrefab();
            if (prefab == null)
            {
                return;
            }

            AddTo("Assets/Game/Prefabs/UI/Canvas_Fail.prefab", prefab, typeof(FailScreen), "_coinToast");
            AddTo("Assets/Game/Prefabs/UI/Canvas_OutOfLives.prefab", prefab, typeof(OutOfLivesPanel), "_coinToast");
            AssetDatabase.SaveAssets();
            Debug.Log("[CoinToastBuilder] Coin toast shared.");
        }

        private static GameObject MakePrefab()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(ToastPrefab);
            if (existing != null)
            {
                return existing;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            Transform toast = root.transform.Find("CoinToast");
            if (toast == null)
            {
                PrefabUtility.UnloadPrefabContents(root);
                Debug.LogWarning("[CoinToastBuilder] Build the buy panel toast first.");
                return null;
            }

            Vector2 place = ((RectTransform)toast).anchoredPosition;
            int index = toast.GetSiblingIndex();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(toast.gameObject, ToastPrefab);
            Object.DestroyImmediate(toast.gameObject);
            RiseToast instance = Place(prefab, root.transform, place);
            instance.transform.SetSiblingIndex(index);
            Wire(root.GetComponent<BoosterBuyPopup>(), "_toast", instance);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            return prefab;
        }

        private static void AddTo(string path, GameObject prefab, System.Type screen, string field)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root.GetComponentInChildren<RiseToast>(true) != null)
            {
                PrefabUtility.UnloadPrefabContents(root);
                return;
            }

            RectTransform panel = (RectTransform)root.transform.Find("Panel");
            float plateCentre = -(panel.sizeDelta.y * 0.5f) - PanelGap - (PlateHeight * 0.5f);
            RiseToast toast = Place(prefab, root.transform, new Vector2(0f, plateCentre - PlateLift));
            toast.transform.SetAsLastSibling();
            Wire(root.GetComponent(screen), field, toast);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static RiseToast Place(GameObject prefab, Transform parent, Vector2 place)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = "CoinToast";
            ((RectTransform)go.transform).anchoredPosition = place;
            go.SetActive(false);
            return go.GetComponent<RiseToast>();
        }

        private static void Wire(Object target, string field, Object value)
        {
            SerializedObject so = new(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform NewImage(string name, Transform parent, string sprite)
        {
            GameObject go = new(name, typeof(RectTransform), typeof(Image)) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(sprite);
            image.raycastTarget = false;
            image.SetNativeSize();
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            return rect;
        }

        private static void Text(TMP_Text template, Transform parent, string name, string word, float size, Color colour, Vector2 position, float width)
        {
            GameObject go = Object.Instantiate(template.gameObject, parent);
            go.name = name;
            TMP_Text text = go.GetComponent<TMP_Text>();
            text.text = word;
            text.fontSize = size;
            text.color = colour;
            text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.Center;
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, size * 1.3f);
            rect.anchoredPosition = position;
        }

        private static void Remove(Transform target)
        {
            if (target != null)
            {
                Object.DestroyImmediate(target.gameObject);
            }
        }
    }
}
