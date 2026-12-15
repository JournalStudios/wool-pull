using ThreadPuzzle.Core;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Soft yarn pass: a soft twisted-yarn texture for the thread tube and the spool coils (shallow rounded grooves,
    /// low contrast, fuzzy sheen - reads as soft yarn, not rope) and the coil mesh the spools wind one by one.
    /// Only touches ThreadYarn, the YarnWound_* materials and the YarnCoil mesh.
    /// </summary>
    public static partial class ArtGenerator
    {
        private const int SoftWidth = 128;
        private const int SoftHeight = 64;
        private const float SoftGroove = 0.8f;
        private const float SoftNormal = 1.2f;
        private const float SoftThreadExposure = 1.2f;
        private const float SoftCoilExposure = 1.35f;

        // Coil = one yarn loop around the spool core (metres, spool local space). 5 coils fill the waist.
        private const float CoilMajorRadius = 0.168f;
        private const float CoilMinorRadius = 0.037f;
        private const float CoilTwistRepeats = 18f;
        private const float CoilGroove = 0.5f;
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
            float[] soft = ProceduralTextures.SoftYarnHeight(SoftWidth, SoftHeight, 2, 3);
            Texture2D albedo = SaveTexture(ProceduralTextures.AlbedoFromHeight(soft, SoftWidth, SoftHeight, SoftGroove, 1f), "SoftYarn_Albedo", false, TextureWrapMode.Repeat);
            Texture2D normal = SaveTexture(ProceduralTextures.NormalFromHeight(soft, SoftWidth, SoftHeight, SoftNormal), "SoftYarn_Normal", true, TextureWrapMode.Repeat);

            // Thread tube: white, vertex colour gives the yarn colour. Low relief + more sheen = soft, fuzzy edge.
            Yarn(LoadOrCreate("ThreadYarn", YarnShader), Color.white, albedo, normal, 0.5f, Vector2.one, 0.45f, SoftThreadExposure, 0.08f, 14f);

            // Coils on the spool show the twist clearly (deeper grooves) - like a real wound skein.
            float[] coil = ProceduralTextures.YarnTubeHeight(SoftWidth, SoftHeight, 2, 2);
            Texture2D coilAlbedo = SaveTexture(ProceduralTextures.AlbedoFromHeight(coil, SoftWidth, SoftHeight, CoilGroove, 1f), "Coil_Albedo", false, TextureWrapMode.Repeat);
            Texture2D coilNormal = SaveTexture(ProceduralTextures.NormalFromHeight(coil, SoftWidth, SoftHeight, CoilNormal), "Coil_Normal", true, TextureWrapMode.Repeat);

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
    }
}
