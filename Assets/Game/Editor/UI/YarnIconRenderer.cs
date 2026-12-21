using ThreadPuzzle.Gameplay;
using System;
using System.IO;
using ThreadPuzzle.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ThreadPuzzle.EditorTools.UI
{
    /// <summary>
    /// Photographs the game's own spool / cube prefabs on a transparent background for the UI (power-up icon, fail popup,
    /// NEW FEATURE pictures). Writes Tools/ui_source/render_*.png; Tools/yarn_ui.py turns them into the final sprites.
    /// Nothing is saved in the scene. Edit mode only.
    /// </summary>
    public static partial class YarnIconRenderer
    {
        private const string OutputFolder = "Tools/ui_source";
        private const string SpoolPath = "Assets/Game/Prefabs/Spool.prefab";
        private const string CubePath = "Assets/Game/Prefabs/YarnCube.prefab";
        private const string KeyPath = "Assets/Game/Prefabs/KeyFlyer.prefab";
        private const string BasketPath = "Assets/Game/Prefabs/YarnBasket.prefab";
        private const string PalettePath = "Assets/Game/Data/YarnPalette.asset";
        private const int PictureWidth = 1120;
        private const int PictureHeight = 700;
        private const int IconSize = 512;
        private const int Samples = 8;
        private const float SpoolPitch = -28f;
        private static readonly Vector3 Stage = new(500f, 500f, 500f);
        private static readonly string[] CornerSpools = { "Pink", "Yellow", "Blue" }; // full spools on the popup corners (yarn_ui.py)

        private static YarnPalette _palette;
        private static Transform _root;
        private static Material _gold;

        [MenuItem("Thread Puzzle/UI/Render Yarn Icons")]
        public static void RenderAll()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[YarnIconRenderer] Stop Play mode first.");
                return;
            }

            _palette = AssetDatabase.LoadAssetAtPath<YarnPalette>(PalettePath);
            _gold = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/Art/Materials/Feature_Gold.mat"));
            _gold.SetFloat("_Metallic", 0f);
            _gold.SetFloat("_Smoothness", 0.7f);
            _gold.SetColor("_BaseColor", new Color(1f, 0.74f, 0.12f));
            Picture("render_slot", IconSize, IconSize, 0.40f, () => Spool("Orange", Vector3.zero, true));
            Picture("render_fail", PictureWidth, PictureHeight, 0.46f, () =>
            {
                Spool("Pink", new Vector3(-0.49f, 0.04f, 0.2f), true);
                Spool("Yellow", Vector3.zero, true);
                Spool("Blue", new Vector3(0.49f, 0.04f, 0.2f), true);
            });
            foreach (string color in CornerSpools)
            {
                Picture("render_spool_" + color.ToLowerInvariant(), IconSize, IconSize, 0.40f, () => Spool(color, Vector3.zero, true));
            }

            Picture("render_mystery", PictureWidth, PictureHeight, 0.40f, () => Cover(Spool("Red", Vector3.zero, false)));
            Picture("render_frozen", PictureWidth, PictureHeight, 0.40f, () =>
            {
                GameObject frozen = Spool("Orange", Vector3.zero, false);
                frozen.transform.Find("Visual").gameObject.SetActive(false); // the ice hides the whole spool
                Show(frozen, "Blockers/Ice");
            });
            Picture("render_linked", PictureWidth, PictureHeight, 0.5f, () =>
            {
                GameObject left = Spool("Pink", new Vector3(-0.46f, -0.05f, 0f), false);
                GameObject right = Spool("Blue", new Vector3(0.46f, -0.05f, 0f), false);
                left.transform.Find("LinkRope").gameObject.SetActive(true);
                Show(left, "LinkWrap");
                Show(right, "LinkWrap");
                left.GetComponent<Spool>().ShowLink(right.GetComponent<Spool>());
            });
            Picture("render_key", PictureWidth, PictureHeight, 0.46f, () =>
            {
                Show(Spool("Yellow", new Vector3(-0.42f, -0.06f, 0f), false), "Key");
                Show(Spool("Green", new Vector3(0.42f, -0.06f, 0f), false), "Blockers/Lock");
            });
            Picture("render_rush", PictureWidth, PictureHeight, 0.56f, () =>
            {
                GameObject rush = Spool("Pink", new Vector3(-0.06f, -0.2f, 0f), false); // low: the bomb and its fuse stand above the spool
                rush.GetComponent<Spool>().SetExtras(5, false);
            });
            Picture("render_basket", PictureWidth, PictureHeight, 0.5f, () =>
            {
                Spool("Blue", new Vector3(-0.42f, -0.02f, 0f), false);
                GameObject basket = Add(BasketPath, new Vector3(0.4f, 0.06f, 0f), Quaternion.Euler(SpoolPitch, 0f, 0f));
                YarnBasket view = basket.GetComponent<YarnBasket>();
                string[] inside = { "Pink", "Yellow", "Green" }; // the spools that wait inside: one ball of yarn each
                for (int i = 0; i < view.BallCount; i++)
                {
                    view.SetYarn(i, i < inside.Length ? _palette.GetWoundMaterial(ColorIndex(inside[i])) : null);
                }

                TMPro.TMP_Text count = basket.GetComponentInChildren<TMPro.TMP_Text>(true);
                count.text = inside.Length.ToString();
                count.ForceMeshUpdate();
            });
            Picture("render_duo", PictureWidth, PictureHeight, 0.40f, () => Duo(Spool("Pink", Vector3.zero, true), "Pink", "Blue"));

            Object.DestroyImmediate(_gold);
            Debug.Log("[YarnIconRenderer] Icons rendered to " + OutputFolder + " - now run Tools/yarn_ui.py.");
        }

        private static void Picture(string name, int width, int height, float halfHeight, Action build)
        {
            _root = new GameObject("YarnIconStage") { hideFlags = HideFlags.HideAndDontSave }.transform;
            _root.position = Stage;
            RenderTexture target = null;
            Texture2D image = null;
            try
            {
                build();
                GameObject eye = new("Eye");
                eye.transform.SetParent(_root, false);
                Gild(_root);
                eye.transform.localPosition = new Vector3(0f, 0f, -5f);
                Camera camera = eye.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = halfHeight;
                camera.nearClipPlane = 0.1f;
                camera.farClipPlane = 20f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
                target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = Samples };
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image = new Texture2D(width, height, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                RenderTexture.active = null;
                camera.targetTexture = null;
                File.WriteAllBytes($"{OutputFolder}/{name}.png", image.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(_root.gameObject);
                foreach (Mesh band in _bands)
                {
                    Object.DestroyImmediate(band);
                }

                _bands.Clear();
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

        private static int ColorIndex(string color)
        {
            for (int i = 0; i < _palette.Count; i++)
            {
                if (_palette.GetName(i) == color)
                {
                    return i;
                }
            }

            return 0;
        }

        private static Material Wool(string color) => _palette.GetMaterial(ColorIndex(color));

        private static GameObject Add(string path, Vector3 position, Quaternion rotation)
        {
            GameObject go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), _root);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.SetActive(true);
            return go;
        }

        private static GameObject Spool(string color, Vector3 position, bool wound)
        {
            GameObject spool = Add(SpoolPath, position, Quaternion.Euler(SpoolPitch, 0f, 0f));
            int index = ColorIndex(color);
            foreach (Transform part in spool.transform)
            {
                bool body = part.name == "Visual";
                part.gameObject.SetActive(body);
            }

            foreach (MeshRenderer renderer in spool.transform.Find("Visual").GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name == "Coils")
                {
                    renderer.enabled = wound;
                    renderer.sharedMaterial = _palette.GetWoundMaterial(index);
                }
                else if (renderer.name == "Body")
                {
                    renderer.sharedMaterial = _palette.GetPlasticMaterial(index);
                }
            }

            return spool;
        }

        private static void Show(GameObject spool, string path)
        {
            Transform part = Find(spool.transform, path);
            if (part == null)
            {
                Debug.LogWarning($"[YarnIconRenderer] {path} not found on the spool prefab.");
                return;
            }

            for (Transform t = part; t != spool.transform; t = t.parent)
            {
                if (!t.gameObject.activeSelf)
                {
                    t.gameObject.SetActive(true);
                    foreach (Transform sibling in t.parent)
                    {
                        if (sibling != t && t.parent != spool.transform)
                        {
                            sibling.gameObject.SetActive(false);
                        }
                    }
                }
            }

            foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>(true))
            {
                renderer.gameObject.SetActive(true);
                renderer.enabled = true;
            }
        }

        /// <summary>Double colour spool: the split bobbin (left = first colour, right = second) wound in two bands, first colour on top.</summary>
        private static void Duo(GameObject spool, string first, string second)
        {
            Transform visual = spool.transform.Find("Visual");
            MeshRenderer body = visual.Find("Body").GetComponent<MeshRenderer>();
            body.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Art/Generated/BobbinSplit.asset");
            body.sharedMaterials = new[] { _palette.GetPlasticMaterial(ColorIndex(first)), _palette.GetPlasticMaterial(ColorIndex(second)) };
            MeshFilter upper = visual.Find("Coils").GetComponent<MeshFilter>();
            Transform lowerPart = visual.Find("CoilsB");
            if (lowerPart == null)
            {
                return;
            }

            MeshFilter lower = lowerPart.GetComponent<MeshFilter>();
            Mesh full = upper.sharedMesh;
            int indices = (int)full.GetIndexCount(0);
            int split = indices / 2 / Quad * Quad;
            upper.sharedMesh = Band(full, 0, split);
            lower.sharedMesh = Band(full, split, indices - split);
            MeshRenderer lowerRenderer = lower.GetComponent<MeshRenderer>();
            lowerRenderer.sharedMaterial = _palette.GetWoundMaterial(ColorIndex(second));
            lowerRenderer.enabled = true;
        }

        private const int Quad = 6;

        /// <summary>A copy of the yarn spiral that draws only part of the strand (destroyed with the stage).</summary>
        private static Mesh Band(Mesh full, int start, int count)
        {
            Mesh band = Object.Instantiate(full);
            band.hideFlags = HideFlags.HideAndDontSave;
            band.SetSubMesh(0, new UnityEngine.Rendering.SubMeshDescriptor(start, count), UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            _bands.Add(band);
            return band;
        }

        private static readonly System.Collections.Generic.List<Mesh> _bands = new();

        /// <summary>The real mystery cloth with its question mark (no glint caught in the photo).</summary>
        private static void Cover(GameObject spool)
        {
            spool.transform.Find("Visual").gameObject.SetActive(false);
            Transform cover = spool.transform.Find("MysteryCover");
            cover.gameObject.SetActive(true);
            MaterialPropertyBlock still = new();
            still.SetFloat("_GlintStrength", 0f);
            cover.Find("Shroud").GetComponent<MeshRenderer>().SetPropertyBlock(still);
        }

        /// <summary>Metallic gold needs a sky to reflect; on the empty stage a bright matte gold photographs better.</summary>
        private static void Gild(Transform part)
        {
            foreach (MeshRenderer renderer in part.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.sharedMaterial != null && renderer.sharedMaterial.name == "Feature_Gold")
                {
                    renderer.sharedMaterial = _gold;
                }
            }
        }

        private static Transform Find(Transform root, string path)
        {
            Transform direct = root.Find(path);
            if (direct != null)
            {
                return direct;
            }

            string leaf = path.Substring(path.LastIndexOf('/') + 1);
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == leaf)
                {
                    return t;
                }
            }

            return null;
        }

        private static void Key(Vector3 position)
        {
            GameObject key = Add(KeyPath, position, Quaternion.Euler(0f, 0f, 35f));
            Bounds bounds = new(key.transform.position, Vector3.zero);
            foreach (Renderer renderer in key.GetComponentsInChildren<Renderer>(true))
            {
                renderer.gameObject.SetActive(true);
                renderer.enabled = true;
                bounds.Encapsulate(renderer.bounds);
            }

            key.transform.localScale *= 0.55f / Mathf.Max(0.01f, bounds.size.x);
        }

        private static void Cube(Material material, int column, int row)
        {
            const float Size = 0.3f;
            GameObject cube = Add(CubePath, Vector3.zero, Quaternion.identity);
            Quaternion turn = Quaternion.Euler(14f, 28f, 0f);
            cube.transform.SetLocalPositionAndRotation(turn * new Vector3((column - 1) * Size, (0.5f - row) * Size, 0f), turn);
            cube.transform.localScale = Vector3.one * Size;
            foreach (Transform child in cube.transform)
            {
                child.gameObject.SetActive(false);
            }

            MeshRenderer renderer = cube.GetComponentInChildren<MeshRenderer>(true);
            renderer.enabled = true;
            renderer.sharedMaterial = material;
        }
    }
}
