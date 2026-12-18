using System.Collections.Generic;
using ThreadPuzzle.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Double colour spool parts: the bobbin cut cleanly down the middle (x = 0 plane; triangles that cross it are split,
    /// so the colour line is straight, not jagged) into part 0 = left half and part 1 = right half
    /// (Art/Generated/BobbinSplit.asset), plus a second yarn renderer for the lower band (Spool prefab Visual/CoilsB).
    /// Wires the Spool / SpoolWinding fields. Leaves parts and values that already exist alone.
    /// </summary>
    public static class DuoSpoolBuilder
    {
        private const string SpoolPath = "Assets/Game/Prefabs/Spool.prefab";
        private const string BobbinPath = "Assets/Game/Art/Generated/Bobbin.asset";
        private const string SplitPath = "Assets/Game/Art/Generated/BobbinSplit.asset";
        private const string CoilsName = "Coils";
        private const string SecondCoilsName = "CoilsB";
        private const float Edge = 1e-5f;

        [MenuItem("Thread Puzzle/Art/Build Double Colour Spool")]
        public static void Build()
        {
            Mesh bobbin = AssetDatabase.LoadAssetAtPath<Mesh>(BobbinPath);
            if (bobbin == null || !bobbin.isReadable)
            {
                Debug.LogWarning("[DuoSpoolBuilder] Bobbin mesh missing or not readable.");
                return;
            }

            Mesh split = AssetDatabase.LoadAssetAtPath<Mesh>(SplitPath);
            if (split == null)
            {
                split = new Mesh { name = "BobbinSplit" };
                AssetDatabase.CreateAsset(split, SplitPath);
            }

            Cut(bobbin, split);
            EditorUtility.SetDirty(split);
            WirePrefab(split);
            AssetDatabase.SaveAssets();
            Debug.Log("[DuoSpoolBuilder] Split bobbin + second yarn band ready.");
        }

        private static void WirePrefab(Mesh split)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SpoolPath);
            Spool spool = root.GetComponent<Spool>();
            SpoolWinding winding = root.GetComponent<SpoolWinding>();
            Transform visual = root.transform.Find("Visual");
            Transform coils = visual != null ? visual.Find(CoilsName) : null;
            Transform body = visual != null ? visual.Find("Body") : null;
            if (spool == null || winding == null || coils == null || body == null)
            {
                PrefabUtility.UnloadPrefabContents(root);
                Debug.LogWarning("[DuoSpoolBuilder] Spool prefab parts not found.");
                return;
            }

            Transform second = visual.Find(SecondCoilsName);
            if (second == null)
            {
                second = Object.Instantiate(coils.gameObject, visual).transform;
                second.name = SecondCoilsName;
                second.SetLocalPositionAndRotation(coils.localPosition, coils.localRotation);
                second.localScale = coils.localScale;
                second.SetSiblingIndex(coils.GetSiblingIndex() + 1);
            }

            SerializedObject s = new(spool);
            SetIfEmpty(s, "_bodyFilter", body.GetComponent<MeshFilter>());
            SetIfEmpty(s, "_bodyRenderer", body.GetComponent<MeshRenderer>());
            SetIfEmpty(s, "_splitBody", split);
            s.ApplyModifiedPropertiesWithoutUndo();
            SerializedObject w = new(winding);
            SetIfEmpty(w, "_secondFilter", second.GetComponent<MeshFilter>());
            SetIfEmpty(w, "_secondRenderer", second.GetComponent<MeshRenderer>());
            w.ApplyModifiedPropertiesWithoutUndo();
            second.GetComponent<MeshRenderer>().enabled = false;
            PrefabUtility.SaveAsPrefabAsset(root, SpoolPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void SetIfEmpty(SerializedObject so, string field, Object value)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p != null && p.objectReferenceValue == null)
            {
                p.objectReferenceValue = value;
            }
        }

        // ---------- clean cut along x = 0 ----------

        private sealed class Buffers
        {
            public readonly List<Vector3> Positions = new();
            public readonly List<Vector3> Normals = new();
            public readonly List<Vector4> Tangents = new();
            public readonly List<Vector2> Uvs = new();
            public readonly Dictionary<long, int> Cuts = new();
        }

        private static void Cut(Mesh source, Mesh target)
        {
            Buffers b = new();
            source.GetVertices(b.Positions);
            source.GetNormals(b.Normals);
            source.GetTangents(b.Tangents);
            source.GetUVs(0, b.Uvs);
            int[] tris = source.triangles;
            List<int> left = new();
            List<int> right = new();
            List<int> polygon = new();
            for (int t = 0; t < tris.Length; t += 3)
            {
                for (int side = 0; side < 2; side++)
                {
                    Clip(b, tris[t], tris[t + 1], tris[t + 2], side == 0 ? -1f : 1f, polygon);
                    List<int> into = side == 0 ? left : right;
                    for (int k = 1; k + 1 < polygon.Count; k++)
                    {
                        into.Add(polygon[0]);
                        into.Add(polygon[k]);
                        into.Add(polygon[k + 1]);
                    }
                }
            }

            target.Clear();
            target.SetVertices(b.Positions);
            target.SetNormals(b.Normals);
            if (b.Tangents.Count == b.Positions.Count)
            {
                target.SetTangents(b.Tangents);
            }

            if (b.Uvs.Count == b.Positions.Count)
            {
                target.SetUVs(0, b.Uvs);
            }

            target.subMeshCount = 2;
            target.SetTriangles(left, 0);
            target.SetTriangles(right, 1);
            target.bounds = source.bounds;
        }

        /// <summary>The part of a triangle on one side (sign -1 = x &lt;= 0, +1 = x &gt;= 0) as a polygon of vertex indices.</summary>
        private static void Clip(Buffers b, int i0, int i1, int i2, float sign, List<int> polygon)
        {
            polygon.Clear();
            int[] corners = { i0, i1, i2 };
            for (int k = 0; k < 3; k++)
            {
                int a = corners[k];
                int c = corners[(k + 1) % 3];
                float da = b.Positions[a].x * sign;
                float dc = b.Positions[c].x * sign;
                bool aIn = da >= -Edge;
                bool cIn = dc >= -Edge;
                if (aIn)
                {
                    polygon.Add(a);
                }

                if (aIn != cIn && Mathf.Abs(da) > Edge && Mathf.Abs(dc) > Edge)
                {
                    polygon.Add(CutVertex(b, a, c));
                }
            }
        }

        /// <summary>The vertex where edge a-c crosses x = 0 (shared by both halves, made once).</summary>
        private static int CutVertex(Buffers b, int a, int c)
        {
            long key = a < c ? ((long)a << 32) | (uint)c : ((long)c << 32) | (uint)a;
            if (b.Cuts.TryGetValue(key, out int index))
            {
                return index;
            }

            float t = b.Positions[a].x / (b.Positions[a].x - b.Positions[c].x);
            Vector3 p = Vector3.Lerp(b.Positions[a], b.Positions[c], t);
            p.x = 0f;
            b.Positions.Add(p);
            b.Normals.Add(Vector3.Lerp(b.Normals[a], b.Normals[c], t).normalized);
            if (b.Tangents.Count > a)
            {
                b.Tangents.Add(Vector4.Lerp(b.Tangents[a], b.Tangents[c], t));
            }

            if (b.Uvs.Count > a)
            {
                b.Uvs.Add(Vector2.Lerp(b.Uvs[a], b.Uvs[c], t));
            }

            index = b.Positions.Count - 1;
            b.Cuts[key] = index;
            return index;
        }
    }
}
