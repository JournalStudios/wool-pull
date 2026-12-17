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
    /// Builds the "show me" tutorial (Level 1: tap the spool): the Canvas_Coach prefab (spotlight dim, tapping hand with
    /// a ripple, banner), its data asset and its instance in the open Gameplay scene. Everything that already exists is
    /// left alone, so sizes / positions / texts tuned by hand are safe.
    /// </summary>
    public static partial class YarnUiBuilder
    {
        private const string CoachPrefabPath = "Assets/Game/Prefabs/UI/Canvas_Coach.prefab";
        private const string CoachDataPath = "Assets/Game/Data/CoachTutorials.asset";
        private const string SpotlightMaterialPath = "Assets/Game/Art/UI/SpotlightDim.mat";
        private const string SpotlightShader = "ThreadPuzzle/UI/Spotlight Dim";
        private const string CoachName = "Canvas_Coach";
        private const string FirstStepText = "Tap the <color=#DB1A6B>spool</color>\nto collect wool!";
        private const int UiLayer = 5;
        private const int CoachSortingOrder = 5; // above the HUD (0), below every popup (10+)
        private const float BannerTailTip = 10f;  // pixels from the sprite's bottom edge to the tip of its tail
        private const float BannerBodyCentre = 105f; // pixels from the tail tip up to the middle of the cream box
        private static readonly Vector2 Reference = new(1080f, 1920f);
        private static readonly Color CoachDim = new(0.10f, 0.03f, 0.07f, 0.88f);
        private static readonly Color CoachInk = new(0.24f, 0.08f, 0.20f);

        [MenuItem("Thread Puzzle/UI/Build Coach Tutorial (spotlight + hand)")]
        private static void BuildCoachFromMenu() => Debug.Log("[YarnUiBuilder] " + BuildCoach());

        public static string BuildCoach()
        {
            ImportSprites();
            string log = "";
            CoachTutorialCatalog data = AssetDatabase.LoadAssetAtPath<CoachTutorialCatalog>(CoachDataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<CoachTutorialCatalog>();
                AssetDatabase.CreateAsset(data, CoachDataPath);
                SerializedObject so = new(data);
                SerializedProperty steps = so.FindProperty("_steps");
                steps.arraySize = 1;
                SerializedProperty step = steps.GetArrayElementAtIndex(0);
                step.FindPropertyRelative("_id").stringValue = "TapSpool";
                step.FindPropertyRelative("_level").intValue = 1;
                step.FindPropertyRelative("_text").stringValue = FirstStepText;
                so.ApplyModifiedPropertiesWithoutUndo();
                log += "data made; ";
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoachPrefabPath);
            if (prefab == null)
            {
                GameObject built = BuildCoachCanvas();
                prefab = PrefabUtility.SaveAsPrefabAsset(built, CoachPrefabPath);
                Object.DestroyImmediate(built);
                log += "prefab made; ";
            }

            TutorialController controller = Find<TutorialController>();
            if (controller == null)
            {
                return log + "no TutorialController in the open scene - open Gameplay and run again.";
            }

            CoachView view = Find<CoachView>();
            if (view == null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, controller.transform);
                instance.SetActive(false);
                view = instance.GetComponent<CoachView>();
                log += "placed in the scene; ";
            }

            Wire(controller, ("_coachSteps", data), ("_coach", view));
            EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
            AssetDatabase.SaveAssets();
            return log + "wired.";
        }

        private static GameObject BuildCoachCanvas()
        {
            TMP_FontAsset font = UiFont();
            GameObject root = new(CoachName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CoachView)) { layer = UiLayer };
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CoachSortingOrder;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform dim = Stretched("Dim", root.transform);
            Image dimImage = dim.gameObject.AddComponent<Image>();
            dimImage.color = CoachDim;
            dimImage.material = SpotlightMaterial();
            SpotlightDim spotlight = dim.gameObject.AddComponent<SpotlightDim>();
            Wire(spotlight, ("_graphic", dimImage));

            RectTransform content = Stretched("Content", root.transform);
            CanvasGroup group = content.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            RectTransform banner = NewImage("Banner", content, "tip", Vector2.zero);
            banner.pivot = new Vector2(0.5f, BannerTailTip / banner.sizeDelta.y);
            GameObject labelGo = new("Label", typeof(RectTransform), typeof(TextMeshProUGUI)) { layer = UiLayer };
            labelGo.transform.SetParent(banner, false);
            RectTransform labelRect = (RectTransform)labelGo.transform;
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(0.5f, 0f);
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.sizeDelta = new Vector2(500f, 132f);
            labelRect.anchoredPosition = new Vector2(0f, BannerTailTip + BannerBodyCentre);
            TMP_Text label = labelGo.GetComponent<TMP_Text>();
            label.font = font;
            label.fontSharedMaterial = font.material;
            label.color = CoachInk;
            label.fontSize = 50f;
            label.enableAutoSizing = false;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.lineSpacing = -12f;
            label.richText = true;
            label.raycastTarget = false;
            label.text = FirstStepText;

            GameObject pointerGo = new("Pointer", typeof(RectTransform)) { layer = UiLayer };
            pointerGo.transform.SetParent(content, false);
            RectTransform pointer = (RectTransform)pointerGo.transform;
            pointer.sizeDelta = Vector2.zero;
            RectTransform ripple = NewImage("Ripple", pointer, "tap_ring", Vector2.zero);
            RectTransform hand = NewImage("Hand", pointer, "hand", Vector2.zero);
            hand.pivot = new Vector2(0.17f, 0.95f); // the fingertip
            hand.anchoredPosition = Vector2.zero;

            Wire(root.GetComponent<CoachView>(), ("_canvasRect", root.transform), ("_dim", spotlight), ("_group", group), ("_pointer", pointer),
                ("_hand", hand), ("_ripple", ripple.GetComponent<Image>()), ("_banner", banner), ("_label", label));
            return root;
        }

        private static RectTransform Stretched(string name, Transform parent)
        {
            GameObject go = new(name, typeof(RectTransform)) { layer = UiLayer };
            go.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Material SpotlightMaterial()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(SpotlightMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find(SpotlightShader));
                AssetDatabase.CreateAsset(material, SpotlightMaterialPath);
            }

            return material;
        }
    }
}
