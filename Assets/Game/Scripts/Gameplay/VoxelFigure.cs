using System;
using System.Collections.Generic;
using ThreadPuzzle.Core;
using ThreadPuzzle.Levels;
using ThreadPuzzle.Pooling;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Runtime model + view of the voxel figure. A cube is EXPOSED when any of its 6 neighbours is empty or outside
    /// the grid, and PULLABLE only while the camera can really see part of it (line of sight through the grid).
    /// Taking a cube removes it from the model at once and exposes its neighbours.
    /// </summary>
    public sealed partial class VoxelFigure
    {
        private const float Half = 0.5f;
        private const int NoCube = -1;
        private const int NoFaces = 0;
        private const float FaceLift = 0.52f;
        private const float FaceInset = 0.38f;
        private const float SpoolWeight = 0.6f;
        private const int ExtraSteps = 3;

        // Points on an open face (in face units) tested for line of sight: centre + 4 corners.
        private static readonly Vector2[] FaceSamples =
        {
            Vector2.zero, new(FaceInset, FaceInset), new(FaceInset, -FaceInset),
            new(-FaceInset, FaceInset), new(-FaceInset, -FaceInset)
        };

        private static readonly Comparison<Candidate> ByDistance = (a, b) => a.Distance.CompareTo(b.Distance);

        private readonly struct Candidate
        {
            public readonly int ListIndex;
            public readonly float Distance;

            public Candidate(int listIndex, float distance)
            {
                ListIndex = listIndex;
                Distance = distance;
            }
        }

        private static readonly Vector3Int[] Neighbours =
        {
            Vector3Int.right, Vector3Int.left, Vector3Int.up,
            Vector3Int.down, new(0, 0, 1), new(0, 0, -1)
        };

        private readonly ComponentPool<YarnCube> _cubePool;
        private readonly List<YarnCube> _activeCubes = new();
        private readonly List<int>[] _exposedByColor;
        private readonly List<Candidate> _candidates = new();

        private FigureData _data;
        private Transform _pivot;
        private YarnCube[] _cubes = System.Array.Empty<YarnCube>();
        private bool[] _exposed = System.Array.Empty<bool>();
        private float _cubeSize = 1f;
        private Vector3 _centreOffset;

        public int Remaining { get; private set; }

        public VoxelFigure(ComponentPool<YarnCube> cubePool, int colorCount)
        {
            _cubePool = cubePool;
            _exposedByColor = new List<int>[colorCount];
            for (int i = 0; i < colorCount; i++)
            {
                _exposedByColor[i] = new List<int>();
            }
        }

        /// <summary>Spawns every cube of the figure under the pivot, centred on it. spacing = distance between cubes / cube size (1 = just touching).</summary>
        public void Build(FigureData data, Transform pivot, float cubeSize, YarnPalette palette, float spacing)
        {
            Clear();
            _data = data;
            _pivot = pivot;
            int count = data.CellCount;
            if (_cubes.Length != count)
            {
                _cubes = new YarnCube[count];
                _exposed = new bool[count];
            }

            Vector3 size = data.Size;
            Vector3 centreOffset = (size - Vector3.one) * Half;
            _cubeSize = cubeSize * spacing; // the grid step (ToGrid uses it); each cube keeps its own size
            _centreOffset = centreOffset;
            for (int i = 0; i < count; i++)
            {
                _cubes[i] = null;
                _exposed[i] = false;
                int color = data.GetCell(i);
                if (!palette.IsValid(color) || color >= _exposedByColor.Length)
                {
                    continue;
                }

                Vector3 local = ((Vector3)data.ToCoord(i) - centreOffset) * _cubeSize;
                YarnCube cube = _cubePool.Get(pivot);
                cube.Setup(color, i, palette.GetMaterial(color), local, cubeSize);
                cube.SetVisible(false);
                _cubes[i] = cube;
                _activeCubes.Add(cube);
                Remaining++;
            }

            for (int i = 0; i < count; i++)
            {
                if (_cubes[i] != null && HasOpenSide(i))
                {
                    MarkExposed(i);
                }
            }
        }

        /// <summary>
        /// Takes the exposed cube of this colour that the camera can SEE (even a little), nearest to the target, and
        /// removes it from the model. Hidden cubes (far side, or blocked by other cubes) wait until the figure turns
        /// them into view. The cube object stays alive (it unravels) until released.
        /// </summary>
        public bool TryTakeVisible(int color, Vector3 target, Vector3 viewer, Vector3 spool, float minFacingDot, out YarnCube cube)
        {
            cube = null;
            if (color < 0 || color >= _exposedByColor.Length)
            {
                return false;
            }

            List<int> exposed = _exposedByColor[color];
            _candidates.Clear();
            for (int i = 0; i < exposed.Count; i++)
            {
                if (IsFacing(exposed[i], viewer, minFacingDot))
                {
                    _candidates.Add(new Candidate(i, (_cubes[exposed[i]].transform.position - target).sqrMagnitude));
                }
            }

            _candidates.Sort(ByDistance);
            Vector3 eye = ToGrid(viewer);
            for (int k = 0; k < _candidates.Count; k++)
            {
                int listIndex = _candidates[k].ListIndex;
                int cell = exposed[listIndex];
                int faces = VisibleFaces(cell, eye, viewer, minFacingDot);
                if (faces == NoFaces)
                {
                    continue;
                }

                exposed.RemoveAt(listIndex);
                cube = _cubes[cell];
                cube.SetExitSide(FindExitSide(cell, faces, viewer, spool));
                _cubes[cell] = null;
                _exposed[cell] = false;
                Remaining--;
                ExposeNeighbours(cell);
                RevealAround(cell);
                return true;
            }

            return false;
        }

        /// <summary>Nearest exposed cube of a colour to a point, whether or not the player can see it (it is NOT taken).</summary>
        public bool TryFindExposed(int color, Vector3 near, out YarnCube cube)
        {
            cube = null;
            if (color < 0 || color >= _exposedByColor.Length)
            {
                return false;
            }

            List<int> exposed = _exposedByColor[color];
            float best = float.MaxValue;
            for (int i = 0; i < exposed.Count; i++)
            {
                YarnCube candidate = _cubes[exposed[i]];
                float distance = (candidate.transform.position - near).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    cube = candidate;
                }
            }

            return cube != null;
        }

        public bool HasExposed(int color) => color >= 0 && color < _exposedByColor.Length && _exposedByColor[color].Count > 0;

        /// <summary>A pulled cube finished flying: give it back to the pool.</summary>
        public void ReleaseCube(YarnCube cube)
        {
            cube.KillTweens();
            _activeCubes.Remove(cube);
            _cubePool.Release(cube);
        }

        /// <summary>Returns every cube (including ones still flying) to the pool.</summary>
        public void Clear()
        {
            for (int i = _activeCubes.Count - 1; i >= 0; i--)
            {
                YarnCube cube = _activeCubes[i];
                cube.KillTweens();
                _cubePool.Release(cube);
            }

            _activeCubes.Clear();
            for (int i = 0; i < _exposedByColor.Length; i++)
            {
                _exposedByColor[i].Clear();
            }

            System.Array.Clear(_cubes, 0, _cubes.Length);
            System.Array.Clear(_hidden, 0, _hidden.Length);
            Remaining = 0;
            _data = null;
            _pivot = null;
        }

        private void ExposeNeighbours(int cell)
        {
            Vector3Int coord = _data.ToCoord(cell);
            for (int n = 0; n < Neighbours.Length; n++)
            {
                Vector3Int c = coord + Neighbours[n];
                if (!_data.InBounds(c.x, c.y, c.z))
                {
                    continue;
                }

                int index = _data.ToIndex(c.x, c.y, c.z);
                if (_cubes[index] != null && !_exposed[index])
                {
                    MarkExposed(index);
                }
            }
        }

        private void MarkExposed(int cell)
        {
            _exposed[cell] = true;
            YarnCube cube = _cubes[cell];
            cube.SetVisible(true);
            if (!IsHiddenCell(cell))
            {
                _exposedByColor[cube.ColorIndex].Add(cell);
            }
        }

        /// <summary>
        /// The side the thread leaves through (figure-local direction): of the VISIBLE open sides, the one that best
        /// faces the player and the spool, so the thread comes out of the figure where the player sees it.
        /// </summary>
        private Vector3 FindExitSide(int cell, int visibleFaces, Vector3 viewer, Vector3 spool)
        {
            Vector3 position = _cubes[cell].transform.position;
            Vector3 toViewer = (viewer - position).normalized;
            Vector3 toSpool = (spool - position).normalized;
            Quaternion rotation = _pivot.rotation;
            Vector3 best = Vector3.back;
            float bestScore = float.MinValue;
            for (int n = 0; n < Neighbours.Length; n++)
            {
                if ((visibleFaces & (1 << n)) == NoFaces)
                {
                    continue;
                }

                Vector3 world = rotation * (Vector3)Neighbours[n];
                float score = Vector3.Dot(world, toViewer) + (SpoolWeight * Vector3.Dot(world, toSpool));
                if (score > bestScore)
                {
                    bestScore = score;
                    best = Neighbours[n];
                }
            }

            return best;
        }

        /// <summary>
        /// Bit mask of the cube's open sides the camera can see: the side faces the camera and at least one of 5 points
        /// on it has a clear line to the camera (no other cube in the way).
        /// </summary>
        private int VisibleFaces(int cell, Vector3 eye, Vector3 viewer, float minFacingDot)
        {
            Vector3 toViewer = (viewer - _cubes[cell].transform.position).normalized;
            Quaternion rotation = _pivot.rotation;
            Vector3Int coord = _data.ToCoord(cell);
            int mask = NoFaces;
            for (int n = 0; n < Neighbours.Length; n++)
            {
                Vector3Int normal = Neighbours[n];
                Vector3Int c = coord + normal;
                bool open = !_data.InBounds(c.x, c.y, c.z) || _cubes[_data.ToIndex(c.x, c.y, c.z)] == null;
                if (!open || Vector3.Dot(rotation * (Vector3)normal, toViewer) < minFacingDot)
                {
                    continue;
                }

                if (IsFaceSeen(coord, normal, eye))
                {
                    mask |= 1 << n;
                }
            }

            return mask;
        }

        private bool IsFaceSeen(Vector3Int coord, Vector3Int normal, Vector3 eye)
        {
            Vector3 u = normal.x != 0 ? Vector3.up : Vector3.right;
            Vector3 v = normal.z != 0 ? Vector3.up : Vector3.forward;
            Vector3 centre = (Vector3)coord + ((Vector3)normal * FaceLift);
            for (int i = 0; i < FaceSamples.Length; i++)
            {
                Vector3 point = centre + (u * FaceSamples[i].x) + (v * FaceSamples[i].y);
                if (IsSightClear(point, eye))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Grid walk (3D DDA) from a point to the eye: false if any remaining cube is in the way.</summary>
        private bool IsSightClear(Vector3 from, Vector3 to)
        {
            Vector3 start = from + (Vector3.one * Half);
            Vector3 dir = to - from;
            int x = Mathf.FloorToInt(start.x);
            int y = Mathf.FloorToInt(start.y);
            int z = Mathf.FloorToInt(start.z);
            int stepX = dir.x > 0f ? 1 : -1;
            int stepY = dir.y > 0f ? 1 : -1;
            int stepZ = dir.z > 0f ? 1 : -1;
            float deltaX = Mathf.Abs(dir.x) > Mathf.Epsilon ? 1f / Mathf.Abs(dir.x) : float.MaxValue;
            float deltaY = Mathf.Abs(dir.y) > Mathf.Epsilon ? 1f / Mathf.Abs(dir.y) : float.MaxValue;
            float deltaZ = Mathf.Abs(dir.z) > Mathf.Epsilon ? 1f / Mathf.Abs(dir.z) : float.MaxValue;
            float maxX = FirstCrossing(start.x, x, stepX, deltaX);
            float maxY = FirstCrossing(start.y, y, stepY, deltaY);
            float maxZ = FirstCrossing(start.z, z, stepZ, deltaZ);
            Vector3Int size = _data.Size;
            int steps = size.x + size.y + size.z + ExtraSteps;

            for (int s = 0; s < steps; s++)
            {
                if (!_data.InBounds(x, y, z))
                {
                    return true;
                }

                if (_cubes[_data.ToIndex(x, y, z)] != null)
                {
                    return false;
                }

                if (maxX < maxY && maxX < maxZ)
                {
                    if (maxX > 1f)
                    {
                        return true;
                    }

                    x += stepX;
                    maxX += deltaX;
                }
                else if (maxY < maxZ)
                {
                    if (maxY > 1f)
                    {
                        return true;
                    }

                    y += stepY;
                    maxY += deltaY;
                }
                else
                {
                    if (maxZ > 1f)
                    {
                        return true;
                    }

                    z += stepZ;
                    maxZ += deltaZ;
                }
            }

            return true;
        }

        private static float FirstCrossing(float start, int cell, int step, float delta)
        {
            if (delta >= float.MaxValue)
            {
                return float.MaxValue;
            }

            float distance = step > 0 ? cell + 1 - start : start - cell;
            return distance * delta;
        }

        /// <summary>World point to grid space (cube centres sit on whole numbers).</summary>
        private Vector3 ToGrid(Vector3 world) => (_pivot.InverseTransformPoint(world) / _cubeSize) + _centreOffset;

        /// <summary>Cheap pre-check: one of the cube's open sides points toward the viewer.</summary>
        private bool IsFacing(int cell, Vector3 viewer, float minFacingDot)
        {
            Vector3 position = _cubes[cell].transform.position;
            Vector3 toViewer = (viewer - position).normalized;
            Quaternion rotation = _pivot.rotation;
            Vector3Int coord = _data.ToCoord(cell);
            for (int n = 0; n < Neighbours.Length; n++)
            {
                Vector3Int c = coord + Neighbours[n];
                bool open = !_data.InBounds(c.x, c.y, c.z) || _cubes[_data.ToIndex(c.x, c.y, c.z)] == null;
                if (open && Vector3.Dot(rotation * (Vector3)Neighbours[n], toViewer) >= minFacingDot)
                {
                    return true;
                }
            }

            return false;
        }

        private bool HasOpenSide(int cell)
        {
            Vector3Int coord = _data.ToCoord(cell);
            for (int n = 0; n < Neighbours.Length; n++)
            {
                Vector3Int c = coord + Neighbours[n];
                if (!_data.InBounds(c.x, c.y, c.z) || _cubes[_data.ToIndex(c.x, c.y, c.z)] == null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
