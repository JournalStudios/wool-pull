using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// The padlock's shackle as ONE clean tube (developer, 2026-12-18: "white mesh jura huwa / double"). The shackle in
    /// Lock.fbx had two extra collar cylinders sitting on its legs, nearly the same size as the U itself - the surfaces
    /// fought and looked doubled with jagged teeth. This writes the same U (same legs, bow, thickness, pivot = the left
    /// leg, in the same local space) as Art/Features/ShackleTube.asset and puts it on the Spool prefab's shackle.
    /// The lock body is not touched.
    /// </summary>
    public static class ShackleMeshBuilder
    {
        private const string MeshPath = "Assets/Game/Art/Features/ShackleTube.asset";
        private const string SpoolPath = "Assets/Game/Prefabs/Spool.prefab";
        private const string ShacklePath = "Blockers/Lock/Model/Lock/Shackle";
        private const float LegGap = 0.124f;     // between the two legs' centre lines (pivot leg at x = 0)
        private const float LegBottom = 0.031f;  // where the legs end, inside the lock body
        private const float BowStart = -0.05f;   // where the legs turn into the bow
        private const float Radius = 0.019f;     // tube thickness
        private const int Sides = 16;
        private const int BowSteps = 24;
        private const int LegSteps = 4;

        [MenuItem("Thread Puzzle/Art/Rebuild Lock Shackle (one clean tube)")]
        public static void Build()
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "ShackleTube" };
                AssetDatabase.CreateAsset(mesh, MeshPath);
            }

            Fill(mesh, Path());
            EditorUtility.SetDirty(mesh);
            GameObject root = PrefabUtility.LoadPrefabContents(SpoolPath);
            Transform shackle = root.transform.Find(ShacklePath);
            if (shackle != null && shackle.TryGetComponent(out MeshFilter filter))
            {
                filter.sharedMesh = mesh;
                PrefabUtility.SaveAsPrefabAsset(root, SpoolPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[ShackleMeshBuilder] The shackle is one clean tube now.");
        }

        /// <summary>Centre line: up the pivot leg, over the bow, down the other leg (shackle local space, -Z = up).</summary>
        private static List<Vector3> Path()
        {
            List<Vector3> points = new();
            for (int i = 0; i <= LegSteps; i++)
            {
                points.Add(new Vector3(0f, 0f, Mathf.Lerp(LegBottom, BowStart, i / (float)LegSteps)));
            }

            float half = LegGap * 0.5f;
            for (int i = 1; i < BowSteps; i++)
            {
                float a = Mathf.PI * i / BowSteps;
                points.Add(new Vector3(half - (Mathf.Cos(a) * half), 0f, BowStart - (Mathf.Sin(a) * half)));
            }

            for (int i = 0; i <= LegSteps; i++)
            {
                points.Add(new Vector3(LegGap, 0f, Mathf.Lerp(BowStart, LegBottom, i / (float)LegSteps)));
            }

            return points;
        }

        private static void Fill(Mesh mesh, List<Vector3> path)
        {
            List<Vector3> vertices = new();
            List<Vector3> normals = new();
            List<Vector2> uvs = new();
            List<int> triangles = new();
            for (int p = 0; p < path.Count; p++)
            {
                Vector3 forward = (path[Mathf.Min(p + 1, path.Count - 1)] - path[Mathf.Max(p - 1, 0)]).normalized;
                Vector3 side = Vector3.up; // the U lies in the XZ plane, so local Y is always across the tube
                Vector3 other = Vector3.Cross(forward, side).normalized;
                for (int s = 0; s <= Sides; s++)
                {
                    float a = Mathf.PI * 2f * s / Sides;
                    Vector3 n = (side * Mathf.Cos(a)) + (other * Mathf.Sin(a));
                    vertices.Add(path[p] + (n * Radius));
                    normals.Add(n);
                    uvs.Add(new Vector2(s / (float)Sides, p / (float)(path.Count - 1)));
                }
            }

            int ring = Sides + 1;
            for (int p = 0; p < path.Count - 1; p++)
            {
                for (int s = 0; s < Sides; s++)
                {
                    int a = (p * ring) + s;
                    int b = a + ring;
                    triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                    triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
                }
            }

            Cap(vertices, normals, uvs, triangles, path[0], (path[0] - path[1]).normalized, 0, true);
            Cap(vertices, normals, uvs, triangles, path[^1], (path[^1] - path[^2]).normalized, (path.Count - 1) * ring, false);
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
        }

        /// <summary>Flat end of a leg (hidden inside the lock body, but closed so nothing looks hollow).</summary>
        private static void Cap(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<int> triangles, Vector3 centre, Vector3 outward, int ringStart, bool flip)
        {
            int middle = vertices.Count;
            vertices.Add(centre);
            normals.Add(outward);
            uvs.Add(new Vector2(0.5f, 0.5f));
            int first = vertices.Count;
            for (int s = 0; s <= Sides; s++)
            {
                vertices.Add(vertices[ringStart + s]);
                normals.Add(outward);
                uvs.Add(new Vector2(0.5f, 0.5f));
            }

            for (int s = 0; s < Sides; s++)
            {
                triangles.Add(middle);
                triangles.Add(flip ? first + s + 1 : first + s);
                triangles.Add(flip ? first + s : first + s + 1);
            }
        }
    }
}
