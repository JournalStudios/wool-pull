using System.Collections.Generic;

namespace ThreadPuzzle.EditorTools.Levels
{
    /// <summary>What one generated level is made of (figure, tray, features).</summary>
    public sealed class LevelPlan
    {
        public int Level;
        public string Flat;
        public string Existing;
        public FigureLibrary.Shape Shape;
        public int ShapeSize;
        public int[] Shells;
        public int Stripe = -1;
        public int[,] Recolour;
        public float CubeSize;
        public int Columns = 4;
        public int MinSize = 8;
        public int MaxSize = 22;
        public int Seed;
        public bool Trap;
        public int TrapRack = 4;
        public int TrapDepth = 2;
        public bool Intro;
        public int Mystery;
        public int Frozen;
        public int FrozenCount = 3; // spools to send to the rack; the second frozen spool of a level needs 2 more
        public int Chained;

        /// <summary>Linked pairs, each { column, row, partner column, partner row }: any column further right, any row.</summary>
        public int[,] Ties;

        public int Locked;
        public int Hidden;

        public bool Is3D => Shells != null;
    }

    /// <summary>
    /// Levels 13-50. A new feature every 7 levels (13 frozen, 20 linked, 27 chained, 34 key and lock, 41 hidden), its
    /// first level easy (intro), later ones mix it with older features. 17, 23, 29, 35, 40, 46, 50 are layered 3D
    /// shapes with a trap tray: picking the inner colours first fills the rack and fails the level.
    /// Colours: 0 red, 1 blue, 2 yellow, 3 green, 4 purple, 5 orange, 6 pink, 7 brown, 8 cream, 9 white, 10 black.
    /// </summary>
    public static class LevelPlans
    {
        public static List<LevelPlan> All() => new()
        {
            new() { Level = 13, Flat = "Star", Frozen = 1, FrozenCount = 3, Intro = true },
            new() { Level = 14, Flat = "Apple", Frozen = 1, FrozenCount = 4, Mystery = 1 },
            new() { Level = 15, Flat = "Flower", Frozen = 2, FrozenCount = 3 },
            new() { Level = 16, Flat = "Sun", Frozen = 1, FrozenCount = 2, Mystery = 2 },
            new() { Level = 17, Shape = FigureLibrary.Shape.Cube, ShapeSize = 5, Shells = new[] { 5, 1, 3 }, Trap = true, MinSize = 5, MaxSize = 8, Frozen = 1, FrozenCount = 3 },
            new() { Level = 18, Flat = "House", Frozen = 2, FrozenCount = 3, Mystery = 1 },
            new() { Level = 19, Flat = "Crown", Frozen = 1, FrozenCount = 4, Mystery = 2 },

            new() { Level = 20, Flat = "Balloon", Ties = new[,] { { 0, 0, 1, 0 } }, Intro = true },
            new() { Level = 21, Flat = "Tree", Ties = new[,] { { 0, 0, 2, 0 }, { 1, 1, 3, 1 } } },
            new() { Level = 22, Flat = "Candy", Ties = new[,] { { 0, 0, 1, 1 } }, Frozen = 1, FrozenCount = 3 },
            new() { Level = 23, Shape = FigureLibrary.Shape.Sphere, ShapeSize = 7, Shells = new[] { 2, 0, 4 }, Trap = true, MinSize = 6, MaxSize = 12, Ties = new[,] { { 0, 2, 2, 2 } } },
            new() { Level = 24, Flat = "Diamond", Ties = new[,] { { 1, 0, 3, 0 } }, Mystery = 2 },
            new() { Level = 25, Flat = "IceCream", Ties = new[,] { { 1, 0, 3, 1 } }, Frozen = 1, FrozenCount = 4 },
            new() { Level = 26, Flat = "Umbrella", Ties = new[,] { { 0, 1, 1, 0 }, { 1, 1, 3, 0 } }, Frozen = 1, FrozenCount = 3, Mystery = 1 },

            new() { Level = 27, Flat = "Ghost", Chained = 1, Intro = true },
            new() { Level = 28, Flat = "Car", Chained = 1, Frozen = 1, FrozenCount = 4 },
            new() { Level = 29, Shape = FigureLibrary.Shape.Pyramid, ShapeSize = 7, Shells = new[] { 6, 8, 0 }, Trap = true, MinSize = 5, MaxSize = 7, Chained = 1 },
            new() { Level = 30, Flat = "Butterfly", Chained = 2, Columns = 5 },
            new() { Level = 31, Flat = "Penguin", Ties = new[,] { { 1, 0, 3, 0 } }, Chained = 1, Columns = 5 },
            new() { Level = 32, Flat = "Sailboat", Chained = 1, Mystery = 2, Columns = 5 },
            new() { Level = 33, Flat = "Leaf", Ties = new[,] { { 1, 0, 3, 0 } }, Frozen = 1, FrozenCount = 3, Chained = 1, Columns = 5 },

            new() { Level = 34, Flat = "Cherry", Locked = 1, Intro = true },
            new() { Level = 35, Shape = FigureLibrary.Shape.Cylinder, ShapeSize = 7, Shells = new[] { 1, 2, 3 }, Stripe = 9, Trap = true, TrapRack = 5, TrapDepth = 3, MinSize = 6, MaxSize = 12, Locked = 1 },
            new() { Level = 36, Flat = "Cactus", Locked = 1, Frozen = 1, FrozenCount = 2, Columns = 5 },
            new() { Level = 37, Flat = "Snowman", Locked = 2, Mystery = 1, Columns = 5 },
            new() { Level = 38, Flat = "Robot", Locked = 1, Ties = new[,] { { 0, 1, 1, 0 } }, Columns = 5 },
            new() { Level = 39, Flat = "Frog", Locked = 1, Chained = 1, Columns = 5 },
            new() { Level = 40, Shape = FigureLibrary.Shape.Cube, ShapeSize = 6, Shells = new[] { 3, 5, 4 }, Stripe = 2, Trap = true, MinSize = 6, MaxSize = 10, Locked = 1, Frozen = 1, FrozenCount = 3 },

            new() { Level = 41, Existing = "Figure_Heart", Recolour = new[,] { { 0, 4 }, { 6, 1 } }, Hidden = 3, Intro = true },
            new() { Level = 42, Flat = "Tulip", Hidden = 2, Frozen = 1, FrozenCount = 2 },
            new() { Level = 43, Existing = "Figure_Strawberry", Recolour = new[,] { { 0, 5 }, { 3, 4 } }, Hidden = 3, Locked = 1, Columns = 5 },
            new() { Level = 44, Existing = "Figure_Cat", Recolour = new[,] { { 5, 1 }, { 7, 6 } }, Hidden = 3, Ties = new[,] { { 1, 0, 3, 1 } }, Columns = 5 },
            new() { Level = 45, Existing = "Figure_Fish", Recolour = new[,] { { 5, 3 }, { 1, 4 } }, Hidden = 3, Chained = 1, Columns = 5 },
            new() { Level = 46, Shape = FigureLibrary.Shape.Cube, ShapeSize = 7, Shells = new[] { 0, 2, 1, 9 }, Trap = true, MinSize = 6, MaxSize = 12, Hidden = 3, Frozen = 1, FrozenCount = 4 },
            new() { Level = 47, Existing = "Figure_Rocket", Recolour = new[,] { { 0, 6 }, { 1, 3 } }, Hidden = 3, Mystery = 2, Locked = 1, Columns = 5 },
            new() { Level = 48, Existing = "Figure_Mushroom", Recolour = new[,] { { 0, 1 }, { 9, 2 } }, Frozen = 1, FrozenCount = 5, Chained = 1, Ties = new[,] { { 0, 0, 3, 0 } }, Mystery = 1, Columns = 5 },
            new() { Level = 49, Existing = "Figure_Watermelon", Recolour = new[,] { { 0, 6 }, { 3, 5 } }, Hidden = 3, Ties = new[,] { { 0, 0, 2, 1 } }, Locked = 1, Columns = 5 },
            new() { Level = 50, Shape = FigureLibrary.Shape.Sphere, ShapeSize = 8, Shells = new[] { 4, 6, 2, 3 }, Trap = true, MinSize = 6, MaxSize = 12, Hidden = 3, Frozen = 1, FrozenCount = 3, Chained = 1, Mystery = 1, Columns = 5 },
        };
    }
}
