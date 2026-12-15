using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools.Art
{
    /// <summary>
    /// Background gradient: generated large enough for a phone screen, dithered, and imported WITHOUT compression or
    /// mipmaps - block compression (ETC / ASTC) breaks a slow gradient into visible 4x4 squares and stripes.
    /// </summary>
    public static partial class ArtGenerator
    {
        private const int BackgroundSize = 512;
        private const string BackgroundName = "Background";

        [MenuItem("Thread Puzzle/Art/Rebuild Background (no banding)")]
        public static void BuildBackground()
        {
            EnsureFolder(TextureFolder);
            Texture2D background = SaveTexture(ProceduralTextures.Background(BackgroundSize,
                new Color(0.29f, 0.29f, 0.40f), new Color(0.19f, 0.19f, 0.28f),
                new Color(0.34f, 0.34f, 0.46f, 0.5f), new Vector2(0.5f, 0.7f), 0.6f), BackgroundName, false, TextureWrapMode.Clamp);
            MakeSmoothGradient(background);

            Material bg = LoadOrCreate(BackgroundName, UnlitShader);
            bg.SetTexture(BaseMap, background);
            bg.SetColor(BaseColor, Color.white);
            EditorUtility.SetDirty(bg);
            AssetDatabase.SaveAssets();
        }

        /// <summary>No compression on any platform, no mipmaps, smooth filtering: the gradient stays clean on phones.</summary>
        private static void MakeSmoothGradient(Texture2D texture)
        {
            string path = AssetDatabase.GetAssetPath(texture);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            string[] platforms = { "Android", "iPhone", "Standalone" };
            for (int i = 0; i < platforms.Length; i++)
            {
                TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(platforms[i]);
                settings.overridden = false;
                importer.SetPlatformTextureSettings(settings);
            }

            importer.SaveAndReimport();
        }
    }
}
