using System.IO;
using ThreadPuzzle.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Writes the placeholder yarn art: knit / wound / thread textures, the rounded cube mesh and all yarn,
    /// plastic, thread, background, slot, shadow and FX materials. Re-run = regenerated (tweaks to these
    /// generated materials are lost, so swap in real art by assigning NEW materials instead).
    /// </summary>
    public static partial class ArtGenerator
    {
        private const string TextureFolder = "Assets/Game/Art/Generated";
        private const string MaterialFolder = "Assets/Game/Art/Materials";
        private const string PalettePath = "Assets/Game/Data/YarnPalette.asset";
        private const string LitShader = "Universal Render Pipeline/Lit";
        private const string UnlitShader = "Universal Render Pipeline/Unlit";
        private const string ParticleShader = "Universal Render Pipeline/Particles/Unlit";
        private const string YarnShader = "ThreadPuzzle/Yarn";
        private const int KnitSize = 256;
        private const int SmallSize = 128;
        private const float FadedSpoolAlpha = 0.55f;

        // Brightness per yarn part so cube, thread and spool read as the SAME palette colour on screen
        // (the stitch / ply / coil textures darken by different amounts). Measured in the Gameplay scene.
        private const float KnitExposure = 1.05f;
        private const float KnitCrevice = 0.74f;
        private const float ThreadExposure = 1.4f;
        private const float WoundExposure = 1.35f;
        private const float PlasticSmoothness = 0.6f;

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int BumpMap = Shader.PropertyToID("_BumpMap");
        private static readonly int BumpScale = Shader.PropertyToID("_BumpScale");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");

        [MenuItem("Thread Puzzle/Art/Generate Placeholder Art")]
        private static void GenerateFromMenu()
        {
            if (EditorUtility.DisplayDialog("Generate placeholder art?",
                    "Rewrites the generated yarn textures, rounded cube mesh and the generated materials.", "Generate", "Cancel"))
            {
                Generate();
            }
        }

        public static void Generate()
        {
            EnsureFolder(TextureFolder);
            EnsureFolder(MaterialFolder);

            float[] knit = ProceduralTextures.KnitHeight(KnitSize, 2, 2);
            Texture2D knitAlbedo = SaveTexture(ProceduralTextures.AlbedoFromHeight(knit, KnitSize, KnitCrevice, 1f), "Knit_Albedo", false, TextureWrapMode.Repeat);
            Texture2D knitNormal = SaveTexture(ProceduralTextures.NormalFromHeight(knit, KnitSize, 2.5f), "Knit_Normal", true, TextureWrapMode.Repeat);

            float[] wound = ProceduralTextures.WoundHeight(SmallSize, 15);
            Texture2D woundAlbedo = SaveTexture(ProceduralTextures.AlbedoFromHeight(wound, SmallSize, 0.45f, 1f), "Wound_Albedo", false, TextureWrapMode.Repeat);
            Texture2D woundNormal = SaveTexture(ProceduralTextures.NormalFromHeight(wound, SmallSize, 4f), "Wound_Normal", true, TextureWrapMode.Repeat);

            Texture2D thread = SaveTexture(ProceduralTextures.Thread(128, 32, 2), "Thread", false, TextureWrapMode.Repeat);
            float[] tube = ProceduralTextures.YarnTubeHeight(128, 64, 2, 2);
            Texture2D tubeAlbedo = SaveTexture(ProceduralTextures.AlbedoFromHeight(tube, 128, 64, 0.42f, 1f), "YarnTube_Albedo", false, TextureWrapMode.Repeat);
            Texture2D tubeNormal = SaveTexture(ProceduralTextures.NormalFromHeight(tube, 128, 64, 3f), "YarnTube_Normal", true, TextureWrapMode.Repeat);
            Texture2D background = SaveTexture(ProceduralTextures.Background(256,
                new Color(0.29f, 0.29f, 0.40f), new Color(0.19f, 0.19f, 0.28f),
                new Color(0.34f, 0.34f, 0.46f, 0.5f), new Vector2(0.5f, 0.7f), 0.6f), "Background", false, TextureWrapMode.Clamp);
            Texture2D frame = SaveTexture(ProceduralTextures.RoundedFrame(SmallSize, 0.16f, 0.07f, 0.12f, 0.55f), "RoundedFrame", false, TextureWrapMode.Clamp);
            Texture2D softDot = SaveTexture(ProceduralTextures.SoftDot(64, 1.6f), "SoftDot", false, TextureWrapMode.Clamp);
            Texture2D curl = SaveTexture(ProceduralTextures.Curl(64, 0.05f), "Curl", false, TextureWrapMode.Clamp);

            SaveRoundedCube();
            BuildYarnMaterials(knitAlbedo, knitNormal, woundAlbedo, woundNormal);

            Transparent(LoadOrCreate("Thread", ParticleShader), thread, Color.white);
            // 3D thread tube: white, the tube mesh's vertex colour gives each thread its yarn colour.
            Yarn(LoadOrCreate("ThreadYarn", YarnShader), Color.white, tubeAlbedo, tubeNormal, 1.1f, Vector2.one, 0.3f, ThreadExposure, 0.18f, 20f);
            Material bg = LoadOrCreate("Background", UnlitShader);
            bg.SetTexture(BaseMap, background);
            bg.SetColor(BaseColor, Color.white);
            Transparent(LoadOrCreate("RackSlot", UnlitShader), frame, Color.white);
            Transparent(LoadOrCreate("BlobShadow", UnlitShader), softDot, new Color(0.02f, 0.04f, 0.15f, 0.45f));
            Transparent(LoadOrCreate("YarnFx", ParticleShader), curl, Color.white);
            Transparent(LoadOrCreate("PopDot", ParticleShader), softDot, Color.white);
            Lit(LoadOrCreate("Socket_Rim", LitShader), new Color(0.22f, 0.22f, 0.31f), null, null, 0f, 0.35f, Vector2.one);
            Lit(LoadOrCreate("Socket_Hole", LitShader), new Color(0.07f, 0.07f, 0.11f), null, null, 0f, 0.2f, Vector2.one);
            BuildBadgeFont();
            BuildSoftYarn();

            AssetDatabase.SaveAssets();
            Debug.Log("[ArtGenerator] Placeholder yarn art generated.");
        }

        /// <summary>Shared outlined font material for spool count badges (one material, no per-spool instances).</summary>
        private static void BuildBadgeFont()
        {
            const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
            TMPro.TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(FontPath);
            if (font == null)
            {
                Debug.LogWarning("[ArtGenerator] LiberationSans SDF not found - badge font material skipped.");
                return;
            }

            string path = $"{MaterialFolder}/BadgeFont.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(font.material);
                AssetDatabase.CreateAsset(m, path);
            }

            // Overlay = always drawn on top, so the spool's own disc rim never cuts the number.
            Shader overlay = Shader.Find("TextMeshPro/Distance Field Overlay");
            if (overlay != null && m.shader != overlay)
            {
                m.shader = overlay;
            }

            m.EnableKeyword("OUTLINE_ON");
            m.SetFloat("_FaceDilate", 0.35f);
            m.SetFloat("_OutlineWidth", 0.24f);
            m.SetColor("_OutlineColor", new Color(0.09f, 0.07f, 0.06f));
            EditorUtility.SetDirty(m);
        }

        private static void BuildYarnMaterials(Texture2D knitAlbedo, Texture2D knitNormal, Texture2D woundAlbedo, Texture2D woundNormal)
        {
            YarnPalette palette = AssetDatabase.LoadAssetAtPath<YarnPalette>(PalettePath);
            if (palette == null)
            {
                Debug.LogWarning($"[ArtGenerator] No palette at {PalettePath} - yarn materials skipped.");
                return;
            }

            YarnColorEntry[] entries = new YarnColorEntry[palette.Count];
            for (int i = 0; i < palette.Count; i++)
            {
                YarnColorEntry entry = palette.EditorGetEntry(i);
                Color color = entry.Color;

                Material knit = entry.Material != null ? entry.Material : LoadOrCreate($"Yarn_{entry.Name}", YarnShader);
                Yarn(knit, color, knitAlbedo, knitNormal, 0.6f, Vector2.one, 0.15f, KnitExposure, 0.1f, 10f);

                Material woundMat = LoadOrCreate($"YarnWound_{entry.Name}", YarnShader);
                Yarn(woundMat, color, woundAlbedo, woundNormal, 1f, new Vector2(4f, 1f), 0.3f, WoundExposure, 0.35f, 12f);

                Material plastic = LoadOrCreate($"Plastic_{entry.Name}", LitShader);
                Lit(plastic, color, null, null, 0f, PlasticSmoothness, Vector2.one);
                NoReflections(plastic);

                Material fade = LoadOrCreate($"PlasticFade_{entry.Name}", LitShader);
                Lit(fade, color, null, null, 0f, PlasticSmoothness, Vector2.one);
                NoReflections(fade);
                LitTransparent(fade, FadedSpoolAlpha);

                entries[i] = new YarnColorEntry(entry.Name, color, knit, woundMat, plastic, fade);
            }

            palette.EditorSetColors(entries);
            EditorUtility.SetDirty(palette);
        }

        /// <summary>Turns off sky reflections on a Lit material (they wash the colour grey); keeps a small light highlight for a plastic shine.</summary>
        private static void NoReflections(Material m)
        {
            m.SetFloat("_EnvironmentReflections", 0f);
            m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            m.SetFloat("_SpecularHighlights", 1f);
            m.DisableKeyword("_SPECULARHIGHLIGHTS_OFF");
            EditorUtility.SetDirty(m);
        }

        /// <summary>Soft yarn material (custom ThreadPuzzle/Yarn shader): stitch albedo + normal, wrap light, fuzz sheen.</summary>
        private static void Yarn(Material m, Color color, Texture2D albedo, Texture2D normal, float relief, Vector2 tiling, float sheen,
            float exposure, float shine, float shineGloss)
        {
            Shader shader = Shader.Find(YarnShader);
            if (shader == null)
            {
                Debug.LogWarning("[ArtGenerator] ThreadPuzzle/Yarn shader missing - material left as is.");
                return;
            }

            if (m.shader != shader)
            {
                m.shader = shader;
            }

            m.SetColor(BaseColor, color);
            m.SetTexture(BaseMap, albedo);
            m.SetTextureScale(BaseMap, tiling);
            m.SetTexture(BumpMap, normal);
            m.SetFloat(BumpScale, relief);
            m.SetFloat("_SheenStrength", sheen);
            m.SetFloat("_Exposure", exposure);
            m.SetFloat("_ShineStrength", shine);
            m.SetFloat("_ShineGloss", shineGloss);
            m.SetColor("_ShadowTint", Color.white);
            m.SetFloat("_Saturation", 1f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }

        private static void Lit(Material m, Color color, Texture2D albedo, Texture2D normal, float bump, float smoothness, Vector2 tiling)
        {
            if (m.shader.name != LitShader)
            {
                m.shader = Shader.Find(LitShader);
            }

            m.SetColor(BaseColor, color);
            m.SetTexture(BaseMap, albedo);
            m.SetTextureScale(BaseMap, tiling);
            m.SetTexture(BumpMap, normal);
            m.SetTextureScale(BumpMap, tiling);
            m.SetFloat(BumpScale, bump);
            m.SetFloat(Smoothness, smoothness);
            if (normal != null)
            {
                m.EnableKeyword("_NORMALMAP");
            }
            else
            {
                m.DisableKeyword("_NORMALMAP");
            }

            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }

        /// <summary>Same colour, see-through: for spools waiting at the back of the tray. ZWrite stays on so the bobbin never shows its own inside.</summary>
        private static void LitTransparent(Material m, float alpha)
        {
            Color c = m.GetColor(BaseColor);
            c.a = alpha;
            m.SetColor(BaseColor, c);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 1f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
        }

        /// <summary>URP alpha-blended setup; soft particles / fading forced OFF (invisible on device with depth off).</summary>
        private static void Transparent(Material m, Texture2D texture, Color color)
        {
            m.SetTexture(BaseMap, texture);
            m.SetColor(BaseColor, color);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SoftParticlesEnabled", 0f);
            m.DisableKeyword("_SOFTPARTICLES_ON");
            m.DisableKeyword("_FADING_ON");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
        }

        private static Material LoadOrCreate(string name, string shader)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null)
            {
                return m;
            }

            m = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        private static void SaveRoundedCube()
        {
            SaveMesh(RoundedCubeMesh.Build(4, 0.14f), TextureFolder + "/RoundedCube.asset");
            SaveMesh(BobbinMesh.Build(28), TextureFolder + "/Bobbin.asset");
            SaveMesh(YarnRollMesh.Build(28, 5, 8, 0.38f), TextureFolder + "/YarnRoll.asset");
        }

        /// <summary>Writes a mesh asset; an existing one is updated in place so references (GUID) stay valid.</summary>
        private static void SaveMesh(Mesh fresh, string meshPath)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(fresh, meshPath);
                return;
            }

            EditorUtility.CopySerialized(fresh, existing);
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(existing);
        }

        private static Texture2D SaveTexture(Texture2D tex, string name, bool isNormal, TextureWrapMode wrap)
        {
            string path = $"{TextureFolder}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.wrapMode = wrap;
            importer.alphaIsTransparency = !isNormal;
            importer.mipmapEnabled = true;
            importer.sRGBTexture = !isNormal;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
