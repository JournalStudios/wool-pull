using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// From Sand Truck. Builds a laid rope mesh - a few round strands twisted around each other - along a path of points (Catmull-Rom
    /// smoothed). Three touching strands with a tight twist read as a real rope; two fat ones read as chain links. Topology is fixed at
    /// construction; every rebuild only rewrites vertices + normals into cached arrays, so it is allocation-free.
    /// </summary>
    public sealed class RopeTube
    {
        private const int MinStrands = 2;
        private const float Tau = Mathf.PI * 2f;
        private const float MinTangent = 0.000001f;

        private readonly Mesh _mesh;
        private readonly int _pathCount;
        private readonly int _smoothSteps;
        private readonly int _sides;
        private readonly int _strands;
        private readonly int _rings;
        private readonly Vector3[] _centers;
        private readonly float[] _twist;
        private readonly Vector3[] _vertices;
        private readonly Vector3[] _normals;

        public Mesh Mesh => _mesh;

        /// <summary>strandColors = one colour per strand, in twist order (repeats if shorter; null = white): stored as vertex colours.</summary>
        public RopeTube(int pathCount, int smoothSteps, int sides, int strands, Color[] strandColors = null)
        {
            _pathCount = Mathf.Max(2, pathCount);
            _smoothSteps = Mathf.Max(1, smoothSteps);
            _sides = Mathf.Max(3, sides);
            _strands = Mathf.Max(MinStrands, strands);
            _rings = (_pathCount - 1) * _smoothSteps + 1;
            _centers = new Vector3[_rings];
            _twist = new float[_rings];
            _vertices = new Vector3[_rings * _strands * _sides];
            _normals = new Vector3[_vertices.Length];
            _mesh = new Mesh { name = "RopeTube" };
            _mesh.MarkDynamic();
            _mesh.vertices = _vertices;
            _mesh.normals = _normals;
            _mesh.colors32 = BuildColors(strandColors);
            _mesh.triangles = BuildTriangles();
        }

        /// <summary>
        /// Rebuilds the rope through <paramref name="path"/> (space of the mesh's object, <see cref="_pathCount"/> points). <paramref name="twist"/>
        /// is each point's position along the rope's rest length, so the twist sticks to the rope instead of sliding.
        /// </summary>
        public void Build(Vector3[] path, float[] twist, float strandRadius, float helixRadius, float twistLength)
        {
            SampleCenters(path, twist);
            float twistScale = Tau / Mathf.Max(0.01f, twistLength);
            int vertex = 0;
            for (int r = 0; r < _rings; r++)
            {
                Vector3 tangent = _centers[Mathf.Min(r + 1, _rings - 1)] - _centers[Mathf.Max(r - 1, 0)];
                Vector3 side = Vector3.Cross(Vector3.up, tangent);
                side = side.sqrMagnitude > MinTangent ? side.normalized : Vector3.right;
                Vector3 up = Vector3.Cross(tangent.sqrMagnitude > MinTangent ? tangent.normalized : Vector3.forward, side);
                for (int k = 0; k < _strands; k++)
                {
                    float angle = _twist[r] * twistScale + k * Tau / _strands;
                    Vector3 strandCenter = _centers[r] + (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * helixRadius;
                    for (int j = 0; j < _sides; j++)
                    {
                        float around = j * Tau / _sides;
                        Vector3 normal = side * Mathf.Cos(around) + up * Mathf.Sin(around);
                        _vertices[vertex] = strandCenter + normal * strandRadius;
                        _normals[vertex] = normal;
                        vertex++;
                    }
                }
            }

            _mesh.SetVertices(_vertices);
            _mesh.SetNormals(_normals);
            _mesh.RecalculateBounds();
        }

        private void SampleCenters(Vector3[] path, float[] twist)
        {
            int ring = 0;
            int last = _pathCount - 1;
            for (int k = 0; k < last; k++)
            {
                Vector3 p0 = path[Mathf.Max(k - 1, 0)];
                Vector3 p1 = path[k];
                Vector3 p2 = path[k + 1];
                Vector3 p3 = path[Mathf.Min(k + 2, last)];
                for (int s = 0; s < _smoothSteps; s++)
                {
                    float t = s / (float)_smoothSteps;
                    _centers[ring] = CatmullRom(p0, p1, p2, p3, t);
                    _twist[ring] = Mathf.Lerp(twist[k], twist[k + 1], t);
                    ring++;
                }
            }

            _centers[ring] = path[last];
            _twist[ring] = twist[last];
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        private Color32[] BuildColors(Color[] strandColors)
        {
            // Vertex colours reach the shader untouched: in a linear-colour project they must be stored linear to look as picked.
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Color32[] colors = new Color32[_vertices.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                int strand = i / _sides % _strands;
                Color color = strandColors != null && strandColors.Length > 0 ? strandColors[strand % strandColors.Length] : Color.white;
                colors[i] = linear ? color.linear : color;
            }

            return colors;
        }

        private int[] BuildTriangles()
        {
            int[] triangles = new int[(_rings - 1) * _strands * _sides * 6];
            int index = 0;
            int ringSize = _strands * _sides;
            for (int r = 0; r < _rings - 1; r++)
            {
                for (int k = 0; k < _strands; k++)
                {
                    int start = r * ringSize + k * _sides;
                    int next = start + ringSize;
                    for (int j = 0; j < _sides; j++)
                    {
                        int j1 = (j + 1) % _sides;
                        triangles[index++] = start + j;
                        triangles[index++] = start + j1;
                        triangles[index++] = next + j;
                        triangles[index++] = start + j1;
                        triangles[index++] = next + j1;
                        triangles[index++] = next + j;
                    }
                }
            }

            return triangles;
        }
    }
}
