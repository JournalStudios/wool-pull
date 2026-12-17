using ThreadPuzzle.Gameplay;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Second pass on the feature art (developer's feedback of 2026-12-17): the Rush clock becomes a BOMB, the key hangs
    /// still on the front of its spool's waist (clear of the number), a picked spool gets WINGS, and the yarn basket
    /// shows one ball of yarn per spool inside (coloured in game) with a big tag that faces the player.
    /// Each part is done once (it leaves a marker child), so later hand tuning on the prefabs is safe.
    /// </summary>
    public static class FeatureUpgradeBuilder
    {
        private const string Folder = "Assets/Game/Art/Features/";
        private const string SpoolPath = "Assets/Game/Prefabs/Spool.prefab";
        private const string BasketPath = "Assets/Game/Prefabs/YarnBasket.prefab";
        private const float SpoolPitch = 28f; // parts stand upright (face the camera) on the tilted spool
        private const int Balls = 4;

        [MenuItem("Thread Puzzle/Art/Upgrade Features (bomb, key place, wings, basket yarn)")]
        public static void Build()
        {
            Import("Bomb", ("BombBlack", new Color(0.10f, 0.09f, 0.14f), 0.85f), ("BombShine", new Color(0.55f, 0.56f, 0.68f), 0.9f),
                ("Steel", new Color(0.80f, 0.84f, 0.90f), 0.8f), ("Fuse", new Color(0.80f, 0.64f, 0.42f), 0.2f), ("Spark", new Color(1f, 0.62f, 0.12f), 0.4f));
            Import("Basket", ("Wicker", new Color(0.82f, 0.58f, 0.31f), 0.25f), ("WickerDark", new Color(0.56f, 0.35f, 0.17f), 0.25f), ("Dark", new Color(0.17f, 0.07f, 0.12f), 0.2f));
            string log = SpoolParts() + Basket();
            AssetDatabase.SaveAssets();
            Debug.Log("[FeatureUpgradeBuilder] " + (log.Length > 0 ? log : "nothing to do"));
        }

        private static void Import(string model, params (string Name, Color Color, float Gloss)[] materials)
        {
            ModelImporter importer = (ModelImporter)AssetImporter.GetAtPath(Folder + model + ".fbx");
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            foreach ((string name, Color color, float gloss) in materials)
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

                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), material);
            }

            importer.SaveAndReimport();
        }

        private static string SpoolParts()
        {
            string log = "";
            GameObject root = PrefabUtility.LoadPrefabContents(SpoolPath);
            SerializedObject spool = new(root.GetComponent<Spool>());

            Transform rush = root.transform.Find("Rush");
            if (rush != null && rush.Find("Bomb") == null)
            {
                Transform old = rush.Find("Model");
                if (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                }

                // The model's front points to +Z: turned round so its shine and number face the player.
                Model(rush, "Bomb", "Bomb", Vector3.zero, Quaternion.Euler(0f, 180f, 0f), 1.15f);
                rush.SetLocalPositionAndRotation(new Vector3(0.3f, 0.45f, -0.1f), Quaternion.Euler(SpoolPitch, 0f, 0f));
                Transform label = rush.Find("RushCount");
                label.localPosition = new Vector3(0f, -0.005f, -0.16f);
                label.localScale = root.transform.Find("Badge").localScale * 0.9f;
                SerializedObject badge = new(rush.GetComponent<RushBadge>());
                badge.FindProperty("_calmColor").colorValue = Color.white;
                badge.FindProperty("_urgentColor").colorValue = new Color(1f, 0.32f, 0.22f);
                badge.ApplyModifiedPropertiesWithoutUndo();
                log += "bomb; ";
            }

            Transform key = root.transform.Find("Key");
            if (key != null && key.Find("Still") == null)
            {
                // On the front of the waist, lying flat toward the player: never over the number on top.
                key.SetLocalPositionAndRotation(new Vector3(0f, -0.04f, -0.3f), Quaternion.Euler(SpoolPitch, 0f, 24f));
                key.Find("Model").localScale = Vector3.one * 1.3f;
                new GameObject("Still").transform.SetParent(key, false); // marker: placed by this pass
                log += "key on the waist; ";
            }

            if (root.transform.Find("Wings") == null)
            {
                Material feather = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Wing.mat");
                if (feather == null)
                {
                    feather = new Material(Shader.Find("ThreadPuzzle/Sticker"));
                    feather.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "Wing.png"));
                    AssetDatabase.CreateAsset(feather, Folder + "Wing.mat");
                }

                GameObject wings = new("Wings");
                wings.transform.SetParent(root.transform, false);
                wings.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.12f, 0.14f), Quaternion.Euler(SpoolPitch, 0f, 0f)); // behind the spool
                Transform right = Wing(wings.transform, "Right", 1f, feather);
                Transform left = Wing(wings.transform, "Left", -1f, feather);
                PickWings view = wings.AddComponent<PickWings>();
                SerializedObject data = new(view);
                data.FindProperty("_left").objectReferenceValue = left;
                data.FindProperty("_right").objectReferenceValue = right;
                data.ApplyModifiedPropertiesWithoutUndo();
                wings.SetActive(false);
                spool.FindProperty("_wings").objectReferenceValue = view;
                spool.FindProperty("_flyFlip").floatValue = 0f;
                log += "wings; ";
            }

            spool.ApplyModifiedPropertiesWithoutUndo();
            if (log.Length > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(root, SpoolPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
            return log;
        }

        /// <summary>One wing: a holder at its root on the spool (it turns there) with the feather picture reaching outward.</summary>
        private static Transform Wing(Transform parent, string name, float side, Material feather)
        {
            const float Span = 0.62f;
            Transform holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = new Vector3(0.12f * side, 0f, 0f);
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "Feathers";
            quad.transform.SetParent(holder, false);
            // The picture's root is at its left edge (x 22 of 256, y 150 of 256): moved so that point sits on the holder.
            quad.transform.localScale = new Vector3(Span * side, Span, 1f);
            quad.transform.localPosition = new Vector3(Span * side * (0.5f - (22f / 256f)), Span * ((150f / 256f) - 0.5f), 0f);
            MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = feather;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return holder;
        }

        private static string Basket()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(BasketPath);
            bool change = root.transform.Find("Yarn") == null;
            if (change)
            {
                Transform yarn = new GameObject("Yarn").transform;
                yarn.SetParent(root.transform, false);
                Vector3[] places = { new(0f, 0.0f, -0.085f), new(-0.1f, 0.0f, 0.04f), new(0.1f, 0.0f, 0.04f), new(0f, 0.075f, 0f) };
                YarnBasket basket = root.GetComponent<YarnBasket>();
                SerializedObject data = new(basket);
                SerializedProperty balls = data.FindProperty("_balls");
                balls.arraySize = Balls;
                for (int i = 0; i < Balls; i++)
                {
                    GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Object.DestroyImmediate(ball.GetComponent<Collider>());
                    ball.name = "Ball" + i;
                    ball.transform.SetParent(yarn, false);
                    ball.transform.localPosition = places[i];
                    ball.transform.localScale = Vector3.one * 0.2f;
                    MeshRenderer renderer = ball.GetComponent<MeshRenderer>();
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    balls.GetArrayElementAtIndex(i).objectReferenceValue = renderer;
                }

                data.ApplyModifiedPropertiesWithoutUndo();
                // A big cream tag on the front that looks straight at the player (the basket leans back like the spools).
                Transform tag = root.transform.Find("Tag");
                tag.SetLocalPositionAndRotation(new Vector3(0f, -0.15f, -0.235f), Quaternion.Euler(SpoolPitch - 90f, 0f, 0f));
                tag.localScale = new Vector3(0.25f, 0.006f, 0.25f);
                Transform label = root.transform.Find("Count");
                label.SetLocalPositionAndRotation(new Vector3(0f, -0.146f, -0.25f), Quaternion.Euler(SpoolPitch, 0f, 0f));
                label.localScale *= 1.25f;
                TMP_Text text = label.GetComponent<TMP_Text>();
                text.color = Color.white;
                text.alpha = 1f;
                PrefabUtility.SaveAsPrefabAsset(root, BasketPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
            return change ? "basket yarn + tag; " : "";
        }

        private static void Model(Transform parent, string holderName, string model, Vector3 position, Quaternion rotation, float size)
        {
            Transform holder = new GameObject(holderName).transform;
            holder.SetParent(parent, false);
            holder.SetLocalPositionAndRotation(position, rotation);
            holder.localScale = Vector3.one * size;
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Folder + model + ".fbx"), holder);
            foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }
    }
}
