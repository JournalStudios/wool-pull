using ThreadPuzzle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Rope and plungers of linked spools (the developer's own Sand Truck plunger model): puts them on the Spool prefab.
    /// A prefab that already has a plunger is left alone, so its place and size can be tuned there.
    /// </summary>
    public static class LinkRopeBuilder
    {
        private const string Folder = "Assets/Game/Art/Link";
        private const string ModelPath = Folder + "/Plunger.fbx";
        private const string SpoolPath = "Assets/Game/Prefabs/Spool.prefab";
        private const string RingMeshPath = "Assets/Game/Art/Generated/YarnCoil.asset";
        private const float ModelTop = 0.111f;

        // Spool space (metres): on the top disc, at the edge toward the partner and behind the number, leaning to the partner.
        private static readonly Vector3 Place = new(0.178f, 0.254f, 0.108f);
        private static readonly Vector3 Lean = new(8f, 0f, -26f);
        private const float Size = 1.2f;

        [MenuItem("Thread Puzzle/Art/Build Link Rope + Plungers")]
        public static void Build()
        {
            Material plunger = RubberMaterial();
            Material rope = LitMaterial("LinkRope", Color.white, 0.2f);
            AssetDatabase.SaveAssets();
            GameObject root = PrefabUtility.LoadPrefabContents(SpoolPath);
            if (root.transform.Find("Plunger") == null)
            {
                Patch(root, plunger, rope);
                PrefabUtility.SaveAsPrefabAsset(root, SpoolPath);
                Debug.Log("[LinkRopeBuilder] Linked spools have plungers and a rope now.");
            }

            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void Patch(GameObject root, Material plungerMaterial, Material ropeMaterial)
        {
            LinkRope rope = root.GetComponentInChildren<LinkRope>(true);
            for (int i = rope.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(rope.transform.GetChild(i).gameObject); // the old straight stick
            }

            MeshRenderer halfA = Half("HalfA", rope.transform, ropeMaterial);
            MeshRenderer halfB = Half("HalfB", rope.transform, ropeMaterial);
            SerializedObject ropeData = new(rope);
            ropeData.FindProperty("_meshA").objectReferenceValue = halfA.GetComponent<MeshFilter>();
            ropeData.FindProperty("_rendererA").objectReferenceValue = halfA;
            ropeData.FindProperty("_meshB").objectReferenceValue = halfB.GetComponent<MeshFilter>();
            ropeData.FindProperty("_rendererB").objectReferenceValue = halfB;
            ropeData.ApplyModifiedPropertiesWithoutUndo();

            GameObject plunger = new("Plunger");
            plunger.transform.SetParent(root.transform, false);
            plunger.transform.localPosition = Place;
            plunger.transform.localEulerAngles = Lean;
            plunger.transform.localScale = Vector3.one * Size;

            Part("Model", plunger.transform, PlungerMesh(), plungerMaterial);
            Mesh ring = AssetDatabase.LoadAssetAtPath<Mesh>(RingMeshPath);
            Renderer[] knot = new Renderer[2];
            for (int i = 0; i < knot.Length; i++)
            {
                knot[i] = Part("Knot" + i, plunger.transform, ring, ropeMaterial);
                knot[i].transform.localPosition = new Vector3(0f, ModelTop - 0.016f + (i * 0.017f), 0f);
                knot[i].transform.localEulerAngles = new Vector3(i == 0 ? 8f : -14f, 0f, i == 0 ? -10f : 12f);
                knot[i].transform.localScale = new Vector3(0.155f, 0.42f, 0.155f);
            }

            GameObject tie = new("RopePoint");
            tie.transform.SetParent(plunger.transform, false);
            tie.transform.localPosition = new Vector3(0f, ModelTop - 0.002f, 0f);

            LinkPlunger view = plunger.AddComponent<LinkPlunger>();
            SerializedObject data = new(view);
            data.FindProperty("_ropePoint").objectReferenceValue = tie.transform;
            SerializedProperty list = data.FindProperty("_knot");
            list.arraySize = knot.Length;
            for (int i = 0; i < knot.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = knot[i];
            }

            data.ApplyModifiedPropertiesWithoutUndo();
            plunger.SetActive(false);
            SerializedObject spool = new(root.GetComponent<Spool>());
            spool.FindProperty("_plunger").objectReferenceValue = view;
            spool.ApplyModifiedPropertiesWithoutUndo();
        }

        private static MeshRenderer Half(string name, Transform parent, Material material)
        {
            MeshRenderer renderer = Part(name, parent, null, material);
            renderer.enabled = false;
            return renderer;
        }

        private static MeshRenderer Part(string name, Transform parent, Mesh mesh, Material material)
        {
            GameObject go = new(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        /// <summary>The model without its baked vertex colours (they are nearly black and our shader multiplies by them).</summary>
        private static Mesh PlungerMesh()
        {
            string path = Folder + "/Plunger.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath).GetComponentInChildren<MeshFilter>().sharedMesh);
                mesh.name = "Plunger";
                mesh.colors = null;
                AssetDatabase.CreateAsset(mesh, path);
            }

            return mesh;
        }

        /// <summary>Glossy cherry rubber: the spools' own shader and studio light, darker than a red spool so it never melts into one.</summary>
        private static Material RubberMaterial()
        {
            string path = Folder + "/Plunger.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/SandTruck/Materials/Spool_Red.mat"));
                AssetDatabase.CreateAsset(m, path);
            }

            m.SetColor("_TopColor", new Color(0.86f, 0.06f, 0.20f));
            m.SetColor("_MiddleColor", new Color(0.66f, 0.02f, 0.12f));
            m.SetColor("_BottomColor", new Color(0.36f, 0.00f, 0.07f));
            m.SetColor("_DarkTint", new Color(0.24f, 0.00f, 0.06f));
            m.SetFloat("_GradientMin", -0.02f);
            m.SetFloat("_GradientMax", 0.10f);
            m.SetFloat("_WaistStrength", 0f);
            m.SetFloat("_SideStrength", 0.12f);
            m.SetFloat("_SideRadius", 0.1f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material LitMaterial(string name, Color color, float smoothness)
        {
            string path = $"{Folder}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Simple Lit"));
                m.SetColor("_BaseColor", color);
                m.SetColor("_SpecColor", new Color(0.35f, 0.35f, 0.35f, 1f));
                m.SetFloat("_Smoothness", smoothness);
                AssetDatabase.CreateAsset(m, path);
            }

            return m;
        }
    }
}
