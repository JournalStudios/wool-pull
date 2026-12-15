using ThreadPuzzle.Core;
using ThreadPuzzle.Levels;
using UnityEditor;
using UnityEngine;

namespace ThreadPuzzle.EditorTools
{
    /// <summary>
    /// Paints a FigureData one slice at a time. Left mouse = paint, right mouse = erase.
    /// Also creates new figures and new level prefabs (from the template, never overwriting).
    /// </summary>
    public sealed class FigurePainterWindow : EditorWindow
    {
        private enum SliceAxis
        {
            Front,
            Top,
            Side
        }

        private const string FiguresFolder = "Assets/Game/Levels/Figures";
        private const string LevelsFolder = "Assets/Game/Resources/Levels";
        private const string TemplatePath = "Assets/Game/Prefabs/Level_Template.prefab";
        private const int EraseColor = FigureData.Empty;
        private const int LeftButton = 0;
        private const int RightButton = 1;
        private const float MinCellPixels = 10f;
        private const float MaxCellPixels = 48f;
        private const float GridLine = 1f;
        private const float OnionAlpha = 0.25f;
        private const float SwatchHeight = 24f;

        private static readonly Color EmptyColor = new(0.18f, 0.18f, 0.18f);

        private FigureData _figure;
        private YarnPalette _palette;
        private SliceAxis _axis = SliceAxis.Front;
        private int _layer;
        private int _brushColor;
        private bool _mirrorX;
        private bool _showOnion = true;
        private float _cellPixels = 24f;
        private Vector3Int _pendingSize;
        private Vector2 _scroll;

        [MenuItem("Thread Puzzle/Figure Painter")]
        private static void Open() => GetWindow<FigurePainterWindow>("Figure Painter");

        private void OnEnable()
        {
            _palette = EditorAssetFinder.Find<YarnPalette>();
            if (Selection.activeObject is FigureData selected)
            {
                SetFigure(selected);
            }
        }

