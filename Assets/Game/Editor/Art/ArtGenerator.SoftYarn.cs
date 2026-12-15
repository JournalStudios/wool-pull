using ThreadPuzzle.Core;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Soft yarn pass: the twisted-yarn textures for the spool coils and the thread tube (both use the coil's bold
    /// 2-ply twist so the thread reads as string on a phone) and the coil mesh the spools wind one by one.
    /// Only touches ThreadYarn, the YarnWound_* materials and the YarnCoil mesh.
    /// </summary>
    public static partial class ArtGenerator
    {
        private const int SoftWidth = 128;
        private const int SoftHeight = 64;
        private const float SoftThreadExposure = 1.2f;
        private const float SoftCoilExposure = 1.35f;

        // Coil = one yarn loop around the spool core (metres, spool local space). 5 coils fill the waist.
        private const float CoilMajorRadius = 0.168f;
        private const float CoilMinorRadius = 0.037f;
        private const float CoilTwistRepeats = 18f;
        private const float CoilGroove = 0.5f;

        // Thread tube uses the coil's bold 2-ply twist so it reads as string even ~6 px wide on a phone.
        // Tiling < 1 stretches each twist along the thread (twist stripes ~2 thread widths apart) so mipmaps don't blur it flat.
        private const float ThreadRelief = 1f;
        private const float ThreadTwistTiling = 0.55f;
        private const float ThreadSheen = 0.4f;
        private const float ThreadShine = 0.1f;
        private const float CoilNormal = 2.6f;

        [MenuItem("Thread Puzzle/Art/Generate Soft Yarn (thread + coils)")]
        private static void GenerateSoftYarnFromMenu()
        {
            if (EditorUtility.DisplayDialog("Generate soft yarn?",
                    "Rewrites the soft yarn textures, the ThreadYarn + YarnWound_* materials and the YarnCoil mesh.", "Generate", "Cancel"))
            {
                BuildSoftYarn();
                AssetDatabase.SaveAssets();
            }
        }

        private static void BuildSoftYarn()
        {
            EnsureFolder(TextureFolder);
            // Coils on the spool show the twist clearly (deeper grooves) - like a real wound skein.
            float[] coil = ProceduralTextures.YarnTubeHeight(SoftWidth, SoftHeight, 2, 2);
            Texture2D coilAlbedo = SaveTexture(ProceduralTextures.AlbedoFromHeight(coil, SoftWidth, SoftHeight, CoilGroove, 1f), "Coil_Albedo", false, TextureWrapMode.Repeat);
            Texture2D coilNormal = SaveTexture(ProceduralTextures.NormalFromHeight(coil, SoftWidth, SoftHeight, CoilNormal), "Coil_Normal", true, TextureWrapMode.Repeat);
            BuildThreadYarn(coilAlbedo, coilNormal);

            YarnPalette palette = AssetDatabase.LoadAssetAtPath<YarnPalette>(PalettePath);
            if (palette != null)
            {
                for (int i = 0; i < palette.Count; i++)
                {
                    YarnColorEntry entry = palette.EditorGetEntry(i);
                    Material wound = LoadOrCreate($"YarnWound_{entry.Name}", YarnShader);
                    Yarn(wound, entry.Color, coilAlbedo, coilNormal, 1f, new Vector2(CoilTwistRepeats, 1f), 0.45f, SoftCoilExposure, 0.12f, 14f);
                }
            }
            else
            {
                Debug.LogWarning($"[ArtGenerator] No palette at {PalettePath} - coil materials skipped.");
            }

            SaveMesh(CoilMesh.Build(36, 10, CoilMajorRadius, CoilMinorRadius), TextureFolder + "/YarnCoil.asset");
            Debug.Log("[ArtGenerator] Soft yarn textures, thread / coil materials and coil mesh generated.");
        }

        [MenuItem("Thread Puzzle/Art/Rebuild Thread Material (coil twist)")]
        private static void BuildThreadYarnFromMenu()
        {
            Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/Coil_Albedo.png");
            Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/Coil_Normal.png");
            if (albedo == null || normal == null)
            {
                Debug.LogWarning("[ArtGenerator] Coil textures missing - run Generate Soft Yarn first.");
                return;
            }

            BuildThreadYarn(albedo, normal);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Thread tube: white (vertex colour gives the yarn colour) with the coil's bold twist, so it feels like string.</summary>
        private static void BuildThreadYarn(Texture2D albedo, Texture2D normal)
        {
            Yarn(LoadOrCreate("ThreadYarn", YarnShader), Color.white, albedo, normal, ThreadRelief,
                new Vector2(ThreadTwistTiling, 1f), ThreadSheen, SoftThreadExposure, ThreadShine, 14f);
        }
    }
}
