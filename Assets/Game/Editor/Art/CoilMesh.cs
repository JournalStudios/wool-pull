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
        // Not a whole number, so the high side of each wrap lies somewhere else than on the wraps next to it.
        private const float CrookedDrift = 1.19f;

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

        /// <summary>
        /// All the yarn of a full spool as ONE strand: a tube spiralling down around the Y axis, starting at +Z and running
        /// clockwise seen from above. Triangles run from the top down, so drawing only the first part shows a partly
        /// wound spool (SpoolWinding). Each row gets turnsPerRow wraps (tight ones first, then over them) and every wrap lies a little
        /// crooked, each in another direction, like yarn on a real spool: that is what makes the turning visible.
        /// u = turns, so the coil materials tile on it exactly like on a single coil.
        /// </summary>
        public static Mesh BuildSpiral(int rows, int turnsPerRow, int stepsPerTurn, int tubeSides, float innerRadius, float outerRadius,
            float minorRadius, float topHeight, float rowHeight, float crookedness)
        {
            int steps = rows * turnsPerRow * stepsPerTurn;
            int ring = tubeSides + 1;
            Vector3[] vertices = new Vector3[(steps + 1) * ring];
            Vector3[] normals = new Vector3[vertices.Length];
            Vector2[] uvs = new Vector2[vertices.Length];
            int[] triangles = new int[steps * tubeSides * 6];
            int t = 0;
            for (int s = 0; s <= steps; s++)
            {
                float turn = (float)s / stepsPerTurn;
                float a = turn * Mathf.PI * 2f;
                Vector3 radial = new(Mathf.Sin(a), 0f, Mathf.Cos(a));
                // Where we are in this row: 0 = tight on the core, 1 = on top of its other wraps.
                float row = turn / turnsPerRow;
                float over = 0.5f - (0.5f * Mathf.Cos(row * Mathf.PI * 2f));
                float crooked = crookedness * Mathf.Sin(a * CrookedDrift);
                Vector3 centre = (radial * Mathf.Lerp(innerRadius, outerRadius, over)) + (Vector3.up * (topHeight - (row * rowHeight) + crooked));
                for (int k = 0; k <= tubeSides; k++)
                {
                    float v = (float)k / tubeSides;
                    float b = v * Mathf.PI * 2f;
                    Vector3 outward = (radial * Mathf.Cos(b)) + (Vector3.up * Mathf.Sin(b));
                    int i = (s * ring) + k;
                    vertices[i] = centre + (outward * minorRadius);
                    normals[i] = outward;
                    uvs[i] = new Vector2(turn, v);
                    if (s == steps || k == tubeSides)
                    {
                        continue;
                    }

                    triangles[t++] = i;
                    triangles[t++] = i + ring;
                    triangles[t++] = i + 1;
                    triangles[t++] = i + ring;
                    triangles[t++] = i + ring + 1;
                    triangles[t++] = i + 1;
                }
            }

            Mesh mesh = new() { name = "YarnSpiral" };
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