        private void OnSelectionChange()
        {
            if (Selection.activeObject is FigureData selected && selected != _figure)
            {
                SetFigure(selected);
                Repaint();
            }
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawAssets();
            if (_figure != null && _palette != null)
            {
                _figure.EditorEnsureCells();
                DrawSize();
                DrawPalette();
                DrawSliceControls();
                DrawGrid();
                DrawCounts();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawAssets()
        {
            EditorGUILayout.LabelField("Assets", EditorStyles.boldLabel);
            FigureData picked = (FigureData)EditorGUILayout.ObjectField("Figure", _figure, typeof(FigureData), false);
            if (picked != _figure)
            {
                SetFigure(picked);
            }

            _palette = (YarnPalette)EditorGUILayout.ObjectField("Palette", _palette, typeof(YarnPalette), false);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("New Figure"))
            {
                CreateFigure();
            }

            GUI.enabled = _figure != null;
            if (GUILayout.Button(new GUIContent("New Level From Figure", "Copies Level_Template into Resources/Levels as the next Level_N. Never overwrites.")))
            {
                CreateLevelPrefab();
            }

            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSize()
        {
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            _pendingSize = EditorGUILayout.Vector3IntField("Grid Size", _pendingSize);
            if (GUILayout.Button("Apply", GUILayout.Width(60f)) && _pendingSize != _figure.Size)
            {
                Undo.RecordObject(_figure, "Resize Figure");
                _figure.Resize(_pendingSize);
                _pendingSize = _figure.Size;
                EditorUtility.SetDirty(_figure);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawPalette()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Brush  (Left = paint, Right = erase)", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            for (int i = 0; i < _palette.Count; i++)
            {
                Rect rect = GUILayoutUtility.GetRect(SwatchHeight, SwatchHeight, GUILayout.Width(SwatchHeight * 2f));
                EditorGUI.DrawRect(rect, _palette.GetColor(i));
                if (i == _brushColor)
                {
                    DrawOutline(rect, Color.white);
                }

                if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
                {
                    _brushColor = i;
                    Event.current.Use();
                }
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.LabelField("Selected", _palette.GetName(_brushColor));
        }

        private void DrawSliceControls()
        {
            EditorGUILayout.Space();
            _axis = (SliceAxis)EditorGUILayout.EnumPopup(new GUIContent("View", "Front = slices along Z, Top = along Y, Side = along X."), _axis);
            int layers = LayerCount();
            _layer = EditorGUILayout.IntSlider("Layer", Mathf.Clamp(_layer, 0, layers - 1), 0, layers - 1);
            _cellPixels = EditorGUILayout.Slider("Zoom", _cellPixels, MinCellPixels, MaxCellPixels);
            _mirrorX = EditorGUILayout.Toggle(new GUIContent("Mirror X", "Paint the mirrored cell on the X axis too."), _mirrorX);
            _showOnion = EditorGUILayout.Toggle(new GUIContent("Onion Skin", "Show the previous layer faintly in empty cells."), _showOnion);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Fill Layer"))
            {
                FillLayer(_brushColor);
            }

            if (GUILayout.Button("Clear Layer"))
            {
                FillLayer(EraseColor);
            }

            GUI.enabled = _layer > 0;
            if (GUILayout.Button("Copy Previous Layer"))
            {
                CopyPreviousLayer();
            }

            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawGrid()
        {
            GetPlaneSize(out int width, out int height);
            Rect area = GUILayoutUtility.GetRect(width * _cellPixels, height * _cellPixels,
                GUILayout.Width(width * _cellPixels), GUILayout.Height(height * _cellPixels));

            for (int v = 0; v < height; v++)
            {
                for (int u = 0; u < width; u++)
                {
                    Rect cell = new(area.x + (u * _cellPixels), area.y + ((height - 1 - v) * _cellPixels),
                        _cellPixels - GridLine, _cellPixels - GridLine);
                    EditorGUI.DrawRect(cell, GetCellDrawColor(u, v));
                }
            }

            HandleGridMouse(area, width, height);
        }

        private Color GetCellDrawColor(int u, int v)
        {
            Vector3Int c = ToCoord(u, v, _layer);
            int color = _figure.GetCell(c.x, c.y, c.z);
            if (color != FigureData.Empty)
            {
                return _palette.GetColor(color);
            }

            if (_showOnion && _layer > 0)
            {
                Vector3Int p = ToCoord(u, v, _layer - 1);
                int below = _figure.GetCell(p.x, p.y, p.z);
                if (below != FigureData.Empty)
                {
                    return Color.Lerp(EmptyColor, _palette.GetColor(below), OnionAlpha);
                }
            }

            return EmptyColor;
        }

        private void HandleGridMouse(Rect area, int width, int height)
        {
            Event e = Event.current;
            bool paintEvent = e.type == EventType.MouseDown || e.type == EventType.MouseDrag;
            if (!paintEvent || !area.Contains(e.mousePosition) || (e.button != LeftButton && e.button != RightButton))
            {
                return;
            }

            int u = Mathf.FloorToInt((e.mousePosition.x - area.x) / _cellPixels);
            int v = height - 1 - Mathf.FloorToInt((e.mousePosition.y - area.y) / _cellPixels);
            if (u < 0 || v < 0 || u >= width || v >= height)
            {
                return;
            }

            int color = e.button == LeftButton ? _brushColor : EraseColor;
            Undo.RecordObject(_figure, "Paint Figure");
            PaintCell(u, v, color);
            EditorUtility.SetDirty(_figure);
            e.Use();
            Repaint();
        }

        private void PaintCell(int u, int v, int color)
        {
            Vector3Int c = ToCoord(u, v, _layer);
            _figure.EditorSetCell(c.x, c.y, c.z, color);
            if (_mirrorX)
            {
                _figure.EditorSetCell(_figure.Size.x - 1 - c.x, c.y, c.z, color);
            }
        }

        private void DrawCounts()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Cube Counts", EditorStyles.boldLabel);
            int[] counts = new int[_palette.Count];
            int total = _figure.CountColors(counts);
            for (int i = 0; i < counts.Length; i++)
            {
                if (counts[i] > 0)
                {
                    EditorGUILayout.LabelField(_palette.GetName(i), counts[i].ToString());
                }
            }

            EditorGUILayout.LabelField("Total", total.ToString());
        }

        private void FillLayer(int color)
        {
            Undo.RecordObject(_figure, "Fill Layer");
            GetPlaneSize(out int width, out int height);
            for (int v = 0; v < height; v++)
            {
                for (int u = 0; u < width; u++)
                {
                    Vector3Int c = ToCoord(u, v, _layer);
                    _figure.EditorSetCell(c.x, c.y, c.z, color);
                }
            }

            EditorUtility.SetDirty(_figure);
        }

        private void CopyPreviousLayer()
        {
            Undo.RecordObject(_figure, "Copy Layer");
            GetPlaneSize(out int width, out int height);
            for (int v = 0; v < height; v++)
            {
                for (int u = 0; u < width; u++)
                {
                    Vector3Int from = ToCoord(u, v, _layer - 1);
                    Vector3Int to = ToCoord(u, v, _layer);
                    _figure.EditorSetCell(to.x, to.y, to.z, _figure.GetCell(from.x, from.y, from.z));
                }
            }

            EditorUtility.SetDirty(_figure);
        }

        private void GetPlaneSize(out int width, out int height)
        {
            Vector3Int s = _figure.Size;
            width = _axis == SliceAxis.Side ? s.z : s.x;
            height = _axis == SliceAxis.Top ? s.z : s.y;
        }

        private int LayerCount()
        {
            Vector3Int s = _figure.Size;
            return _axis switch
            {
                SliceAxis.Top => s.y,
                SliceAxis.Side => s.x,
                _ => s.z
            };
        }

        /// <summary>Grid (u right, v up) + layer to figure coord. Front layer 0 = closest to camera.</summary>
        private Vector3Int ToCoord(int u, int v, int layer) => _axis switch
        {
            SliceAxis.Top => new Vector3Int(u, layer, v),
            SliceAxis.Side => new Vector3Int(layer, v, u),
            _ => new Vector3Int(u, v, layer)
        };

        private void SetFigure(FigureData figure)
        {
            _figure = figure;
            _layer = 0;
            if (figure != null)
            {
                _pendingSize = figure.Size;
            }
        }

        private void CreateFigure()
        {
            EnsureFolder(FiguresFolder);
            string path = AssetDatabase.GenerateUniqueAssetPath($"{FiguresFolder}/Figure.asset");
            FigureData figure = CreateInstance<FigureData>();
            figure.EditorEnsureCells();
            AssetDatabase.CreateAsset(figure, path);
            AssetDatabase.SaveAssets();
            SetFigure(figure);
            Selection.activeObject = figure;
        }

        private void CreateLevelPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePath) == null)
            {
                EditorUtility.DisplayDialog("No template", $"Missing {TemplatePath}.", "OK");
                return;
            }

            EnsureFolder(LevelsFolder);
            int number = 1;
            while (AssetDatabase.LoadAssetAtPath<GameObject>($"{LevelsFolder}/Level_{number}.prefab") != null)
            {
                number++;
            }

            string path = $"{LevelsFolder}/Level_{number}.prefab";
            AssetDatabase.CopyAsset(TemplatePath, path);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root.TryGetComponent(out LevelHandler handler))
            {
                handler.EditorSetFigure(_figure);
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            EditorUtility.DisplayDialog("Level created", $"{path}\nNow press 'Generate Spool Columns' on its LevelHandler.", "OK");
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = System.IO.Path.GetDirectoryName(folder)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }

        private static void DrawOutline(Rect rect, Color color)
        {
            const float Thickness = 2f;
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, Thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - Thickness, rect.width, Thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, Thickness, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - Thickness, rect.y, Thickness, rect.height), color);
        }
    }
}
