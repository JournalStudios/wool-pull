using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>Unit cube (size 1) with rounded edges; each face has its own 0-1 UVs so knit stitches tile per face.</summary>
    public static class RoundedCubeMesh
    {
        private const float Half = 0.5f;

        private static readonly Vector3[] FaceNormals =
        {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
        };

        private static readonly Vector3[] FaceUps =
        {
            Vector3.up, Vector3.up, Vector3.forward, Vector3.back, Vector3.up, Vector3.up
        };

        public static Mesh Build(int segments, float radius)
        {
            List<Vector3> vertices = new();
            List<Vector3> normals = new();
            List<Vector2> uvs = new();
            List<int> triangles = new();
            float inner = Half - radius;

            for (int f = 0; f < FaceNormals.Length; f++)
            {
                Vector3 n = FaceNormals[f];
                Vector3 up = FaceUps[f];
                Vector3 right = Vector3.Cross(n, up);
                int start = vertices.Count;
                for (int y = 0; y <= segments; y++)
                {
                    for (int x = 0; x <= segments; x++)
                    {
                        float u = (float)x / segments;
                        float v = (float)y / segments;
                        Vector3 p = (n * Half) + (right * (u - Half)) + (up * (v - Half));
                        Vector3 core = new(Mathf.Clamp(p.x, -inner, inner), Mathf.Clamp(p.y, -inner, inner), Mathf.Clamp(p.z, -inner, inner));
                        Vector3 dir = (p - core).normalized;
                        vertices.Add(core + (dir * radius));
                        normals.Add(dir);
                        uvs.Add(new Vector2(u, v));
                    }
                }

                int row = segments + 1;
                for (int y = 0; y < segments; y++)
                {
                    for (int x = 0; x < segments; x++)
                    {
                        int i = start + (y * row) + x;
                        triangles.Add(i);
                        triangles.Add(i + row);
                        triangles.Add(i + 1);
                        triangles.Add(i + 1);
                        triangles.Add(i + row);
                        triangles.Add(i + row + 1);
                    }
                }
            }

            Mesh mesh = new() { name = "RoundedCube" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
