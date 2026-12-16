using System.IO;
using ThreadPuzzle.Gameplay;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Frozen spools: the developer's ice picture (Tools/ice_spool.py) on a quad facing the camera, the number on its top disc
    /// and the shard particles; puts them on the Spool and YarnFx prefabs. Running it again leaves finished prefabs alone.
    /// </summary>
    public static class IceSpoolBuilder
    {
        private const string Folder = "Assets/Game/Art/Ice";
        private const string SpoolPath = "Assets/Game/Prefabs/Spool.prefab";
        private const string FxPath = "Assets/Game/Prefabs/YarnFx.prefab";
        private const string BadgePath = "Assets/Game/Art/Fonts/LilitaOne Badge.mat";
        private const string ShardName = "IceShards";
        private const float SpoolPitch = 28f;

        // Metres. The spool fills 324 x 492 of the 512 picture; this puts it exactly over the real spool's outline.
        private static readonly Vector2 PictureSize = new(0.84f, 0.725f);
        private static readonly Vector3 PictureOffset = new(0f, 0.006f, 0f);
        private static readonly Vector3 NumberOffset = new(0f, 0.168f, -0.02f);
        private const float NumberScale = 1.12f;

        [MenuItem("Thread Puzzle/Art/Build Ice (frozen spools)")]
        public static void Build()
        {
            Material ice = IceMaterial(Import(Folder + "/IceSpool.png", true), Import(Folder + "/Ice_Cracks.png", false));
            Material number = NumberMaterial();
            Material shard = ShardMaterial();
            AssetDatabase.SaveAssets();
            PatchSpool(ice, number);
            PatchFx(shard);
            AssetDatabase.SaveAssets();
            Debug.Log("[IceSpoolBuilder] Frozen spools wear the ice picture.");
        }

        // ---------------------------------------------------------------- materials

        private static Texture2D Import(string path, bool picture)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = picture;
            importer.alphaIsTransparency = picture;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = picture ? 512 : 256;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material IceMaterial(Texture2D picture, Texture2D cracks)
        {
            string path = Folder + "/IceSpool.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("ThreadPuzzle/Ice Spool"));
                m.SetTexture("_BaseMap", picture);
                m.SetTexture("_CrackTex", cracks);
                AssetDatabase.CreateAsset(m, path);
            }

            return m;
        }

        /// <summary>The badge font with a navy outline; drawn right after the ice, so it is always on top of it.</summary>
        private static Material NumberMaterial()
        {
            string path = Folder + "/IceNumber.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(AssetDatabase.LoadAssetAtPath<Material>(BadgePath));
                m.SetColor("_OutlineColor", new Color(0.02f, 0.14f, 0.52f, 1f));
                m.renderQueue = (int)RenderQueue.Transparent + 1;
                AssetDatabase.CreateAsset(m, path);
            }

            return m;
        }

        private static Material ShardMaterial()
        {
            string path = Folder + "/IceShard.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null)
            {
                return m;
            }

            m = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Mystery/PopDotSolid.mat"));
            m.SetTexture("_BaseMap", ShardPicture());
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>One sharp splinter: three corners, a bright side and darker sides (tinted by the particle colour).</summary>
        private static Texture2D ShardPicture()
        {
            const int Size = 64;
            string path = Folder + "/IceShard.png";
            Vector2[] c = { new(-0.75f, -0.62f), new(0.82f, -0.28f), new(-0.1f, 0.86f) };
            Vector2 ridge = new(-0.05f, -0.05f);
            Texture2D picture = new(Size, Size, TextureFormat.RGBA32, false);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    Vector2 p = new(((x + 0.5f) / Size * 2f) - 1f, ((y + 0.5f) / Size * 2f) - 1f);
                    float inside = 1f;
                    for (int i = 0; i < c.Length; i++)
                    {
                        Vector2 a = c[i];
                        Vector2 d = (c[(i + 1) % c.Length] - a).normalized;
                        inside = Mathf.Min(inside, ((d.x * (p.y - a.y)) - (d.y * (p.x - a.x))) * 14f);
                    }

                    Vector2 toTop = c[2] - ridge;
                    float side = (toTop.x * (p.y - ridge.y)) - (toTop.y * (p.x - ridge.x));
                    float shade = p.y < ridge.y - ((p.x - ridge.x) * 0.2f) ? 0.72f : side > 0f ? 1f : 0.86f;
                    picture.SetPixel(x, y, new Color(shade, shade, shade, Mathf.Clamp01(inside)));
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

        // ---------------------------------------------------------------- prefabs

        private static void PatchSpool(Material material, Material number)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SpoolPath);
            SerializedObject blockers = new(root.GetComponentInChildren<SpoolBlockers>(true));
            Transform ice = (Transform)blockers.FindProperty("_ice").objectReferenceValue;
            if (ice.Find("Picture") == null)
            {
                // The holder only scales (swell); the picture itself is a child quad turned to the camera.
                Object.DestroyImmediate(ice.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(ice.GetComponent<MeshFilter>());
                ice.localScale = Vector3.one;
                ice.localRotation = Quaternion.Euler(SpoolPitch, 0f, 0f);
                GameObject picture = GameObject.CreatePrimitive(PrimitiveType.Quad);
                picture.name = "Picture";
                Object.DestroyImmediate(picture.GetComponent<Collider>());
                picture.transform.SetParent(ice, false);
                picture.transform.localPosition = PictureOffset;
                picture.transform.localScale = new Vector3(PictureSize.x, PictureSize.y, 1f);
                MeshRenderer renderer = picture.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                TMP_Text label = (TMP_Text)blockers.FindProperty("_iceLabel").objectReferenceValue;
                label.transform.SetAsLastSibling();
                label.transform.localRotation = Quaternion.identity;
                label.transform.localPosition = NumberOffset;
                label.transform.localScale = Vector3.one * NumberScale;
                label.color = Color.white;
                label.fontSharedMaterial = number;
                blockers.FindProperty("_iceRenderer").objectReferenceValue = renderer;
                blockers.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, SpoolPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void PatchFx(Material material)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(FxPath);
            if (root.transform.Find(ShardName) == null)
            {
                SerializedObject fx = new(root.GetComponent<YarnFx>());
                fx.FindProperty("_iceShards").objectReferenceValue = Shards(root.transform, material);
                fx.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, FxPath);
            }

            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>Splinters that jump out in all directions, spin, fall and fade.</summary>
        private static ParticleSystem Shards(Transform parent, Material material)
        {
            GameObject go = new(ShardName);
            go.transform.SetParent(parent, false);
            ParticleSystem system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.7f, 2.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.17f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.85f, 1f), Color.white);
            main.gravityModifier = 0.55f;
            main.maxParticles = 90;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.2f;
            shape.radiusThickness = 1f;
            ParticleSystem.RotationOverLifetimeModule spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            Gradient gradient = new();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            fade.color = new ParticleSystem.MinMaxGradient(gradient);
            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingOrder = 1;
            return system;
        }
    }
}
