using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Yarn wound on a spool: a column of thick, rounded coils (each coil bulges out, creases between coils),
    /// spun around Y. Height 1, radius 0.5, centred on the origin, so it scales like Unity's cylinder in X/Z.
    /// </summary>
    public static class YarnRollMesh
    {
        private const float Radius = 0.5f;
        private const float HalfHeight = 0.5f;

        public static Mesh Build(int sides, int coils, int ringsPerCoil, float creaseDepth)
        {
            List<Vector2> profile = new() { new Vector2(0f, -HalfHeight) };
            int rings = coils * ringsPerCoil;
            for (int i = 0; i <= rings; i++)
            {
                float t = (float)i / rings;
                float bulge = Mathf.Sqrt(Mathf.Abs(Mathf.Sin(t * coils * Mathf.PI)));
                float r = Radius * (1f - creaseDepth + (creaseDepth * bulge));
                profile.Add(new Vector2(r, Mathf.Lerp(-HalfHeight, HalfHeight, t)));
            }

            profile.Add(new Vector2(0f, HalfHeight));
            return Lathe(profile, sides, "YarnRoll");
        }

        private static Mesh Lathe(List<Vector2> profile, int sides, string name)
        {
            List<Vector3> vertices = new();
            List<Vector2> uvs = new();
            List<int> triangles = new();
            int rings = profile.Count;
            for (int s = 0; s <= sides; s++)
            {
                float u = (float)s / sides;
                float angle = u * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                for (int p = 0; p < rings; p++)
                {
                    Vector2 point = profile[p];
                    vertices.Add(new Vector3(point.x * cos, point.y, point.x * sin));
                    uvs.Add(new Vector2(u, point.y + HalfHeight));
                }
            }

            for (int s = 0; s < sides; s++)
            {
                for (int p = 0; p < rings - 1; p++)
                {
                    int a = (s * rings) + p;
                    int b = ((s + 1) * rings) + p;
                    triangles.Add(a);
                    triangles.Add(a + 1);
                    triangles.Add(b);
                    triangles.Add(b);
                    triangles.Add(a + 1);
                    triangles.Add(b + 1);
                }
            }

            Mesh mesh = new() { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
