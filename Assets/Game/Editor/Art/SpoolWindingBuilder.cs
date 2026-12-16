using System.Collections.Generic;
using ThreadPuzzle.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Yarn spiral mesh + one-time upgrade of the Spool prefab: the five separate coil rings become one spiral strand that
    /// SpoolWinding rolls on. Skips a prefab that already has it, so designer tweaks stay safe.
    /// </summary>
    public static class SpoolWindingBuilder
    {
        private const string MeshFolder = "Assets/Game/Art/Generated/";
        private const string SpoolPath = "Assets/Game/Prefabs/Spool.prefab";
        private const int Rows = 5;
        private const int StepsPerTurn = 28;
        // Spools from this cube count on get twice the turns, so they roll as fast as the small ones.
        private const int FastFromCount = 30;
        private const int TubeSides = 8;
        private const int NormalTurnsPerRow = 2;
        private const int FastTurnsPerRow = 4;
        private const float InnerRadius = 0.135f;
        private const float OuterRadius = 0.168f;
        private const float StrandRadius = 0.037f;
        private const float TopHeight = 0.150f;
        private const float RowHeight = 0.066f;
        private const float Crookedness = 0.020f;

        [MenuItem("Thread Puzzle/Art/Build Spool Winding (spiral yarn)")]
        public static void Build()
        {
            Mesh normal = BuildMesh("YarnSpiral", NormalTurnsPerRow);
            Mesh fast = BuildMesh("YarnSpiralFast", FastTurnsPerRow);
            GameObject root = PrefabUtility.LoadPrefabContents(SpoolPath);
            try
            {
                SpoolWinding existing = root.GetComponentInChildren<SpoolWinding>(true);
                if (existing != null)
                {
                    FillMissingSpirals(root, existing, normal, fast);
                }
                else
                {
                    Upgrade(root, normal, fast);
                    PrefabUtility.SaveAsPrefabAsset(root, SpoolPath);
                    Debug.Log("[SpoolWindingBuilder] Spool prefab now winds one spiral strand.");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Upgrade(GameObject root, Mesh normal, Mesh fast)
        {
            Transform visual = root.transform.Find("Visual");
            Transform coils = visual.Find("Coils");
            List<GameObject> rings = new();
            foreach (Transform ring in coils)
            {
                rings.Add(ring.gameObject);
            }

            MeshRenderer oldRenderer = rings[0].GetComponent<MeshRenderer>();
            MeshFilter filter = coils.gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = normal;
            MeshRenderer renderer = coils.gameObject.AddComponent<MeshRenderer>();
            EditorUtility.CopySerialized(oldRenderer, renderer);
            foreach (GameObject ring in rings)
            {
                Object.DestroyImmediate(ring);
            }

            SpoolWinding winding = root.AddComponent<SpoolWinding>();
            SerializedObject data = new(winding);
            data.FindProperty("_spinRoot").objectReferenceValue = visual;
            data.FindProperty("_pullPoint").objectReferenceValue = root.transform.Find("PullPoint");
            data.FindProperty("_yarnFilter").objectReferenceValue = filter;
            data.FindProperty("_yarnRenderer").objectReferenceValue = renderer;
            WriteSpirals(data, normal, fast);
            data.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject spool = new(root.GetComponent<Spool>());
            spool.FindProperty("_winding").objectReferenceValue = winding;
            spool.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A prefab whose spiral list is still empty gets the default one; a filled list is never touched.</summary>
        private static void FillMissingSpirals(GameObject root, SpoolWinding winding, Mesh normal, Mesh fast)
        {
            SerializedObject data = new(winding);
            if (data.FindProperty("_spirals").arraySize > 0)
            {
                return;
            }

            WriteSpirals(data, normal, fast);
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, SpoolPath);
        }

        private static void WriteSpirals(SerializedObject data, Mesh normal, Mesh fast)
        {
            SerializedProperty list = data.FindProperty("_spirals");
            list.arraySize = 2;
            WriteSpiral(list.GetArrayElementAtIndex(0), 0, normal, NormalTurnsPerRow);
            WriteSpiral(list.GetArrayElementAtIndex(1), FastFromCount, fast, FastTurnsPerRow);
        }

        private static void WriteSpiral(SerializedProperty entry, int minCount, Mesh mesh, int turnsPerRow)
        {
            entry.FindPropertyRelative("MinCount").intValue = minCount;
            entry.FindPropertyRelative("Mesh").objectReferenceValue = mesh;
            entry.FindPropertyRelative("Turns").intValue = Rows * turnsPerRow;
            entry.FindPropertyRelative("StepsPerTurn").intValue = StepsPerTurn;
            entry.FindPropertyRelative("TopHeight").floatValue = TopHeight;
            entry.FindPropertyRelative("TurnHeight").floatValue = RowHeight / turnsPerRow;
        }

        private static Mesh BuildMesh(string name, int turnsPerRow)
        {
            Mesh mesh = CoilMesh.BuildSpiral(Rows, turnsPerRow, StepsPerTurn, TubeSides, InnerRadius, OuterRadius, StrandRadius, TopHeight, RowHeight, Crookedness);
            mesh.name = name;
            return SaveMesh(mesh, MeshFolder + name + ".asset");
        }

        private static Mesh SaveMesh(Mesh fresh, string path)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(fresh, path);
                return fresh;
            }

            EditorUtility.CopySerialized(fresh, existing);
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(existing);
            return existing;
        }
    }
}
