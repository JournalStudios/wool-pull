using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThreadPuzzle.Gameplay
{
    /// <summary>
    /// Figure features: KEY cubes (pulling one out opens a locked spool) and HIDDEN cubes (grey, colour unknown and
    /// not pullable until a cube next to them is pulled out).
    /// </summary>
    public sealed partial class VoxelFigure
    {
        private bool[] _hidden = Array.Empty<bool>();

        /// <summary>A hidden cube just showed its real colour.</summary>
        public event Action<YarnCube> CubeRevealed;

        /// <summary>Marks key and hidden cubes (grid cells from the level). Call right after Build.</summary>
        public void ApplyFeatures(List<Vector3Int> keyCells, List<Vector3Int> hiddenCells, Material hiddenMaterial)
        {
            if (_hidden.Length != _cubes.Length)
            {
                _hidden = new bool[_cubes.Length];
            }

            Array.Clear(_hidden, 0, _hidden.Length);
            for (int i = 0; keyCells != null && i < keyCells.Count; i++)
            {
                YarnCube cube = CubeAt(keyCells[i], out _);
                if (cube != null)
                {
                    cube.SetKey(true);
                }
            }

            for (int i = 0; hiddenCells != null && hiddenMaterial != null && i < hiddenCells.Count; i++)
            {
                YarnCube cube = CubeAt(hiddenCells[i], out int cell);
                if (cube == null || _hidden[cell])
                {
                    continue;
                }

                _hidden[cell] = true;
                cube.SetHidden(hiddenMaterial);
                if (_exposed[cell])
                {
                    _exposedByColor[cube.ColorIndex].Remove(cell);
                }
            }
        }

        /// <summary>First cube still showing a key, or null (tutorial pointer target).</summary>
        public YarnCube FindKeyCube()
        {
            for (int i = 0; i < _cubes.Length; i++)
            {
                if (_cubes[i] != null && _cubes[i].HasKey)
                {
                    return _cubes[i];
                }
            }

            return null;
        }

        /// <summary>First hidden cube the player can see from outside, or null (tutorial pointer target).</summary>
        public YarnCube FindHiddenCube()
        {
            for (int i = 0; i < _cubes.Length && i < _hidden.Length; i++)
            {
                if (_hidden[i] && _exposed[i])
                {
                    return _cubes[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Takes the exposed cube of this colour nearest to a point WITHOUT the line-of-sight test (safety net when no
        /// exposed cube can be seen). The thread leaves through its open side that best faces the viewer / spool.
        /// </summary>
        public bool TryTakeExposed(int color, Vector3 near, Vector3 viewer, Vector3 spool, out YarnCube cube)
        {
            cube = null;
            if (color < 0 || color >= _exposedByColor.Length || _exposedByColor[color].Count == 0)
            {
                return false;
            }

            List<int> exposed = _exposedByColor[color];
            int best = 0;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < exposed.Count; i++)
            {
                float distance = (_cubes[exposed[i]].transform.position - near).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            int cell = exposed[best];
            exposed.RemoveAt(best);
            cube = _cubes[cell];
            cube.SetExitSide(FindExitSide(cell, OpenFaces(cell), viewer, spool));
            _cubes[cell] = null;
            _exposed[cell] = false;
            Remaining--;
            ExposeNeighbours(cell);
            RevealAround(cell);
            return true;
        }

        private int OpenFaces(int cell)
        {
            Vector3Int coord = _data.ToCoord(cell);
            int mask = 0;
            for (int n = 0; n < Neighbours.Length; n++)
            {
                Vector3Int c = coord + Neighbours[n];
                if (!_data.InBounds(c.x, c.y, c.z) || _cubes[_data.ToIndex(c.x, c.y, c.z)] == null)
                {
                    mask |= 1 << n;
                }
            }

            return mask;
        }

        private bool IsHiddenCell(int cell) => cell < _hidden.Length && _hidden[cell];

        /// <summary>A cube was pulled out of this cell: hidden cubes next to it show their colour (and become pullable if exposed).</summary>
        private void RevealAround(int cell)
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
                if (!IsHiddenCell(index) || _cubes[index] == null)
                {
                    continue;
                }

                _hidden[index] = false;
                YarnCube cube = _cubes[index];
                cube.Reveal();
                if (_exposed[index])
                {
                    _exposedByColor[cube.ColorIndex].Add(index);
                }

                CubeRevealed?.Invoke(cube);
            }
        }

        private YarnCube CubeAt(Vector3Int coord, out int cell)
        {
            cell = -1;
            if (_data == null || !_data.InBounds(coord.x, coord.y, coord.z))
            {
                return null;
            }

            cell = _data.ToIndex(coord.x, coord.y, coord.z);
            return _cubes[cell];
        }
    }
}
