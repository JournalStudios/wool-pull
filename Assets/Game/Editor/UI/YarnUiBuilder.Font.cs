using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ThreadPuzzle.EditorTools.UI
{
    /// <summary>
    /// Crisp UI text: a Lilita One font asset with a wide distance-field border (room for a thick smooth outline) and
    /// 16x sampled edges. Static, so playing never changes the file; missing letters fall back to "LilitaOne SDF".
    /// Spool number badges keep their own font asset.
    /// </summary>
    public static partial class YarnUiBuilder
    {
        private const string SourceFontPath = "Assets/Game/Art/Fonts/LilitaOne-Regular.ttf";
        private const string OldFontPath = "Assets/Game/Art/Fonts/LilitaOne SDF.asset";
        private const string FontPath = "Assets/Game/Art/Fonts/LilitaOne UI SDF.asset";
        private const string PlumPath = "Assets/Game/Art/Fonts/LilitaOne Outline Plum.mat";
        private const string ScreenFolder = "Assets/Game/Prefabs/UI";
        private const int PointSize = 76;
        private const int Padding = 15;
        private const int AtlasSize = 1024;
        private const char FirstCharacter = ' ';
        private const char LastCharacter = '~';

        // Outline grows mostly outwards (small dilate), so the letters keep their shape and the holes in "e" / "a" stay open.
        private const float OutlineWidth = 0.26f;
        private const float FaceDilate = 0.05f;
        private const float EdgeSoftness = 0.02f;
        private static readonly Color Plum = new(0.137f, 0.031f, 0.094f);

        [MenuItem("Thread Puzzle/UI/Sharpen UI Text (screen prefabs)")]
        private static void SharpenFromMenu() => Debug.Log("[YarnUiBuilder] " + SharpenText());

        /// <summary>Moves every screen text to the crisp font. Sizes, colours and positions stay.</summary>
        public static string SharpenText()
        {
            TMP_FontAsset font = UiFont();
            Material outline = PlumOutline(font);
            TMP_FontAsset old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OldFontPath);
            if (font == null || outline == null)
            {
                return "font could not be built";
            }

            // Screens are prefabs (one per canvas): change the prefab files, never the scene.
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ScreenFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject screen = PrefabUtility.LoadPrefabContents(path);
                int here = Sharpen(screen, font, outline, old);
                if (here > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(screen, path);
                }

                PrefabUtility.UnloadPrefabContents(screen);
                changed += here;
            }

            AssetDatabase.SaveAssets();
            return $"{changed} texts use the crisp font";
        }

        private static int Sharpen(GameObject screen, TMP_FontAsset font, Material outline, TMP_FontAsset old)
        {
            int changed = 0;
            foreach (TextMeshProUGUI text in screen.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                bool outlined = text.fontSharedMaterial != null && text.fontSharedMaterial.name == outline.name;
                if (text.font != old || (!outlined && text.fontSharedMaterial != old.material))
                {
                    continue;
                }

                text.font = font;
                text.fontSharedMaterial = outlined ? outline : font.material;
                changed++;
            }

            return changed;
        }

        private static TMP_FontAsset UiFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            Font source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (font != null || source == null)
            {
                return font;
            }

            font = TMP_FontAsset.CreateFontAsset(source, PointSize, Padding, GlyphRenderMode.SDF16, AtlasSize, AtlasSize, AtlasPopulationMode.Dynamic, false);
            StringBuilder letters = new();
            for (char c = FirstCharacter; c <= LastCharacter; c++)
            {
                letters.Append(c);
            }

            if (!font.TryAddCharacters(letters.ToString(), out string missing) && !string.IsNullOrEmpty(missing))
            {
                Debug.LogWarning("[YarnUiBuilder] Letters that did not fit / exist: " + missing);
            }

            font.atlasPopulationMode = AtlasPopulationMode.Static;
            TMP_FontAsset old = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OldFontPath);
            if (old != null)
            {
                font.fallbackFontAssetTable = new List<TMP_FontAsset> { old };
            }

            AssetDatabase.CreateAsset(font, FontPath);
            font.atlasTexture.name = font.name + " Atlas";
            font.material.name = font.name + " Material";
            AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
            AssetDatabase.AddObjectToAsset(font.material, font);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        /// <summary>White text with a dark plum outline, same as the words drawn on the ribbons.</summary>
        private static Material PlumOutline(TMP_FontAsset font)
        {
            if (font == null)
            {
                return null;
            }

            Material plum = AssetDatabase.LoadAssetAtPath<Material>(PlumPath);
            if (plum == null)
            {
                plum = new Material(font.material);
                AssetDatabase.CreateAsset(plum, PlumPath);
            }

            plum.shader = font.material.shader;
            plum.CopyPropertiesFromMaterial(font.material);
            plum.EnableKeyword("OUTLINE_ON");
            plum.EnableKeyword("UNDERLAY_ON");
            plum.SetColor("_OutlineColor", Plum);
            plum.SetFloat("_OutlineWidth", OutlineWidth);
            plum.SetFloat("_FaceDilate", FaceDilate);
            plum.SetFloat("_OutlineSoftness", EdgeSoftness);
            plum.SetColor("_UnderlayColor", Plum);
            plum.SetFloat("_UnderlayOffsetX", 0f);
            plum.SetFloat("_UnderlayOffsetY", -0.35f);
            plum.SetFloat("_UnderlayDilate", 0.2f);
            plum.SetFloat("_UnderlaySoftness", 0.04f);
            EditorUtility.SetDirty(plum);
            return plum;
        }
    }
}
