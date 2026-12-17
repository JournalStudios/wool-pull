using ThreadPuzzle.Audio;
using ThreadPuzzle.Boosters;
using ThreadPuzzle.Gameplay;
using ThreadPuzzle.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// One-time upgrade of prefabs / data for the "feel" pass: the rack socket can drop in (RackSocket), spools get a halo
    /// for the Pick choice (PickGlow), the Pick view darkens the whole screen with a spotlight on the tray, and the ice /
    /// new-slot sounds go into the audio library. Every part is skipped when it is already there.
    /// </summary>
    public static class FeelBuilder
    {
        private const string SocketPath = "Assets/Game/Prefabs/RackSocket.prefab";
        private const string SpoolPath = "Assets/Game/Prefabs/Spool.prefab";
        private const string HudPath = "Assets/Game/Prefabs/UI/Canvas_HUD.prefab";
        private const string GlowTexture = "Assets/Game/Art/Generated/PickGlow.png";
        private const string GlowMaterial = "Assets/Game/Art/Materials/PickGlow.mat";
        private const string AdditiveSource = "Assets/Game/Art/Mystery/RevealSparkle.mat";
        private const string SpotlightMaterial = "Assets/Game/Art/UI/SpotlightDim.mat";
        private const string LibraryPath = "Assets/Game/Data/AudioLibrary.asset";
        private const string Sfx = "Assets/Game/Audio/SFX/";
        private const float SpoolPitch = 28f; // the halo stands upright (faces the camera) on the tilted spool
        private static readonly Color GlowColor = new(1f, 0.80f, 0.32f, 0.85f);
        private static readonly Color PickDim = new(0.10f, 0.03f, 0.07f, 0.86f);

        [MenuItem("Thread Puzzle/Art/Build Feel Pass (socket drop, pick halo, sounds)")]
        public static void Build()
        {
            string log = Socket() + Halo() + PickView() + Sounds();
            AssetDatabase.SaveAssets();
            Debug.Log("[FeelBuilder] " + log);
        }

        private static string Socket()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SocketPath);
            bool add = root.GetComponent<RackSocket>() == null;
            if (add)
            {
                root.AddComponent<RackSocket>();
                PrefabUtility.SaveAsPrefabAsset(root, SocketPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
            return add ? "socket can drop in; " : "";
        }

        private static string Halo()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SpoolPath);
            bool add = root.transform.Find("PickGlow") == null;
            if (add)
            {
                Material material = AssetDatabase.LoadAssetAtPath<Material>(GlowMaterial);
                if (material == null)
                {
                    material = new Material(AssetDatabase.LoadAssetAtPath<Material>(AdditiveSource)) { name = "PickGlow" };
                    Texture2D glow = AssetDatabase.LoadAssetAtPath<Texture2D>(GlowTexture);
                    material.SetTexture("_BaseMap", glow);
                    material.mainTexture = glow;
                    material.SetColor("_BaseColor", GlowColor);
                    AssetDatabase.CreateAsset(material, GlowMaterial);
                }

                GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.name = "PickGlow";
                quad.layer = root.layer;
                quad.transform.SetParent(root.transform, false);
                quad.transform.localRotation = Quaternion.Euler(SpoolPitch, 0f, 0f);
                quad.transform.localPosition = quad.transform.localRotation * new Vector3(0f, 0.02f, 0.3f); // behind the spool
                quad.transform.localScale = new Vector3(1.0f, 1.16f, 1f);
                MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.enabled = false;
                PickGlow view = quad.AddComponent<PickGlow>();
                Set(view, "_renderer", renderer);
                Set(root.GetComponent<Spool>(), "_pickGlow", view);
                PrefabUtility.SaveAsPrefabAsset(root, SpoolPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
            return add ? "pick halo on the spool; " : "";
        }

        private static string PickView()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(HudPath);
            PickOverlay overlay = root.GetComponentInChildren<PickOverlay>(true);
            Transform dim = overlay != null ? overlay.transform.Find("Dim") : null;
            bool change = dim != null && dim.GetComponent<SpotlightDim>() == null;
            if (change)
            {
                for (int i = dim.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(dim.GetChild(i).gameObject); // the old soft lower edge
                }

                RectTransform rect = (RectTransform)dim;
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                Image image = dim.GetComponent<Image>();
                image.sprite = null;
                image.color = PickDim;
                image.material = AssetDatabase.LoadAssetAtPath<Material>(SpotlightMaterial);
                image.raycastTarget = true;
                SpotlightDim spotlight = dim.gameObject.AddComponent<SpotlightDim>();
                Set(spotlight, "_graphic", image);
                SerializedObject so = new(spotlight);
                so.FindProperty("_padding").vector2Value = new Vector2(16f, 10f);
                so.FindProperty("_cornerRadius").floatValue = 70f;
                so.ApplyModifiedPropertiesWithoutUndo();
                Set(overlay, "_spotlight", spotlight);
                PrefabUtility.SaveAsPrefabAsset(root, HudPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
            return change ? "pick view spotlight; " : "";
        }

        private static string Sounds()
        {
            AudioLibrarySO library = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(LibraryPath);
            SerializedObject so = new(library);
            bool changed = Sound(so.FindProperty("_iceChip"), false, 0.55f, 0.06f, 0.04f, "ice_chip_1", "ice_chip_2");
            changed |= Sound(so.FindProperty("_iceBreak"), false, 0.7f, 0.03f, 0f, "ice_break");
            changed |= Sound(so.FindProperty("_slotAdded"), true, 0.8f, 0f, 0.1f, "slot_add");
            so.ApplyModifiedPropertiesWithoutUndo();
            return changed ? "sounds set; " : "";
        }

        /// <summary>replace = swap an older clip for the new one (the +1 slot sound); otherwise only fills an empty sound.</summary>
        private static bool Sound(SerializedProperty sound, bool replace, float volume, float variance, float interval, params string[] clips)
        {
            SerializedProperty list = sound.FindPropertyRelative("clips");
            AudioClip first = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + clips[0] + ".wav");
            Object current = list.arraySize > 0 ? list.GetArrayElementAtIndex(0).objectReferenceValue : null;
            if (first == null || current == first || (current != null && !replace))
            {
                return false;
            }

            list.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + clips[i] + ".wav");
            }

            sound.FindPropertyRelative("volume").floatValue = volume;
            sound.FindPropertyRelative("pitch").floatValue = 1f;
            sound.FindPropertyRelative("pitchVariance").floatValue = variance;
            sound.FindPropertyRelative("minInterval").floatValue = interval;
            return true;
        }

        private static void Set(Object target, string field, Object value)
        {
            SerializedObject so = new(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
