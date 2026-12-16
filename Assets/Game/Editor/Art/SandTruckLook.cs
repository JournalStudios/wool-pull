using ThreadPuzzle.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Sand Truck look: builds this game's spool / cube / coil materials from the untouched truck materials in
    /// Art/SandTruck/Source (shader "SandTruck/Pastel Truck") and points the yarn palette at them.
    /// Colours and light values are copied as they are. Only four things are refitted to our meshes: the gradient
    /// range (truck size), the key light (ours comes from the upper left, with rim / bounce / fake occlusion), the
    /// highlight strength (flat cube faces) and the baked AO (painted for the truck's UVs, so it is off). The old Plastic_ / Yarn_ materials stay in the project.
    /// </summary>
    public static class SandTruckLook
    {
        private const string Root = "Assets/Game/Art/SandTruck";
        private const string SourceFolder = Root + "/Source";
        private const string MaterialFolder = Root + "/Materials";
        private const string TextureFolder = "Assets/Game/Art/Generated";
        private const string PalettePath = "Assets/Game/Data/YarnPalette.asset";
        private const string YarnShader = "ThreadPuzzle/Pastel Yarn";

        // Soft "studio" key light for our forward camera (Sand Truck's own direction is made for a camera that looks down).
        private static readonly Vector4 KeyLightDirection = new Vector4(-0.62f, 0.72f, -0.62f, 0f);
        private const float KeyLightSharpness = 0.5f;
        private const float KeyLightCutoff = 0.57f;
        private const float EdgeDarkening = 0.12f;

        private const float FadedAlpha = 0.82f;
        private const float CoilTwistRepeats = 18f;

        // Fitted to truck roof colours measured on Sand Truck screenshots: our meshes use the 65-90 % part of the truck's
        // bottom -> middle -> top gradient (bobbin is 0.5 high, cube is 1 high).
        private static readonly Vector2 BobbinGradient = new Vector2(-1.55f, 0.45f);
        private static readonly Vector2 CubeGradient = new Vector2(-3.1f, 0.9f);
        private const float PaletteTopShare = 0.7f;

        // Flat cube faces look straight at the camera, so the truck's full highlight would cover them and turn the paint pale.
        private const float CubeHighlight = 0.15f;
        private const float SpoolHighlight = 0.5f;

        [MenuItem("Thread Puzzle/Art/Apply Sand Truck Colours")]
        public static void ApplyColours()
        {
            YarnPalette palette = AssetDatabase.LoadAssetAtPath<YarnPalette>(PalettePath);
            Shader yarn = Shader.Find(YarnShader);
            if (palette == null || yarn == null)
            {
                Debug.LogWarning("[SandTruckLook] Palette or shaders missing - nothing changed.");
                return;
            }

            Texture2D wool = WoolMap("Wool_Cube", false), woolNormal = WoolMap("Wool_Cube_Normal", true);
            Texture2D coil = Texture("Coil_Albedo"), coilNormal = Texture("Coil_Normal");
            YarnColorEntry[] entries = new YarnColorEntry[palette.Count];
            for (int i = 0; i < palette.Count; i++)
            {
                string name = palette.GetName(i);
                Material source = Source(name);
                if (source == null)
                {
                    Debug.LogWarning($"[SandTruckLook] No truck material for {name} - kept the old one.");
                    entries[i] = palette.EditorGetEntry(i);
                    continue;
                }

                Material spool = Build($"Spool_{name}", yarn, source, BobbinGradient, SpoolHighlight);
                Material faded = Build($"SpoolFade_{name}", yarn, source, BobbinGradient, SpoolHighlight);
                SpoolLight(spool);
                SpoolLight(faded);
                Fade(faded);
                Material cube = Build($"Cube_{name}", yarn, source, CubeGradient, CubeHighlight);
                Wool(cube, wool, woolNormal);
                Material wound = Build($"Coil_{name}", yarn, source, BobbinGradient, CubeHighlight);
                Stitch(wound, coil, coilNormal, new Vector2(CoilTwistRepeats, 1f), 1f, 1.25f);
                Light(wound, 0.35f, 0.25f);

                // [HDR] shader colours are linear; the palette colour (threads, pops) is a normal sRGB colour.
                Color screen = Color.Lerp(source.GetColor("_MiddleColor"), source.GetColor("_TopColor"), PaletteTopShare).gamma;
                screen.a = 1f;
                entries[i] = new YarnColorEntry(name, screen, cube, wound, spool, faded);
            }

            palette.EditorSetColors(entries);
            SerializedObject data = new(palette);
            data.FindProperty("_hiddenMaterial").objectReferenceValue = HiddenCube(yarn, wool, woolNormal);
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(palette);
            AssetDatabase.SaveAssets();
            Debug.Log("[SandTruckLook] Sand Truck colours applied to the yarn palette.");
        }

        /// <summary>Hidden cubes: the same raised wool in a plain grey that no yarn colour uses.</summary>
        private static Material HiddenCube(Shader yarn, Texture2D wool, Texture2D woolNormal)
        {
            Material m = Build("Cube_Hidden", yarn, Load("PASTEL_WHITE"), CubeGradient, CubeHighlight);
            Color grey = new(0.30f, 0.30f, 0.36f);
            m.SetColor("_TopColor", grey);
            m.SetColor("_MiddleColor", grey * 0.9f);
            m.SetColor("_BottomColor", grey * 0.6f);
            m.SetColor("_DarkTint", grey * 0.35f);
            m.SetColor("_FakeShadowColor", grey);
            Wool(m, wool, woolNormal);
            return m;
        }

        private static Material Source(string colorName)
        {
            switch (colorName)
            {
                case "Cream": return Load("PASTEL_SKIN");
                case "Black": return Load("PASTEL_GREY");
                case "Brown": return BuildBrown();
                default: return Load("PASTEL_" + colorName.ToUpperInvariant());
            }
        }

        private static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{SourceFolder}/{name}.mat");

        /// <summary>Sand Truck has no brown truck: the skin truck's light values with this game's brown.</summary>
        private static Material BuildBrown()
        {
            Material skin = Load("PASTEL_SKIN");
            if (skin == null)
            {
                return null;
            }

            string path = $"{MaterialFolder}/PASTEL_BROWN (ours).mat";
            Material brown = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (brown != null)
            {
                return brown;
            }

            brown = new Material(skin);
            brown.SetColor("_TopColor", new Color(0.30f, 0.105f, 0.038f));
            brown.SetColor("_MiddleColor", new Color(0.25f, 0.085f, 0.03f));
            brown.SetColor("_BottomColor", new Color(0.12f, 0.04f, 0.015f));
            brown.SetColor("_DarkTint", new Color(0.07f, 0.022f, 0.01f));
            brown.SetColor("_FakeLightColor", new Color(1f, 0.75f, 0.5f));
            brown.SetColor("_FakeShadowColor", new Color(0.4f, 0.2f, 0.12f));
            brown.SetColor("_HighlightColor", new Color(0.8f, 0.5f, 0.32f));
            AssetDatabase.CreateAsset(brown, path);
            return brown;
        }

        private static Material Build(string name, Shader shader, Material source, Vector2 gradient, float highlight)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, path);
            }

            m.shader = shader;
            m.CopyMatchingPropertiesFromMaterial(source);
            m.SetFloat("_GradientMin", gradient.x);
            m.SetFloat("_GradientMax", gradient.y);
            m.SetFloat("_HighlightStrength", source.GetFloat("_HighlightStrength") * highlight);
            // Key light from the upper left: the figure's left side is bright and its right side is in soft shade, so it reads as 3D.
            m.SetVector("_FakeLightDirection", KeyLightDirection.normalized);
            m.SetFloat("_FakeShadowSharpness", KeyLightSharpness);
            m.SetFloat("_FakeShadowCutoff", KeyLightCutoff);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        private static void Light(Material m, float rim, float bounce)
        {
            m.SetFloat("_RimStrength", rim);
            m.SetFloat("_BounceStrength", bounce);
            m.SetFloat("_RichShade", 1f);
            m.SetFloat("_EdgeDarkening", EdgeDarkening);
        }

        private static void SpoolLight(Material m)
        {
            Light(m, 0.6f, 0.3f);
            m.SetFloat("_GlossStrength", 0.35f);
            m.SetFloat("_WaistStrength", 0.45f);
            m.SetFloat("_SideStrength", 0.16f);
        }

        private static void CubeLight(Material m)
        {
            Light(m, 0.4f, 0.25f);
            m.SetFloat("_SeamStrength", 0f); // the wool map already darkens the rounded cube edge
            m.SetVector("_HeightRange", new Vector4(-0.2f, 3.6f, 0f, 0f));
            m.SetFloat("_HeightStrength", 0.12f);
        }

        private static void Stitch(Material m, Texture2D albedo, Texture2D normal, Vector2 tiling, float relief, float boost)
        {
            m.SetTexture("_BaseMap", albedo);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", relief);
            m.SetFloat("_StitchBoost", boost);
        }

        /// <summary>Raised wool (Tools/wool_tex.py): relief light + parallax from the height map.</summary>
        private static void Wool(Material m, Texture2D map, Texture2D normal)
        {
            Stitch(m, map, normal, Vector2.one, 1f, 1.22f);
            CubeLight(m);
            m.SetFloat("_WoolRelief", 1f);
            m.EnableKeyword("_WOOL_RELIEF");
            m.SetFloat("_ReliefLight", 0.9f);
            m.SetFloat("_ReliefDepth", 0.045f);
        }

        /// <summary>Data maps: no sRGB, clamped (one map = one cube face), mipmaps + a little anisotropy for faces seen from the side.</summary>
        private static Texture2D WoolMap(string name, bool isNormal)
        {
            string path = $"{TextureFolder}/{name}.png";
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear; // no sudden sharp / soft jump while the figure turns
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void Fade(Material m)
        {
            m.SetFloat("_Alpha", FadedAlpha);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        private static Texture2D Texture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{name}.png");

        // ---------------------------------------------------------------- contact shadow

        private const string SpoolPrefab = "Assets/Game/Prefabs/Spool.prefab";
        private const string ShadowName = "ContactShadow";
        private const int ShadowQueueOffset = -50;
        private static readonly Color ShadowColor = new Color(0.05f, 0.08f, 0.20f, 0.85f);
        private static readonly Vector3 ShadowPosition = new Vector3(0.035f, -0.262f, -0.03f);
        private static readonly Vector3 ShadowScale = new Vector3(0.82f, 0.82f, 1f);

        /// <summary>One soft dark quad under the spool (no realtime shadows). Only adds the child when it is missing.</summary>
        [MenuItem("Thread Puzzle/Art/Add Spool Contact Shadow")]
        public static void AddContactShadow()
        {
            string path = $"{MaterialFolder}/SpoolShadow.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Material blob = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Materials/BlobShadow.mat");
                m = new Material(blob);
                m.SetColor("_BaseColor", ShadowColor);
                m.SetFloat("_QueueOffset", ShadowQueueOffset); // drawn before the see-through back spools
                m.renderQueue = (int)RenderQueue.Transparent + ShadowQueueOffset;
                m.enableInstancing = true;
                AssetDatabase.CreateAsset(m, path);
            }

            GameObject root = PrefabUtility.LoadPrefabContents(SpoolPrefab);
            if (root.transform.Find(ShadowName) == null)
            {
                GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = ShadowName;
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.transform.SetParent(root.transform, false);
                quad.transform.SetLocalPositionAndRotation(ShadowPosition, Quaternion.Euler(90f, 0f, 0f));
                quad.transform.localScale = ShadowScale;
                MeshRenderer renderer = quad.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = m;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                PrefabUtility.SaveAsPrefabAsset(root, SpoolPrefab);
            }

            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- background

        private const string BackgroundArt = Root + "/Background";
        private const string BackgroundObject = "Background";

        // Width of one ground texture in the world: same zoom as on Sand Truck's Level 1 screen.
        private const float GroundWorldWidth = 28.8f;
        private const float GroundAspect = 852f / 1846f;
        private static readonly Color GroundTint = new Color(0.67f, 0.70f, 0.77f); // darker than Sand Truck (0.89) so the colours stand out

        /// <summary>Sand Truck Level 1: ground on the existing background quad (its transform is not touched), without its props.</summary>
        [MenuItem("Thread Puzzle/Art/Apply Sand Truck Level 1 Background (open Gameplay scene)")]
        public static void ApplyBackground()
        {
            GameObject quad = GameObject.Find(BackgroundObject);
            Texture2D ground = AssetDatabase.LoadAssetAtPath<Texture2D>($"{BackgroundArt}/Soft blue-gray tactile game ground.png");
            if (quad == null || ground == null || !quad.TryGetComponent(out MeshRenderer renderer))
            {
                Debug.LogWarning("[SandTruckLook] Open the Gameplay scene (needs its Background quad) first.");
                return;
            }

            string path = $"{MaterialFolder}/SandTruckGround.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }

            Vector3 size = quad.transform.lossyScale;
            Vector2 tiling = new Vector2(size.x / GroundWorldWidth, size.y * GroundAspect / GroundWorldWidth);
            m.SetTexture("_BaseMap", ground);
            m.SetColor("_BaseColor", GroundTint);
            m.SetTextureScale("_BaseMap", tiling);
            m.SetTextureOffset("_BaseMap", (Vector2.one - tiling) * 0.5f);
            EditorUtility.SetDirty(m);
            renderer.sharedMaterial = m;

            EditorSceneManager.MarkSceneDirty(quad.scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Sand Truck's colour grading (contrast + saturation only, no tonemapping / bloom / vignette) on the scene's Global Volume.</summary>
        [MenuItem("Thread Puzzle/Art/Apply Sand Truck Grading (open Gameplay scene)")]
        public static void ApplyGrading()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root + "/SandTruckGrading.asset");
            Volume volume = Object.FindFirstObjectByType<Volume>();
            if (profile == null || volume == null)
            {
                Debug.LogWarning("[SandTruckLook] Grading profile or Global Volume missing - nothing changed.");
                return;
            }

            volume.sharedProfile = profile;
            EditorUtility.SetDirty(volume);
            EditorSceneManager.MarkSceneDirty(volume.gameObject.scene);
        }
    }
}
