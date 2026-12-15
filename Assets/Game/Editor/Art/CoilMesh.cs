using UnityEngine;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// One coil of yarn wound around a spool: a torus lying flat (axis = Y), centred on the origin.
    /// UV: u = along the yarn (around the spool, 0..1), v = around the yarn tube (0..1), so a yarn texture tiled on U
    /// shows the twist running along the coil.
    /// </summary>
    public static class CoilMesh
    {
        public static Mesh Build(int ringSegments, int tubeSides, float majorRadius, float minorRadius)
        {
            int ring = tubeSides + 1;
            int count = (ringSegments + 1) * ring;
            Vector3[] vertices = new Vector3[count];
            Vector3[] normals = new Vector3[count];
            Vector2[] uvs = new Vector2[count];
            int[] triangles = new int[ringSegments * tubeSides * 6];

            for (int s = 0; s <= ringSegments; s++)
            {
                float u = (float)s / ringSegments;
                float a = u * Mathf.PI * 2f;
                Vector3 radial = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int k = 0; k <= tubeSides; k++)
                {
                    float v = (float)k / tubeSides;
                    float b = v * Mathf.PI * 2f;
                    Vector3 outward = (radial * Mathf.Cos(b)) + (Vector3.up * Mathf.Sin(b));
                    int i = (s * ring) + k;
                    vertices[i] = (radial * majorRadius) + (outward * minorRadius);
                    normals[i] = outward;
                    uvs[i] = new Vector2(u, v);
                }
            }

            int t = 0;
            for (int s = 0; s < ringSegments; s++)
            {
                for (int k = 0; k < tubeSides; k++)
                {
                    int a = (s * ring) + k;
                    int b = a + ring;
                    triangles[t++] = a;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = b + 1;
                }
            }

            Mesh mesh = new() { name = "YarnCoil" };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
