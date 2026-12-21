using System.Collections.Generic;
using System.IO;
using ThreadPuzzle.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ThreadPuzzle.EditorTools.UI
{
    /// <summary>
    /// Thread Puzzle/UI/Render App Icon Layers: photos of the game's own spool and knitted cubes (transparent
    /// background, 1024 px) for the app icon concepts. Tools/app_icon/app_icon.py adds backgrounds, light and the
    /// store sizes. Nothing in the game changes.
    /// </summary>
    public static partial class YarnIconRenderer
    {
        private const string AppIconFolder = "Tools/app_icon/renders";
        private const int AppIconSize = 1024;
        private const float CubeStep = 0.92f;
        private static readonly List<Object> _temp = new();

        [MenuItem("Thread Puzzle/UI/Render App Icon Layers")]
        public static void RenderAppIcon()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[YarnIconRenderer] Stop Play mode first.");
                return;
            }

            _palette = AssetDatabase.LoadAssetAtPath<YarnPalette>(PalettePath);
            Directory.CreateDirectory(AppIconFolder);
            foreach (string color in new[] { "Red", "Orange", "Pink", "Yellow", "Blue" })
            {
                string c = color;
                Square("hero_" + c.ToLowerInvariant(), 0.9f, () => HeroSpool(c));
                Square("unravel_" + c.ToLowerInvariant(), 0.88f, () => Unravel(c));
            }

            Square("heart_red", 0.82f, () => Heart("Red"));
            Square("heart_pink", 0.82f, () => Heart("Pink"));
            Debug.Log("[YarnIconRenderer] App icon layers rendered to " + AppIconFolder + " - now run Tools/app_icon/app_icon.py.");
        }

        /// <summary>One big wound spool, slightly turned, its loose end curling up and away to the top right.</summary>
        private static void HeroSpool(string color)
        {
            GameObject spool = Spool(color, new Vector3(-0.08f, -0.1f, 0f), true);
            spool.transform.localScale = Vector3.one * 1.55f;
            spool.transform.localRotation = Quaternion.Euler(-22f, -18f, 6f);
            Vector3 start = spool.transform.position + new Vector3(0.28f, 0.05f, -0.35f);
            Strand(color, new[]
            {
                start, start + new Vector3(0.18f, 0.05f, -0.05f), start + new Vector3(0.34f, 0.28f, -0.05f),
                start + new Vector3(0.22f, 0.42f, 0f), start + new Vector3(0.05f, 0.33f, 0f), start + new Vector3(0.12f, 0.2f, 0f),
                start + new Vector3(0.36f, 0.5f, 0f), start + new Vector3(0.55f, 0.95f, 0f)
            }, 0.028f);
        }

        /// <summary>A knitted block (2 x 2 x 2 cubes) up left, a strand running from it down into a wound spool.</summary>
        private static void Unravel(string color)
        {
            Material wool = Wool(color);
            Quaternion turn = Quaternion.Euler(18f, 38f, 0f);
            Vector3 centre = new(-0.26f, 0.22f, 0f);
            const float Size = 0.25f;
            for (int x = 0; x < 2; x++)
            {
                for (int y = 0; y < 2; y++)
                {
                    for (int z = 0; z < 2; z++)
                    {
                        Vector3 local = new((x - 0.5f) * Size * CubeStep, (y - 0.5f) * Size * CubeStep, (z - 0.5f) * Size * CubeStep);
                        KnitCube(wool, centre + (turn * local), turn, Size);
                    }
                }
            }

            GameObject spool = Spool(color, new Vector3(0.3f, -0.34f, 0f), true);
            spool.transform.localScale = Vector3.one * 1.0f;
            Vector3 from = _root.TransformPoint(centre + new Vector3(0.16f, -0.12f, -0.2f));
            Vector3 to = spool.transform.position + new Vector3(-0.12f, 0.05f, -0.25f);
            Strand(color, new[] { from, from + new Vector3(0.12f, -0.02f, -0.05f), Vector3.Lerp(from, to, 0.5f) + new Vector3(0.12f, 0.08f, -0.1f), to + new Vector3(-0.05f, 0.12f, 0f), to }, 0.024f);
        }

        /// <summary>A heart of knitted cubes, its lower tip unravelling into a spool.</summary>
        private static void Heart(string color)
        {
            string[] rows = { ".##.##.", "#######", "#######", ".#####.", "..###..", "...#..." };
            Material wool = Wool(color);
            const float Size = 0.13f;
            Quaternion turn = Quaternion.Euler(8f, -16f, 0f);
            Vector3 origin = new(-0.12f, 0.2f, 0f);
            for (int r = 0; r < rows.Length; r++)
            {
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != '#')
                    {
                        continue;
                    }

                    for (int z = 0; z < 2; z++)
                    {
                        Vector3 local = new((c - 3f) * Size * CubeStep, (2.5f - r) * Size * CubeStep, z * Size * CubeStep);
                        KnitCube(wool, origin + (turn * local), turn, Size);
                    }
                }
            }

            GameObject spool = Spool(color, new Vector3(0.36f, -0.42f, 0f), true);
            spool.transform.localScale = Vector3.one * 0.85f;
            Vector3 tip = _root.TransformPoint(origin + (turn * new Vector3(0f, -2.6f * Size, -0.05f)));
            Vector3 to = spool.transform.position + new Vector3(-0.1f, 0.04f, -0.22f);
            Strand(color, new[] { tip, tip + new Vector3(0.02f, -0.1f, -0.05f), Vector3.Lerp(tip, to, 0.55f) + new Vector3(-0.04f, -0.02f, -0.1f), to }, 0.02f);
        }

        private static void KnitCube(Material material, Vector3 position, Quaternion rotation, float size)
        {
            GameObject cube = Add(CubePath, position, rotation);
            cube.transform.localScale = Vector3.one * size;
            foreach (Transform child in cube.transform)
            {
                child.gameObject.SetActive(false);
            }

            MeshRenderer renderer = cube.GetComponentInChildren<MeshRenderer>(true);
            renderer.enabled = true;
            renderer.sharedMaterial = material;
        }

        /// <summary>A soft yarn strand: a tube along a smooth curve through the points (world space), in the wound yarn look.</summary>
        private static void Strand(string color, Vector3[] points, float radius)
        {
            const int Steps = 90;
            const int Sides = 12;
            List<Vector3> path = new();
            for (int i = 0; i <= Steps; i++)
            {
                path.Add(CatmullRom(points, i / (float)Steps));
            }

            List<Vector3> verts = new();
            List<Vector3> normals = new();
            List<Vector2> uvs = new();
            List<int> tris = new();
            Vector3 up = Vector3.forward;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 tangent = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 side = Vector3.Cross(tangent, up).normalized;
                if (side.sqrMagnitude < 0.01f)
                {
                    side = Vector3.Cross(tangent, Vector3.up).normalized;
                }

                Vector3 normalUp = Vector3.Cross(side, tangent);
                for (int s = 0; s <= Sides; s++)
                {
                    float a = s / (float)Sides * Mathf.PI * 2f;
                    Vector3 n = (Mathf.Cos(a) * side) + (Mathf.Sin(a) * normalUp);
                    verts.Add(_root.InverseTransformPoint(path[i]) + (n * radius));
                    normals.Add(n);
                    uvs.Add(new Vector2(i / 8f, s / (float)Sides));
                }
            }

            for (int i = 0; i < path.Count - 1; i++)
            {
                for (int s = 0; s < Sides; s++)
                {
                    int a = (i * (Sides + 1)) + s;
                    int b = a + Sides + 1;
                    tris.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            }

            Mesh mesh = new() { name = "IconStrand", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            _temp.Add(mesh);
            GameObject go = new("Strand", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(_root, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = _palette.GetWoundMaterial(ColorIndex(color));
        }

        private static Vector3 CatmullRom(Vector3[] p, float t)
        {
            int segments = p.Length - 1;
            float scaled = Mathf.Clamp01(t) * segments;
            int i = Mathf.Min(Mathf.FloorToInt(scaled), segments - 1);
            float u = scaled - i;
            Vector3 p0 = p[Mathf.Max(i - 1, 0)];
            Vector3 p1 = p[i];
            Vector3 p2 = p[i + 1];
            Vector3 p3 = p[Mathf.Min(i + 2, segments)];
            return 0.5f * ((2f * p1) + ((-p0 + p2) * u) + (((2f * p0) - (5f * p1) + (4f * p2) - p3) * u * u) + ((-p0 + (3f * p1) - (3f * p2) + p3) * u * u * u));
        }

        private static void Square(string name, float halfHeight, System.Action build)
        {
            _root = new GameObject("AppIconStage") { hideFlags = HideFlags.HideAndDontSave }.transform;
            _root.position = Stage;
            RenderTexture target = null;
            Texture2D image = null;
            try
            {
                build();
                GameObject eye = new("Eye");
                eye.transform.SetParent(_root, false);
                eye.transform.localPosition = new Vector3(0f, 0f, -5f);
                Camera camera = eye.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = halfHeight;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 20f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                target = new RenderTexture(AppIconSize, AppIconSize, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = Samples };
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image = new Texture2D(AppIconSize, AppIconSize, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0, 0, AppIconSize, AppIconSize), 0, 0);
                image.Apply();
                RenderTexture.active = null;
                camera.targetTexture = null;
                File.WriteAllBytes($"{AppIconFolder}/{name}.png", image.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(_root.gameObject);
                foreach (Object o in _temp)
                {
                    Object.DestroyImmediate(o);
                }

                _temp.Clear();
                if (target != null)
                {
                    target.Release();
                    Object.DestroyImmediate(target);
                }

                if (image != null)
                {
                    Object.DestroyImmediate(image);
                }
            }
        }
    }
}
