using System.Collections.Generic;

namespace ThreadPuzzle.EditorTools.Levels
{
    public enum Tier
    {
        Easy,
        Normal,
        Hard,
        Super
    }

    /// <summary>One level of the book: which figure, how big the tray is, how hard it must play and what stands in it.</summary>
    public sealed class Page
    {
        public int Level;
        public string Figure;       // figure asset name without "Figure_" (Assets/Game/Levels/Figures)
        public float Cube;          // size of one cube with that figure (metres)
        public int[] Patch;         // instead of Figure: a new layered solid { solid (0 cube, 1 ball, 2 drum), size, wedges, turn, bands }
        public int[] Colours;       // its colours, outside first
        public int Columns = 4;
        public int Spools = 9;
        public Tier Tier = Tier.Normal;
        public bool Intro;          // the level's new feature stands in FRONT, alone and easy
        public bool EveryTap;       // the last spools do NOT go by themselves (first levels)
        public int Mystery;
        public int[] Frozen = { };  // spools to send for each frozen spool
        public int Links;
        public int Locks;           // each lock gets a key spool
        public int[] Rush = { };    // spare moves of each Rush spool (its clock = moves needed to free it + this)
        public int Baskets;
    }

    /// <summary>
    /// All 50 levels in order. Difficulty comes ONLY from the figure, the order of the spools and the blockers - every
    /// rack has 5 slots. Rhythm: levels 1-8 learn the game (mystery from 4), 9 is the first HARD one, then every new
    /// feature opens on an easy level (Frozen 10, Linked 17, Yarn Basket 23, Key and Lock 30, Bomb 41) and gets harder;
    /// each block of ten has one HARD level (x5) and ends on a SUPER HARD one (x9). Power-ups unlock on 3, 8 and 16.
    /// Hard levels use the layered 3D figures (colours buried inside), so the wrong order really fills the rack.
    /// </summary>
    public static class LevelBook
    {
        public static List<Page> All() => new()
        {
            new() { Level = 1, Figure = "L1_Popsicle", Cube = 0.340f, Columns = 3, Spools = 6, Tier = Tier.Easy, EveryTap = true },
            new() { Level = 2, Figure = "L2_Heart", Cube = 0.360f, Columns = 3, Spools = 6, Tier = Tier.Easy, EveryTap = true },
            new() { Level = 3, Figure = "L3_Mushroom", Cube = 0.370f, Columns = 4, Spools = 7, Tier = Tier.Easy },
            new() { Level = 4, Figure = "L4_Strawberry", Cube = 0.360f, Columns = 4, Spools = 8, Tier = Tier.Easy, Intro = true, Mystery = 2 },
            new() { Level = 5, Figure = "L5_Cupcake", Cube = 0.360f, Columns = 4, Spools = 9, Tier = Tier.Easy, Mystery = 2 },
            new() { Level = 6, Figure = "L6_Melon", Cube = 0.340f, Columns = 4, Spools = 10, Mystery = 2 },
            new() { Level = 7, Figure = "L7_Donut", Cube = 0.280f, Columns = 4, Spools = 11, Mystery = 1 },
            new() { Level = 8, Figure = "L8_Fish", Cube = 0.250f, Columns = 4, Spools = 11, Mystery = 2 },
            new() { Level = 9, Patch = new[] { 1, 7, 1, 1, 1 }, Colours = new[] { 5, 6, 2, 8 }, Columns = 5, Spools = 13, Tier = Tier.Hard, Mystery = 2 },

            new() { Level = 10, Figure = "GiftBox", Cube = 0.267f, Columns = 4, Spools = 8, Tier = Tier.Easy, Intro = true, Frozen = new[] { 2 } },
            new() { Level = 11, Figure = "L13_Star", Cube = 0.246f, Columns = 4, Spools = 8, Frozen = new[] { 3 }, Mystery = 1 },
            new() { Level = 12, Figure = "L10_Rocket", Cube = 0.245f, Columns = 5, Spools = 12, Frozen = new[] { 3 }, Mystery = 2 },
            new() { Level = 13, Figure = "L14_Apple", Cube = 0.267f, Columns = 4, Spools = 9, Frozen = new[] { 2, 4 } },
            new() { Level = 14, Figure = "L18_House", Cube = 0.267f, Columns = 4, Spools = 10, Frozen = new[] { 3 }, Mystery = 2 },
            new() { Level = 15, Patch = new[] { 0, 6, 1, 1, 1 }, Colours = new[] { 1, 3, 2, 0 }, Columns = 5, Spools = 13, Tier = Tier.Hard, Frozen = new[] { 3 }, Mystery = 2 },
            new() { Level = 16, Figure = "L16_Sun", Cube = 0.291f, Columns = 4, Spools = 8, Tier = Tier.Easy, Mystery = 1 },

            new() { Level = 17, Figure = "L20_Balloon", Cube = 0.291f, Columns = 4, Spools = 8, Tier = Tier.Easy, Intro = true, Links = 1 },
            new() { Level = 18, Figure = "L21_Tree", Cube = 0.291f, Columns = 4, Spools = 9, Links = 1, Frozen = new[] { 3 } },
            new() { Level = 19, Patch = new[] { 1, 8, 1, 1, 1 }, Colours = new[] { 4, 2, 6, 1, 0 }, Columns = 5, Spools = 14, Tier = Tier.Super, Links = 1, Frozen = new[] { 3 }, Mystery = 2 },
            new() { Level = 20, Figure = "L22_Candy", Cube = 0.229f, Columns = 4, Spools = 9, Links = 1, Mystery = 1 },
            new() { Level = 21, Figure = "L24_Diamond", Cube = 0.291f, Columns = 4, Spools = 8, Links = 2 },
            new() { Level = 22, Figure = "L25_IceCream", Cube = 0.291f, Columns = 4, Spools = 10, Links = 1, Frozen = new[] { 4 } },

            new() { Level = 23, Figure = "L27_Ghost", Cube = 0.291f, Columns = 4, Spools = 8, Tier = Tier.Easy, Intro = true, Baskets = 1 },
            new() { Level = 24, Figure = "L28_Car", Cube = 0.267f, Columns = 4, Spools = 9, Baskets = 1, Mystery = 1 },
            new() { Level = 25, Patch = new[] { 2, 6, 1, 1, 1 }, Colours = new[] { 7, 0, 3, 5 }, Columns = 5, Spools = 13, Tier = Tier.Hard, Baskets = 1, Links = 1 },
            new() { Level = 26, Figure = "L26_Umbrella", Cube = 0.267f, Columns = 4, Spools = 9, Baskets = 1, Frozen = new[] { 3 } },
            new() { Level = 27, Figure = "L30_Butterfly", Cube = 0.291f, Columns = 5, Spools = 10, Baskets = 2 },
            new() { Level = 28, Figure = "L31_Penguin", Cube = 0.291f, Columns = 5, Spools = 10, Baskets = 1, Links = 1, Mystery = 1 },
            new() { Level = 29, Patch = new[] { 0, 7, 1, 1, 1 }, Colours = new[] { 2, 8, 0, 6, 3 }, Columns = 5, Spools = 14, Tier = Tier.Super, Baskets = 1, Frozen = new[] { 3 }, Links = 1 },

            new() { Level = 30, Figure = "L34_Cherry", Cube = 0.267f, Columns = 4, Spools = 8, Tier = Tier.Easy, Intro = true, Locks = 1 },
            new() { Level = 31, Figure = "L36_Cactus", Cube = 0.291f, Columns = 5, Spools = 9, Locks = 1, Mystery = 1 },
            new() { Level = 32, Figure = "L32_Sailboat", Cube = 0.291f, Columns = 5, Spools = 10, Locks = 1, Frozen = new[] { 3 } },
            new() { Level = 33, Figure = "L37_Snowman", Cube = 0.291f, Columns = 5, Spools = 11, Locks = 2 },
            new() { Level = 34, Figure = "L38_Robot", Cube = 0.291f, Columns = 5, Spools = 11, Locks = 1, Links = 1 },
            new() { Level = 35, Patch = new[] { 2, 8, 1, 1, 1 }, Colours = new[] { 6, 1, 4, 7 }, Columns = 5, Spools = 14, Tier = Tier.Hard, Locks = 1, Baskets = 1 },
            new() { Level = 36, Figure = "L39_Frog", Cube = 0.291f, Columns = 5, Spools = 11, Locks = 1, Baskets = 1, Mystery = 1 },

            new() { Level = 37, Figure = "L33_Leaf", Cube = 0.356f, Columns = 4, Spools = 9, Locks = 1, Links = 1 },
            new() { Level = 38, Figure = "L41_Heart", Cube = 0.291f, Columns = 4, Spools = 10, Baskets = 1, Mystery = 1 },
            new() { Level = 39, Patch = new[] { 1, 8, 1, 1, 1 }, Colours = new[] { 3, 5, 8, 4, 1 }, Columns = 5, Spools = 15, Tier = Tier.Super, Baskets = 1, Locks = 1, Frozen = new[] { 3 } },
            new() { Level = 40, Figure = "L43_Strawberry", Cube = 0.320f, Columns = 5, Spools = 11, Baskets = 1, Links = 1 },
            new() { Level = 41, Figure = "L42_Tulip", Cube = 0.356f, Columns = 4, Spools = 8, Tier = Tier.Easy, Intro = true, Rush = new[] { 4 } },
            new() { Level = 42, Figure = "L44_Cat", Cube = 0.246f, Columns = 5, Spools = 12, Rush = new[] { 3 }, Baskets = 1 },
            new() { Level = 43, Figure = "L45_Fish", Cube = 0.229f, Columns = 5, Spools = 12, Rush = new[] { 3 }, Locks = 1 },
            new() { Level = 44, Figure = "L47_Rocket", Cube = 0.235f, Columns = 5, Spools = 12, Links = 1, Rush = new[] { 3 }, Frozen = new[] { 3 } },
            new() { Level = 45, Figure = "L46_Cube", Cube = 0.329f, Columns = 5, Spools = 15, Tier = Tier.Hard, Baskets = 1, Rush = new[] { 3 }, Mystery = 2 },
            new() { Level = 46, Figure = "L48_Mushroom", Cube = 0.291f, Columns = 5, Spools = 11, Locks = 1, Links = 1, Rush = new[] { 3 } },
            new() { Level = 47, Figure = "L49_Watermelon", Cube = 0.246f, Columns = 5, Spools = 12, Baskets = 1, Frozen = new[] { 3 }, Rush = new[] { 3 } },
            new() { Level = 48, Figure = "L15_Flower", Cube = 0.291f, Columns = 4, Spools = 9, Locks = 1, Rush = new[] { 3 } },
            new() { Level = 49, Figure = "L50_Sphere", Cube = 0.288f, Columns = 5, Spools = 15, Tier = Tier.Super, Locks = 1, Rush = new[] { 3 }, Baskets = 1, Frozen = new[] { 3 } },
            new() { Level = 50, Figure = "L19_Crown", Cube = 0.291f, Columns = 5, Spools = 12, Links = 1, Locks = 1, Mystery = 2, Rush = new[] { 4 } },
        };
    }
}
