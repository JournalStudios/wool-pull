using ThreadPuzzle.Core;
using ThreadPuzzle.Gameplay;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Builds the visuals of the level features from simple shapes: ice block / chains / padlock / link rope on the
    /// Spool prefab, the gold key on the cube prefab, the flying key prefab and the grey "hidden cube" material.
    /// Each part is ADDED only when missing - existing prefab tweaks are never overwritten.
    /// </summary>
    public static class FeatureArtBuilder
    {
        private const string SpoolPath = "Assets/Game/Prefabs/Spool.prefab";
        private const string CubePath = "Assets/Game/Prefabs/YarnCube.prefab";
        private const string FlyerPath = "Assets/Game/Prefabs/KeyFlyer.prefab";
        private const string MaterialFolder = "Assets/Game/Art/Materials/";
        private const string CoilMeshPath = "Assets/Game/Art/Generated/YarnCoil.asset";
        private const string BobbinMeshPath = "Assets/Game/Art/Generated/Bobbin.asset";
        private const string PalettePath = "Assets/Game/Data/YarnPalette.asset";
        private const string LitShader = "Universal Render Pipeline/Lit";

        [MenuItem("Thread Puzzle/Art/Build Feature Visuals")]
        private static void BuildFromMenu() => Debug.Log("[FeatureArtBuilder] " + Build());

        public static string Build()
        {
            Material ice = LitMaterial("Feature_Ice", new Color(0.62f, 0.88f, 1f, 0.5f), 0.9f, 0f, true);
            Material chain = LitMaterial("Feature_Chain", new Color(0.42f, 0.44f, 0.5f), 0.75f, 0.85f, false);
            Material gold = LitMaterial("Feature_Gold", new Color(1f, 0.76f, 0.2f), 0.8f, 0.9f, false);
            Material dark = LitMaterial("Feature_Dark", new Color(0.12f, 0.08f, 0.04f), 0.3f, 0f, false);
            Material rope = LitMaterial("Feature_Rope", new Color(0.96f, 0.93f, 0.86f), 0.25f, 0f, false);
            string log = BuildHiddenMaterial();
            log += BuildSpool(ice, chain, gold, dark, rope);
            log += BuildCube(gold, dark);
            log += BuildFlyer(gold, dark);
            AssetDatabase.SaveAssets();
            return log;
        }

        // ---------- Spool: ice, chains, padlock, link rope ----------

        private static string BuildSpool(Material ice, Material chain, Material gold, Material dark, Material rope)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SpoolPath);
            Spool spool = root.GetComponent<Spool>();
            SerializedObject so = new(spool);
            if (so.FindProperty("_blockers").objectReferenceValue != null)
            {
                PrefabUtility.UnloadPrefabContents(root);
                return "spool skipped; ";
            }

            Transform body = root.transform.Find("Visual/Body");
            TMP_Text badge = so.FindProperty("_countText").objectReferenceValue as TMP_Text;
            Mesh bobbin = AssetDatabase.LoadAssetAtPath<Mesh>(BobbinMeshPath);
            Mesh coil = AssetDatabase.LoadAssetAtPath<Mesh>(CoilMeshPath);

            GameObject blockersGo = Child("Blockers", root.transform);
            SpoolBlockers blockers = blockersGo.AddComponent<SpoolBlockers>();

            GameObject iceGo = MeshChild("Ice", blockersGo.transform, bobbin, ice);
            iceGo.transform.position = body.position;
            iceGo.transform.localScale = new Vector3(1.2f, 1.12f, 1.2f);
            TMP_Text iceLabel = Object.Instantiate(badge.gameObject, iceGo.transform).GetComponent<TMP_Text>();
            iceLabel.name = "IceCount";
            iceLabel.transform.SetPositionAndRotation(body.position + (root.transform.forward * -0.32f), root.transform.rotation);
            iceLabel.transform.localScale = badge.transform.lossyScale * 0.9f;
            iceLabel.color = new Color(0.85f, 0.97f, 1f);
            iceLabel.text = "5";

            GameObject chainGo = Child("Chain", blockersGo.transform);
            for (int i = 0; i < 3; i++)
            {
                GameObject ring = MeshChild("Ring" + i, chainGo.transform, coil, chain);
                ring.transform.localPosition = new Vector3(0f, (i - 1) * 0.12f, 0f);
                ring.transform.localRotation = Quaternion.Euler(0f, 0f, (i - 1) * 22f);
                ring.transform.localScale = new Vector3(1.55f, 2.4f, 1.55f);
            }

            GameObject lockGo = Child("Lock", blockersGo.transform);
            lockGo.transform.localPosition = new Vector3(0f, 0f, -0.27f);
            BuildPadlock(lockGo.transform, coil, gold, dark);

            Set(blockers, "_ice", iceGo.transform);
            Set(blockers, "_iceLabel", iceLabel);
            Set(blockers, "_chain", chainGo.transform);
            Set(blockers, "_lock", lockGo.transform);
            iceGo.SetActive(false);
            chainGo.SetActive(false);
            lockGo.SetActive(false);

            GameObject linkGo = Child("LinkRope", root.transform);
            LinkRope link = linkGo.AddComponent<LinkRope>();
            GameObject tube = Primitive(PrimitiveType.Cylinder, "Rope", linkGo.transform, rope);
            Set(link, "_rope", tube.transform);
            tube.SetActive(false);

            so.FindProperty("_blockers").objectReferenceValue = blockers;
            so.FindProperty("_linkRope").objectReferenceValue = link;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, SpoolPath);
            PrefabUtility.UnloadPrefabContents(root);
            return "spool built; ";
        }

        private static void BuildPadlock(Transform parent, Mesh coil, Material gold, Material dark)
        {
            GameObject lockBody = Primitive(PrimitiveType.Cube, "Body", parent, gold);
            lockBody.transform.localScale = new Vector3(0.24f, 0.2f, 0.08f);
            lockBody.transform.localPosition = new Vector3(0f, -0.04f, 0f);
            GameObject shackle = MeshChild("Shackle", parent, coil, gold);
            shackle.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            shackle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            shackle.transform.localScale = new Vector3(0.48f, 1.4f, 0.55f);
            GameObject hole = Primitive(PrimitiveType.Cube, "Keyhole", parent, dark);
            hole.transform.localScale = new Vector3(0.035f, 0.07f, 0.09f);
            hole.transform.localPosition = new Vector3(0f, -0.05f, 0f);
        }

        // ---------- Key (on the cube + flying) ----------

        private static string BuildCube(Material gold, Material dark)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CubePath);
            YarnCube cube = root.GetComponent<YarnCube>();
            SerializedObject so = new(cube);
            if (so.FindProperty("_keyMarker").objectReferenceValue != null)
            {
                PrefabUtility.UnloadPrefabContents(root);
                return "cube skipped; ";
            }

            GameObject marker = Child("KeyMarker", root.transform);
            marker.AddComponent<KeyMarker>();
            GameObject visual = Child("Visual", marker.transform);
            visual.transform.localScale = Vector3.one * 0.95f;
            BuildKey(visual.transform, gold, dark);
            marker.SetActive(false);
            so.FindProperty("_keyMarker").objectReferenceValue = marker;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, CubePath);
            PrefabUtility.UnloadPrefabContents(root);
            return "cube built; ";
        }

        private static string BuildFlyer(Material gold, Material dark)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FlyerPath) != null)
            {
                return "flyer skipped; ";
            }

            GameObject root = new("KeyFlyer");
            root.AddComponent<KeyFlyer>();
            GameObject visual = Child("Visual", root.transform);
            visual.transform.localScale = Vector3.one * 0.32f;
            BuildKey(visual.transform, gold, dark);
            PrefabUtility.SaveAsPrefabAsset(root, FlyerPath);
            Object.DestroyImmediate(root);

            GameplayController gameplay = Object.FindAnyObjectByType<GameplayController>(FindObjectsInactive.Include);
            if (gameplay != null)
            {
                Set(gameplay, "_keyFlyerPrefab", AssetDatabase.LoadAssetAtPath<KeyFlyer>(FlyerPath));
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameplay.gameObject.scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(gameplay.gameObject.scene);
            }

            return "flyer built; ";
        }

        /// <summary>A chunky gold key in the XY plane (bow ring on the left, blade to the right, two teeth down), ~1 unit long.</summary>
        private static void BuildKey(Transform parent, Material gold, Material dark)
        {
            Mesh coil = AssetDatabase.LoadAssetAtPath<Mesh>(CoilMeshPath);
            GameObject bow = MeshChild("Bow", parent, coil, gold);
            bow.transform.localPosition = new Vector3(-0.3f, 0f, 0f);
            bow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            bow.transform.localScale = new Vector3(1.2f, 2.6f, 1.2f);
            GameObject blade = Primitive(PrimitiveType.Cube, "Blade", parent, gold);
            blade.transform.localPosition = new Vector3(0.16f, 0f, 0f);
            blade.transform.localScale = new Vector3(0.6f, 0.1f, 0.1f);
            for (int i = 0; i < 2; i++)
            {
                GameObject tooth = Primitive(PrimitiveType.Cube, "Tooth" + i, parent, gold);
                tooth.transform.localPosition = new Vector3(0.3f + (i * 0.13f), -0.1f, 0f);
                tooth.transform.localScale = new Vector3(0.07f, 0.17f, 0.1f);
            }

            GameObject dot = Primitive(PrimitiveType.Cylinder, "BowHole", parent, dark);
            dot.transform.localPosition = new Vector3(-0.3f, 0f, -0.02f);
            dot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            dot.transform.localScale = new Vector3(0.1f, 0.01f, 0.1f);
        }

        // ---------- Hidden cube material ----------

        private static string BuildHiddenMaterial()
        {
            YarnPalette palette = AssetDatabase.LoadAssetAtPath<YarnPalette>(PalettePath);
            if (palette == null || palette.HiddenMaterial != null)
            {
                return "hidden skipped; ";
            }

            Material source = palette.GetMaterial(0);
            Material hidden = new(source) { name = "YarnHidden" };
            if (hidden.HasProperty("_BaseColor"))
            {
                hidden.SetColor("_BaseColor", new Color(0.62f, 0.62f, 0.68f));
            }

            AssetDatabase.CreateAsset(hidden, MaterialFolder + "YarnHidden.mat");
            Set(palette, "_hiddenMaterial", hidden);
            EditorUtility.SetDirty(palette);
            return "hidden built; ";
        }

        // ---------- helpers ----------

        private static Material LitMaterial(string name, Color color, float smoothness, float metallic, bool transparent)
        {
            string path = MaterialFolder + name + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            Material m = new(Shader.Find(LitShader)) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_ZWrite", 0f);
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetOverrideTag("RenderType", "Transparent");
            }

            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static GameObject Child(string name, Transform parent)
        {
            GameObject go = new(name);
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject MeshChild(string name, Transform parent, Mesh mesh, Material material)
        {
            GameObject go = Child(name, parent);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = parent.gameObject.layer;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        private static void Set(Object target, string field, Object value)
        {
            SerializedObject so = new(target);
            SerializedProperty property = so.FindProperty(field);
            if (property == null)
            {
                Debug.LogWarning($"[FeatureArtBuilder] {target.name} has no field {field}");
                return;
            }

            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
