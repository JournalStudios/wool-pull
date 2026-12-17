using ThreadPuzzle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Linked spools (the developer's reference picture): natural tan rope wound a few turns round each spool's waist
    /// and held nearly straight between the two. Puts the wrap on the Spool prefab and removes the older bow / plunger.
    /// A prefab that already has the wrap is left alone, so its place and size can be tuned there.
    /// </summary>
    public static class LinkRopeBuilder
    {
        private const string Folder = "Assets/Game/Art/Link";
        private const string SpoolPath = "Assets/Game/Prefabs/Spool.prefab";
        private const string RingMeshPath = "Assets/Game/Art/Generated/YarnCoil.asset";
        private const string WrapName = "LinkWrap";
        private const int Turns = 4;
        private const float TurnStep = 0.041f; // metres from one turn of the wrap to the next
        private static readonly string[] Older = { "LinkBow", "Plunger" };
        private static readonly Color Tan = new(0.86f, 0.68f, 0.44f);
        private static readonly Color TanShade = new(0.66f, 0.47f, 0.27f);
        private static readonly Color[] Strands = { new(0.84f, 0.66f, 0.43f), new(0.70f, 0.52f, 0.32f), new(0.90f, 0.74f, 0.52f) };

        [MenuItem("Thread Puzzle/Art/Build Link Rope (wrapped round the waist)")]
        public static void Build()
        {
            Material strands = Material("RopeStrands", Color.white);
            Material wrap = Material("RopeWrap", Tan);
            Material shade = Material("RopeWrapShade", TanShade);
            AssetDatabase.SaveAssets();
            GameObject root = PrefabUtility.LoadPrefabContents(SpoolPath);
            if (root.transform.Find(WrapName) == null)
            {
                Patch(root, strands, wrap, shade);
                PrefabUtility.SaveAsPrefabAsset(root, SpoolPath);
                Debug.Log("[LinkRopeBuilder] Linked spools are tied with rope round their waists now.");
            }

            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void Patch(GameObject root, Material strandMaterial, Material wrapMaterial, Material shadeMaterial)
        {
            foreach (string name in Older)
            {
                Transform old = root.transform.Find(name);
                if (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                }
            }

            LinkRope rope = root.GetComponentInChildren<LinkRope>(true);
            foreach (MeshRenderer half in rope.GetComponentsInChildren<MeshRenderer>(true))
            {
                half.sharedMaterial = strandMaterial;
            }

            SerializedObject ropeData = new(rope);
            ropeData.FindProperty("_strandRadius").floatValue = 0.024f;
            ropeData.FindProperty("_helixRadius").floatValue = 0.026f;
            ropeData.FindProperty("_twistLength").floatValue = 0.17f;   // long turns: smooth strands with few points
            ropeData.FindProperty("_smoothSteps").intValue = 4;
            ropeData.FindProperty("_slack").floatValue = 1.03f;   // nearly straight, like the reference
            ropeData.FindProperty("_maxSag").floatValue = 0.035f;
            SerializedProperty colours = ropeData.FindProperty("_strandColors");
            colours.arraySize = Strands.Length;
            for (int i = 0; i < Strands.Length; i++)
            {
                colours.GetArrayElementAtIndex(i).colorValue = Strands[i];
            }

            ropeData.ApplyModifiedPropertiesWithoutUndo();

            GameObject wrap = new(WrapName);
            wrap.transform.SetParent(root.transform, false);
            wrap.transform.localPosition = new Vector3(0f, -0.005f, 0f); // the waist
            Mesh ring = AssetDatabase.LoadAssetAtPath<Mesh>(RingMeshPath);
            float fit = 0.118f / Mathf.Max(0.01f, ring.bounds.extents.x); // turns hug the stem
            for (int i = 0; i < Turns; i++)
            {
                GameObject turn = new("Turn" + i, typeof(MeshFilter), typeof(MeshRenderer));
                turn.transform.SetParent(wrap.transform, false);
                bool odd = i % 2 == 1; // light and dark turns in turn, each a little crooked: they read as separate coils of rope
                turn.transform.localPosition = new Vector3(0f, (i - ((Turns - 1) * 0.5f)) * TurnStep, 0f);
                turn.transform.localEulerAngles = new Vector3(odd ? -4f : 3f, i * 70f, odd ? 4f : -3f);
                turn.transform.localScale = new Vector3(fit, 0.026f / Mathf.Max(0.001f, ring.bounds.extents.y), fit);
                turn.GetComponent<MeshFilter>().sharedMesh = ring;
                MeshRenderer renderer = turn.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = odd ? shadeMaterial : wrapMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            GameObject tie = new("RopePoint");
            tie.transform.SetParent(wrap.transform, false);
            tie.transform.localPosition = new Vector3(0.125f, 0f, -0.06f);

            LinkWrap view = wrap.AddComponent<LinkWrap>();
            SerializedObject data = new(view);
            data.FindProperty("_ropePoint").objectReferenceValue = tie.transform;
            data.ApplyModifiedPropertiesWithoutUndo();
            wrap.SetActive(false);
            SerializedObject spool = new(root.GetComponent<Spool>());
            spool.FindProperty("_linkWrap").objectReferenceValue = view;
            spool.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Material Material(string name, Color tint)
        {
            string path = $"{Folder}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("ThreadPuzzle/Twine"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_Tint", tint);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
