using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Smooth sewing-bobbin body made by spinning a side profile around Y: rounded bottom flange, thin waist,
    /// wide top disc (the count badge sits on it). Height 0.5, centred on the origin.
    /// </summary>
    public static class BobbinMesh
    {
        // (radius, height) from bottom centre, up the outside, to top centre.
        private static readonly Vector2[] Profile =
        {
            new(0f, -0.25f), new(0.18f, -0.25f), new(0.205f, -0.245f), new(0.22f, -0.232f), new(0.222f, -0.218f),
            new(0.21f, -0.205f), new(0.18f, -0.198f), new(0.1f, -0.194f), new(0.095f, -0.18f), new(0.095f, 0.15f),
            new(0.1f, 0.164f), new(0.2f, 0.168f), new(0.235f, 0.176f), new(0.25f, 0.192f), new(0.252f, 0.215f),
            new(0.245f, 0.236f), new(0.225f, 0.248f), new(0.19f, 0.252f), new(0f, 0.252f)
        };

        public static Mesh Build(int sides)
        {
            List<Vector3> vertices = new();
            List<Vector2> uvs = new();
            List<int> triangles = new();
            int rings = Profile.Length;
            for (int s = 0; s <= sides; s++)
            {
                float u = (float)s / sides;
                float angle = u * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                for (int p = 0; p < rings; p++)
                {
                    Vector2 point = Profile[p];
                    vertices.Add(new Vector3(point.x * cos, point.y, point.x * sin));
                    uvs.Add(new Vector2(u, (float)p / (rings - 1)));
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

            Mesh mesh = new() { name = "Bobbin" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            CloseSeam(mesh, sides * rings, rings);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>First and last side sit on the same spot: give them one shared normal, or a line of light turns with the spool.</summary>
        private static void CloseSeam(Mesh mesh, int lastSide, int rings)
        {
            Vector3[] normals = mesh.normals;
            for (int p = 0; p < rings; p++)
            {
                Vector3 shared = (normals[p] + normals[lastSide + p]).normalized;
                normals[p] = shared;
                normals[lastSide + p] = shared;
            }

            mesh.normals = normals;
        }
    }
}
