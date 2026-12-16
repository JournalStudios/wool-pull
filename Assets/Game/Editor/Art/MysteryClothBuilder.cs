using System.Collections.Generic;
using System.IO;
using TMPro;
using ThreadPuzzle.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Builds the mystery cloth (draped mesh with folds + opaque / see-through materials), the reveal sparkles and the
    /// solid yarn dots of a full spool, and puts them on the Spool and YarnFx prefabs. Running it again rebuilds the mesh
    /// and textures; materials and particle values that already exist are left as the developer set them.
    /// </summary>
    public static class MysteryClothBuilder
    {
        private const string Folder = "Assets/Game/Art/Mystery";
        private const string SpoolPath = "Assets/Game/Prefabs/Spool.prefab";
        private const string FxPath = "Assets/Game/Prefabs/YarnFx.prefab";
        private const string RestPath = Folder + "/MysteryCloth.mat";
        private const string FlyPath = Folder + "/MysteryCloth_Fly.mat";
        private const string SparkleName = "RevealSparkle";

        // Cloth shape (metres, spool local space). The bobbin is 0.252 wide (radius) and reaches from -0.25 to 0.252.
        // Seen from the front it must stay inside the spool's own outline: the rows are tight, a longer or wider hem hangs over the next spool.
        private const int Around = 88;
        private const int TopRings = 3;
        private const int CornerRings = 4;
        private const int SkirtRings = 9;
        private const float TopY = 0.258f;
        private const float RimRadius = 0.254f;
        private const float CornerRadius = 0.03f;
        private const float WaistRadius = 0.220f;
        private const float HemRadius = 0.238f;
        private const float HemY = -0.172f;
        private const float FoldDepth = 0.024f;

        [MenuItem("Thread Puzzle/Art/Build Mystery Cloth + Pop Dots")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(Folder).Replace('\\', '/'), Path.GetFileName(Folder));
            }

            Mesh mesh = SaveMesh(ClothMesh(), Folder + "/MysteryCloth.asset");
            ClothMaterial(RestPath, false);
            ClothMaterial(FlyPath, true);
            Material sparkle = ParticleMaterial("RevealSparkle", Picture("Sparkle", SparkleAlpha), true);
            Material dot = ParticleMaterial("PopDotSolid", Picture("SolidDot", DotAlpha), false);
            // New material files are saved and read back first: importing the pictures can drop fresh, unsaved ones.
            AssetDatabase.SaveAssets();
            PatchSpool(mesh, AssetDatabase.LoadAssetAtPath<Material>(RestPath), AssetDatabase.LoadAssetAtPath<Material>(FlyPath));
            PatchFx(sparkle, dot);
            AssetDatabase.SaveAssets();
            Debug.Log("[MysteryClothBuilder] Cloth, sparkles and pop dots are on the prefabs.");
        }

        // ---------------------------------------------------------------- cloth

        private static Mesh ClothMesh()
        {
            int rings = TopRings + CornerRings + SkirtRings;
            List<Vector3> vertices = new();
            List<Vector2> uvs = new();
            List<Color> colors = new();
            List<int> triangles = new();
            for (int r = 0; r <= rings; r++)
            {
                for (int a = 0; a <= Around; a++)
                {
                    float share = (float)a / Around;
                    float angle = share * Mathf.PI * 2f;
                    Vector3 point = Profile(r, angle, out float hem, out float fold);
                    vertices.Add(new Vector3(Mathf.Cos(angle) * point.x, point.y, Mathf.Sin(angle) * point.x));
                    uvs.Add(new Vector2(share, (float)r / rings));
                    colors.Add(new Color(hem, fold, 0f, 1f));
                }
            }

            int row = Around + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int a = 0; a < Around; a++)
                {
                    int i = (r * row) + a;
                    triangles.Add(i);
                    triangles.Add(i + 1);
                    triangles.Add(i + row);
                    triangles.Add(i + 1);
                    triangles.Add(i + row + 1);
                    triangles.Add(i + row);
                }
            }

            Mesh mesh = new() { name = "MysteryCloth" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();

            // The first and last column are the same line: share their normals so no seam shows.
            Vector3[] normals = mesh.normals;
            for (int r = 0; r <= rings; r++)
            {
                int first = r * row;
                int last = first + Around;
                normals[first] = normals[last] = r == 0 ? Vector3.up : (normals[first] + normals[last]).normalized;
            }

            for (int a = 0; a <= Around; a++)
            {
                normals[a] = Vector3.up;
            }

            mesh.normals = normals;
            mesh.RecalculateBounds();

            // Room for the flaring hem, so the cloth is never culled while it flies off.
            Bounds bounds = mesh.bounds;
            bounds.Expand(0.6f);
            mesh.bounds = bounds;
            return mesh;
        }

        /// <summary>Radius (x) and height (y) of ring r: flat top, rounded rim, then a skirt with folds that grow towards the hem.</summary>
        private static Vector3 Profile(int r, float angle, out float hem, out float fold)
        {
            hem = 0f;
            fold = 1f;
            float flatRadius = RimRadius - CornerRadius;
            if (r <= TopRings)
            {
                float share = (float)r / TopRings;
                return new Vector3(flatRadius * share, TopY - (0.004f * share * share));
            }

            if (r <= TopRings + CornerRings)
            {
                float turn = (float)(r - TopRings) / CornerRings * Mathf.PI * 0.5f;
                return new Vector3(flatRadius + (Mathf.Sin(turn) * CornerRadius), TopY - 0.004f - CornerRadius + (Mathf.Cos(turn) * CornerRadius));
            }

            hem = (float)(r - TopRings - CornerRings) / SkirtRings;
            float wave = (0.6f * Mathf.Cos((angle * 11f) + 0.6f)) + (0.28f * Mathf.Cos((angle * 6f) + 2.1f)) + (0.22f * Mathf.Cos((angle * 17f) + 1.2f));
            fold = Mathf.Clamp01(0.5f + (wave * 0.5f));
            float shape = Mathf.Pow(fold, 0.8f) - 0.5f;
            float body = hem < 0.5f
                ? Mathf.Lerp(RimRadius, WaistRadius, Mathf.SmoothStep(0f, 1f, hem * 2f))
                : Mathf.Lerp(WaistRadius, HemRadius, Mathf.SmoothStep(0f, 1f, (hem - 0.5f) * 2f));
            float depth = FoldDepth * Mathf.SmoothStep(0f, 1f, hem * 1.6f);
            float start = TopY - 0.004f - CornerRadius;
            float hemY = HemY - (0.016f * shape);
            fold = Mathf.Lerp(1f, fold, Mathf.Clamp01(hem * 2.2f));
            return new Vector3(body + (shape * depth * 2f), Mathf.Lerp(start, hemY, hem));
        }

        private static void ClothMaterial(string path, bool fly)
        {
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
            {
                return;
            }

            Material m = new(Shader.Find("ThreadPuzzle/Mystery Cloth")) { enableInstancing = true };
            if (fly)
            {
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_Cull", (float)CullMode.Off);
                m.SetFloat("_GlintStrength", 0f);
                m.SetFloat("_FoldContrast", 1f);
                m.SetColor("_BaseColor", new Color(0.71f, 0.65f, 0.77f)); // a touch deeper: it has to read on a pale background while fading
                m.SetColor("_ShadowColor", new Color(0.33f, 0.27f, 0.41f));
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)RenderQueue.Transparent + 10;
            }

            AssetDatabase.CreateAsset(m, path);
        }

        private static void PatchSpool(Mesh mesh, Material rest, Material fly)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SpoolPath);
            MysteryCover cover = root.GetComponentInChildren<MysteryCover>(true);
            Transform shroud = cover.transform.Find("Shroud");
            shroud.localScale = Vector3.one;
            shroud.GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = shroud.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = rest;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            TMP_Text mark = cover.GetComponentInChildren<TMP_Text>(true);
            mark.fontSize = 3.7f;
            SerializedObject so = new(cover);
            so.FindProperty("_cloth").objectReferenceValue = renderer;
            so.FindProperty("_mark").objectReferenceValue = mark;
            so.FindProperty("_restMaterial").objectReferenceValue = rest;
            so.FindProperty("_flyMaterial").objectReferenceValue = fly;
            so.FindProperty("_rise").floatValue = 0.42f;
            so.FindProperty("_duration").floatValue = 0.36f;
            so.FindProperty("_fadeCurve").floatValue = 1.15f;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, SpoolPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ---------------------------------------------------------------- particles

        private static void PatchFx(Material sparkleMaterial, Material dotMaterial)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(FxPath);
            if (root.transform.Find(SparkleName) == null)
            {
                SerializedObject so = new(root.GetComponent<YarnFx>());
                PopDots((ParticleSystem)so.FindProperty("_popRing").objectReferenceValue, dotMaterial);
                so.FindProperty("_popBurst").intValue = 60;
                so.FindProperty("_sparkle").objectReferenceValue = Sparkles(root.transform, sparkleMaterial);
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, FxPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>Solid dots in the yarn colour: they jump out of the socket in a ring, slow down, shrink and fade.</summary>
        private static void PopDots(ParticleSystem system, Material material)
        {
            ParticleSystem.MainModule main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.105f);
            main.maxParticles = 200;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.radius = 0.2f;
            shape.radiusThickness = 0.5f;
            Fade(system, 0.45f);
            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.5f));
            system.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        }

        private static ParticleSystem Sparkles(Transform parent, Material material)
        {
            GameObject go = new(SparkleName);
            go.transform.SetParent(parent, false);
            ParticleSystem system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.prewarm = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.85f), new Color(1f, 0.75f, 0.5f));
            main.gravityModifier = 0.25f;
            main.maxParticles = 60;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.16f;
            shape.radiusThickness = 1f;
            Fade(system, 0.5f);
            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = 1;
            return system;
        }

        private static void Fade(ParticleSystem system, float solidUntil)
        {
            Gradient gradient = new();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, solidUntil), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(gradient);
        }

        private static Material ParticleMaterial(string name, Texture2D picture, bool additive)
        {
            string path = $"{Folder}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null)
            {
                return m;
            }

            m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetTexture("_BaseMap", picture);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)(additive ? BlendMode.Zero : BlendMode.One));
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SoftParticlesEnabled", 0f);
            m.DisableKeyword("_SOFTPARTICLES_ON");
            m.DisableKeyword("_FADING_ON");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        // ---------------------------------------------------------------- pictures

        private delegate float AlphaAt(float x, float y);

        private static float DotAlpha(float x, float y) => Mathf.Clamp01((0.9f - Mathf.Sqrt((x * x) + (y * y))) * 16f);

        private static float SparkleAlpha(float x, float y)
        {
            float distance = Mathf.Sqrt((x * x) + (y * y));
            float halo = Mathf.Pow(Mathf.Clamp01(1f - distance), 2.2f) * 0.6f;
            float core = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.34f - distance) * 4.5f));
            return Mathf.Clamp01(halo + core);
        }

        private static Texture2D Picture(string name, AlphaAt alpha)
        {
            const int Size = 64;
            string path = $"{Folder}/{name}.png";
            Texture2D picture = new(Size, Size, TextureFormat.RGBA32, false);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = ((x + 0.5f) / Size * 2f) - 1f;
                    float v = ((y + 0.5f) / Size * 2f) - 1f;
                    picture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha(u, v)));
                }
            }

            File.WriteAllBytes(path, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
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
