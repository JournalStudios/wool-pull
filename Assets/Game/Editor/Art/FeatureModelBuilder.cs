using ThreadPuzzle.Gameplay;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Puts the Blender models of the level features on the prefabs: a real padlock (body + shackle + keyhole) and the key
    /// a spool carries on the Spool prefab, the alarm clock of a Rush spool, the flying key, and the yarn basket prefab.
    /// Materials are plain URP Simple Lit colours in Art/Features. A part that already exists is left alone, so its place
    /// and size can be tuned on the prefab.
    /// </summary>
    public static class FeatureModelBuilder
    {
        private const string Folder = "Assets/Game/Art/Features/";
        private const string SpoolPath = "Assets/Game/Prefabs/Spool.prefab";
        private const string KeyFlyerPath = "Assets/Game/Prefabs/KeyFlyer.prefab";
        private const string BasketPath = "Assets/Game/Prefabs/YarnBasket.prefab";
        private const string ModelName = "Model";
        private const float SpoolPitch = 28f; // parts stand upright (face the camera) on the tilted spool

        private static readonly (string Name, Color Color, float Gloss)[] Palette =
        {
            ("Gold", new Color(1f, 0.74f, 0.17f), 0.72f), ("GoldDark", new Color(0.88f, 0.52f, 0.08f), 0.6f),
            ("Dark", new Color(0.17f, 0.07f, 0.12f), 0.2f), ("Steel", new Color(0.80f, 0.84f, 0.90f), 0.8f),
            ("Red", new Color(0.93f, 0.18f, 0.24f), 0.6f), ("Cream", new Color(1f, 0.95f, 0.84f), 0.3f),
            ("Wicker", new Color(0.82f, 0.58f, 0.31f), 0.25f), ("WickerDark", new Color(0.56f, 0.35f, 0.17f), 0.25f),
            ("YarnPink", new Color(0.96f, 0.42f, 0.62f), 0.15f), ("YarnTeal", new Color(0.26f, 0.78f, 0.78f), 0.15f),
            ("YarnGold", new Color(1f, 0.78f, 0.25f), 0.15f)
        };

        [MenuItem("Thread Puzzle/Art/Build Key, Lock, Rush Clock + Basket")]
        public static void Build()
        {
            foreach (string model in new[] { "Lock", "Key", "Basket", "Clock" })
            {
                Remap(Folder + model + ".fbx");
            }

            string log = SpoolParts() + FlyingKey() + Basket();
            AssetDatabase.SaveAssets();
            Debug.Log("[FeatureModelBuilder] " + (log.Length > 0 ? log : "nothing to do"));
        }

        /// <summary>The model uses our own materials (by the names given in Blender), no lights / cameras / animation.</summary>
        private static void Remap(string path)
        {
            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            foreach ((string name, Color color, float gloss) in Palette)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), Material(name, color, gloss));
            }

            importer.SaveAndReimport();
        }

        private static Material Material(string name, Color color, float gloss)
        {
            string path = Folder + "Mat_" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
                material.SetColor("_BaseColor", color);
                material.SetColor("_SpecColor", new Color(0.45f, 0.45f, 0.45f, 1f));
                material.SetFloat("_Smoothness", gloss);
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        // ---------- Spool: padlock, key holder, rush clock ----------

        private static string SpoolParts()
        {
            string log = "";
            GameObject root = PrefabUtility.LoadPrefabContents(SpoolPath);
            Spool spool = root.GetComponent<Spool>();
            SpoolBlockers blockers = root.GetComponentInChildren<SpoolBlockers>(true);
            Transform padlock = blockers.transform.Find("Lock");
            if (padlock != null && padlock.Find(ModelName) == null)
            {
                for (int i = padlock.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(padlock.GetChild(i).gameObject); // the old box-and-ring padlock
                }

                padlock.localScale = Vector3.one;
                padlock.SetLocalPositionAndRotation(new Vector3(0f, -0.03f, -0.3f), Quaternion.Euler(SpoolPitch, 0f, 0f));
                // The model's front (keyhole) points to +Z: turned round so it faces the player.
                Transform model = Model(padlock, "Lock", new Vector3(0f, 0f, 0f), Quaternion.Euler(0f, 180f, 0f), 1.3f);
                Transform keyhole = new GameObject("Keyhole").transform;
                keyhole.SetParent(padlock, false);
                keyhole.SetLocalPositionAndRotation(new Vector3(0f, 0.005f, -0.065f), Quaternion.Euler(0f, 180f, 0f));
                SerializedObject data = new(blockers);
                data.FindProperty("_shackle").objectReferenceValue = model.GetChild(0).Find("Shackle");
                data.FindProperty("_keyhole").objectReferenceValue = keyhole;
                data.ApplyModifiedPropertiesWithoutUndo();
                padlock.gameObject.SetActive(false);
                log += "padlock; ";
            }

            SerializedObject spoolData = new(spool);
            if (root.transform.Find("Key") == null)
            {
                GameObject key = new("Key");
                key.transform.SetParent(root.transform, false);
                key.transform.SetLocalPositionAndRotation(new Vector3(-0.21f, 0.42f, -0.2f), Quaternion.Euler(SpoolPitch, 0f, 38f));
                Model(key.transform, "Key", Vector3.zero, Quaternion.identity, 1.5f);
                spoolData.FindProperty("_keyHolder").objectReferenceValue = key.AddComponent<SpoolKey>();
                key.SetActive(false);
                log += "key holder; ";
            }

            if (root.transform.Find("Rush") == null)
            {
                GameObject rush = new("Rush");
                rush.transform.SetParent(root.transform, false);
                rush.transform.SetLocalPositionAndRotation(new Vector3(0.3f, 0.47f, -0.1f), Quaternion.Euler(SpoolPitch, 0f, -10f));
                Model(rush.transform, "Clock", Vector3.zero, Quaternion.Euler(0f, 180f, 0f), 1.25f);
                TMP_Text label = Label(spoolData, rush.transform, "RushCount", new Vector3(0f, 0.004f, -0.07f), 0.85f, "5");
                RushBadge badge = rush.AddComponent<RushBadge>();
                SerializedObject data = new(badge);
                data.FindProperty("_label").objectReferenceValue = label;
                data.ApplyModifiedPropertiesWithoutUndo();
                spoolData.FindProperty("_rushBadge").objectReferenceValue = badge;
                rush.SetActive(false);
                log += "rush clock; ";
            }

            spoolData.ApplyModifiedPropertiesWithoutUndo();
            if (log.Length > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(root, SpoolPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
            return log;
        }

        // ---------- the key that flies to the padlock ----------

        private static string FlyingKey()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(KeyFlyerPath);
            bool change = root.transform.Find(ModelName) == null;
            if (change)
            {
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
                }

                // The key lies along X (bit at +X): turned so its bit points to -Z = into the keyhole.
                Model(root.transform, "Key", Vector3.zero, Quaternion.Euler(0f, 90f, 0f), 0.95f);
                PrefabUtility.SaveAsPrefabAsset(root, KeyFlyerPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
            return change ? "flying key; " : "";
        }

        // ---------- yarn basket ----------

        private static string Basket()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(BasketPath) != null)
            {
                return "";
            }

            GameObject spoolAsset = AssetDatabase.LoadAssetAtPath<GameObject>(SpoolPath);
            GameObject root = new("YarnBasket");
            Model(root.transform, "Basket", new Vector3(0f, -0.27f, 0f), Quaternion.identity, 0.92f);
            GameObject tag = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(tag.GetComponent<Collider>());
            tag.name = "Tag";
            tag.transform.SetParent(root.transform, false);
            tag.transform.SetLocalPositionAndRotation(new Vector3(0f, -0.07f, -0.245f), Quaternion.Euler(90f - 12f, 0f, 0f));
            tag.transform.localScale = new Vector3(0.2f, 0.006f, 0.2f);
            MeshRenderer disc = tag.GetComponent<MeshRenderer>();
            disc.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Mat_Cream.mat");
            disc.shadowCastingMode = ShadowCastingMode.Off;
            TMP_Text label = Label(new SerializedObject(spoolAsset.GetComponent<Spool>()), root.transform, "Count", new Vector3(0f, -0.066f, -0.256f), 0.6f, "3");
            label.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            YarnBasket basket = root.AddComponent<YarnBasket>();
            SerializedObject data = new(basket);
            data.FindProperty("_label").objectReferenceValue = label;
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, BasketPath);
            Object.DestroyImmediate(root);
            return "basket prefab; ";
        }

        // ---------- helpers ----------

        /// <summary>An instance of a feature model under a "Model" holder (place / turn / size on the holder).</summary>
        private static Transform Model(Transform parent, string model, Vector3 position, Quaternion rotation, float size)
        {
            Transform holder = new GameObject(ModelName).transform;
            holder.SetParent(parent, false);
            holder.SetLocalPositionAndRotation(position, rotation);
            holder.localScale = Vector3.one * size;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + model + ".fbx"), holder);
            foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return holder;
        }

        /// <summary>A number in the look of the spool's own count badge (a copy of that label).</summary>
        private static TMP_Text Label(SerializedObject spool, Transform parent, string name, Vector3 position, float size, string text)
        {
            TMP_Text badge = (TMP_Text)spool.FindProperty("_countText").objectReferenceValue;
            TMP_Text label = Object.Instantiate(badge.gameObject, parent).GetComponent<TMP_Text>();
            label.name = name;
            label.transform.SetLocalPositionAndRotation(position, Quaternion.identity);
            label.transform.localScale = badge.transform.localScale * size;
            label.text = text;
            label.alpha = 1f;
            return label;
        }
    }
}
