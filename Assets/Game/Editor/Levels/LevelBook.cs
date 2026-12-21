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
        public int Columns = 4;     // the least: the builder adds columns (up to 6) when the spools need them
        public int Rows = 3;        // set by the builder (a 4th row only when 6 columns are not enough)
        public int Spools = 9;      // only sets how thick a picture gets (play time); the spool count comes from 10-20 cubes each
        public Tier Tier = Tier.Normal;
        public bool Intro;          // the level's new feature stands in FRONT, alone and easy
        public bool EveryTap;       // the last spools do NOT go by themselves (first levels)
        public int Mystery;
        public int[] Frozen = { };  // spools to send for each frozen spool
        public int Links;
        public int Locks;           // each lock gets a key spool
        public int[] Rush = { };    // not used any more (Bomb removed 2026-12-18): spare moves of each Rush spool
        public int Baskets;         // not used any more (Yarn Basket removed 2026-12-18)
        public int Duo;             // double colour spools (each takes half one colour, half another)
    }

    /// <summary>
    /// All 50 levels in order, laid out by the studio's Puzzle Level Design Framework (approved 2026-12-17):
    /// - every feature goes Learn (1 easy level, alone) -> Reinforce (2-3) -> Main (it is THE challenge) -> Combination
    ///   (with ONE earlier feature); a hard / super hard level only uses features that finished their Combination;
    /// - at most two features in one level; a breather (easy) after every hard spike and before most new features;
    /// - tiers: Easy (fail 0-5 %), Normal = the framework's Medium (5 -> 15 %), Hard (25 -> 50 %), Super = Very Hard
    ///   (50 -> 75 %), each scaled from early to late in its window (LevelBookLength);
    /// - length: 40 s (level 1) -> 60 s (level 50), from thicker figures and more spools, not from a harder puzzle;
    /// - a picture can't be lost with 5 slots, so the Combination levels and the Medium levels from 37 on are layered
    ///   patchwork solids (Patch); the other Medium levels stay pictures and feel easy (flagged, developer's choice).
    /// Spools (developer, 2026-12-18): every spool 10-20 cubes, figures keep their size, so big figures get more spools
    /// (LevelBookSpools). Design review the same day: every Hard / Super Hard level is a layered ball 8 cubes wide (280
    /// cubes, 18 spools, all on screen) - smaller figures don't have enough spools to be hard with 5 slots.
    /// Features (developer, 2026-12-18): Mystery 5, Frozen 10, Linked ("tied") 20, Key & Lock 30, Double Colour 40; the
    /// Bomb and the Yarn Basket are out of the game. Kept: Hard on 9 / 15 / 25 / 35 / 45, Super Hard on 19 / 29 / 39 / 49,
    /// power-ups on 3 / 8 / 14 (+1 Slot moved from 16 to 14 on 2026-12-18: the tool comes before the Hard 15 wall), levels 1-2 every tap by hand, every figure. Difficulty comes ONLY from the figure, the
    /// order of the spools and the blockers - every rack has 5 slots.
    /// </summary>
    public static class LevelBook
    {
        public static List<Page> All() => new()
        {
            // ---- core: tap a spool, it pulls its colour (1-2 every tap by hand); Pick unlocks on 3 ----
            new() { Level = 1, Figure = "L1_Popsicle", Cube = 0.340f, Columns = 3, Spools = 7, Tier = Tier.Easy, EveryTap = true },
            new() { Level = 2, Figure = "L2_Heart", Cube = 0.360f, Columns = 3, Spools = 7, Tier = Tier.Easy, EveryTap = true },
            new() { Level = 3, Figure = "L3_Mushroom", Cube = 0.370f, Columns = 4, Spools = 10, Tier = Tier.Easy },
            new() { Level = 4, Figure = "L4_Strawberry", Cube = 0.360f, Columns = 4, Spools = 9, Tier = Tier.Easy },

            // ---- Mystery: learn 5, reinforce 6, main 7, + buried colours 8 (Shuffle unlocks), first wall 9 ----
            new() { Level = 5, Figure = "L5_Cupcake", Cube = 0.360f, Columns = 4, Spools = 10, Tier = Tier.Easy, Intro = true, Mystery = 1 },
            new() { Level = 6, Figure = "L6_Melon", Cube = 0.340f, Columns = 4, Spools = 10, Mystery = 2 },
            new() { Level = 7, Figure = "L7_Donut", Cube = 0.280f, Columns = 4, Spools = 9, Mystery = 2 },
            new() { Level = 8, Patch = new[] { 2, 6, 1, 1, 1 }, Colours = new[] { 5, 1, 6, 3 }, Columns = 4, Spools = 11, Mystery = 2 },
            // L9: 2 bands (each floor's colours turned again) = the hardest shape with only Mystery open (developer 2026-12-18:
            // "mushkil banao", 5 slots kept): ~13 % fail, below the Hard band - ice / ropes only come after level 10
            new() { Level = 9, Patch = new[] { 1, 8, 1, 1, 2 }, Colours = new[] { 5, 6, 2, 8 }, Columns = 5, Spools = 13, Tier = Tier.Hard, Mystery = 2 },

            // ---- Frozen: learn 10 (breather), reinforce 11-12, main 13, + Mystery 14 (+1 Slot unlocks), wall 15, breather 16 ----
            new() { Level = 10, Figure = "GiftBox", Cube = 0.267f, Columns = 4, Spools = 9, Tier = Tier.Easy, Intro = true, Frozen = new[] { 2 } },
            new() { Level = 11, Figure = "L13_Star", Cube = 0.246f, Columns = 4, Spools = 10, Tier = Tier.Easy, Frozen = new[] { 3 } },
            new() { Level = 12, Figure = "L10_Rocket", Cube = 0.245f, Columns = 5, Spools = 12, Frozen = new[] { 3 } },
            new() { Level = 13, Figure = "L14_Apple", Cube = 0.267f, Columns = 4, Spools = 12, Frozen = new[] { 2, 4 } },
            new() { Level = 14, Patch = new[] { 2, 6, 1, 1, 1 }, Colours = new[] { 3, 0, 2, 6 }, Columns = 5, Spools = 12, Frozen = new[] { 3 }, Mystery = 1 },
            new() { Level = 15, Patch = new[] { 1, 8, 1, 1, 1 }, Colours = new[] { 1, 3, 2, 0 }, Columns = 5, Spools = 13, Tier = Tier.Hard, Frozen = new[] { 4, 5 }, Mystery = 2 },
            new() { Level = 16, Figure = "L16_Sun", Cube = 0.291f, Columns = 4, Spools = 10, Tier = Tier.Easy },

            // ---- mastered Mystery + Frozen before the 19 spike ----
            new() { Level = 17, Figure = "L20_Balloon", Cube = 0.291f, Columns = 4, Spools = 10, Tier = Tier.Easy, Mystery = 1 },
            new() { Level = 18, Figure = "L21_Tree", Cube = 0.291f, Columns = 4, Spools = 11, Tier = Tier.Easy, Frozen = new[] { 3 } },
            new() { Level = 19, Patch = new[] { 1, 8, 1, 1, 1 }, Colours = new[] { 4, 2, 6, 1, 0 }, Columns = 5, Spools = 14, Tier = Tier.Super, Frozen = new[] { 4, 5, 5, 5 }, Mystery = 2 }, // 4th ice (2026-12-18): 3 only reached 38 % measured with 600 games

            // ---- Linked (tied): learn 20 (breather after 19), reinforce 21, main 22, reinforce 23, + Mystery 24, wall 25 ----
            new() { Level = 20, Figure = "L22_Candy", Cube = 0.229f, Columns = 5, Spools = 13, Tier = Tier.Easy, Intro = true, Links = 1 },
            new() { Level = 21, Figure = "L24_Diamond", Cube = 0.291f, Columns = 5, Spools = 13, Links = 1 },
            new() { Level = 22, Patch = new[] { 0, 6, 1, 1, 1 }, Colours = new[] { 4, 2, 1, 5 }, Columns = 5, Spools = 12, Links = 2 },
            new() { Level = 23, Figure = "L27_Ghost", Cube = 0.291f, Columns = 4, Spools = 10, Tier = Tier.Easy, Links = 1 },
            new() { Level = 24, Figure = "L28_Car", Cube = 0.267f, Columns = 5, Spools = 11, Links = 1, Mystery = 1 },
            new() { Level = 25, Patch = new[] { 1, 8, 1, 1, 1 }, Colours = new[] { 7, 0, 3, 5 }, Columns = 5, Spools = 14, Tier = Tier.Hard, Links = 3, Mystery = 2 }, // 3rd rope (2026-12-18): 2 only reached 26 % measured with 1500 games
            new() { Level = 26, Figure = "L26_Umbrella", Cube = 0.267f, Columns = 5, Spools = 11, Tier = Tier.Easy, Frozen = new[] { 3 } },
            new() { Level = 27, Figure = "L30_Butterfly", Cube = 0.291f, Columns = 5, Spools = 13, Links = 1, Frozen = new[] { 3 } },
            new() { Level = 28, Patch = new[] { 2, 7, 1, 1, 1 }, Colours = new[] { 1, 6, 3, 2 }, Columns = 5, Spools = 12, Links = 1, Mystery = 1 },
            new() { Level = 29, Patch = new[] { 1, 8, 1, 1, 1 }, Colours = new[] { 2, 8, 0, 6 }, Columns = 5, Spools = 14, Tier = Tier.Super, Links = 1, Frozen = new[] { 4, 5, 5 } },

            // ---- Key & Lock: learn 30 (breather), reinforce 31-32, main 33, + Frozen 34, wall 35, breather 36 ----
            new() { Level = 30, Figure = "L34_Cherry", Cube = 0.267f, Columns = 4, Spools = 10, Tier = Tier.Easy, Intro = true, Locks = 1 },
            new() { Level = 31, Figure = "L36_Cactus", Cube = 0.291f, Columns = 5, Spools = 11, Tier = Tier.Easy, Locks = 1 },
            new() { Level = 32, Figure = "L32_Sailboat", Cube = 0.291f, Columns = 5, Spools = 12, Locks = 1 },
            new() { Level = 33, Figure = "L37_Snowman", Cube = 0.291f, Columns = 5, Spools = 13, Locks = 2 },
            new() { Level = 34, Patch = new[] { 2, 7, 1, 1, 1 }, Colours = new[] { 0, 4, 2, 3 }, Columns = 5, Spools = 13, Locks = 1, Frozen = new[] { 3 } },
            new() { Level = 35, Patch = new[] { 1, 8, 1, 1, 1 }, Colours = new[] { 6, 1, 4, 7 }, Columns = 5, Spools = 14, Tier = Tier.Hard, Locks = 1, Frozen = new[] { 4, 5 } },
            new() { Level = 36, Figure = "L39_Frog", Cube = 0.291f, Columns = 5, Spools = 12, Tier = Tier.Easy, Frozen = new[] { 3 } },

            // ---- mastered features, two at a time, before the last new feature ----
            new() { Level = 37, Patch = new[] { 1, 8, 1, 1, 1 }, Colours = new[] { 6, 3, 5, 1 }, Columns = 5, Spools = 13, Links = 1, Locks = 1 },
            new() { Level = 38, Patch = new[] { 1, 8, 1, 1, 1 }, Colours = new[] { 2, 0, 4, 3 }, Columns = 5, Spools = 13, Frozen = new[] { 3 }, Mystery = 2 },
            new() { Level = 39, Patch = new[] { 1, 8, 1, 2, 1 }, Colours = new[] { 3, 5, 8, 4, 1 }, Columns = 5, Spools = 15, Tier = Tier.Super, Links = 1, Frozen = new[] { 4, 5, 5 } },

            // ---- Double Colour: learn 40 (breather after 39), reinforce 41-43, main 44, (wall 45 without it), + Mystery 46, + Frozen 47 ----
            new() { Level = 40, Figure = "L43_Strawberry", Cube = 0.320f, Columns = 5, Spools = 12, Tier = Tier.Easy, Intro = true, Duo = 1 },
            new() { Level = 41, Figure = "L42_Tulip", Cube = 0.356f, Columns = 4, Spools = 12, Tier = Tier.Easy, Duo = 1 },
            new() { Level = 42, Figure = "L44_Cat", Cube = 0.246f, Columns = 5, Spools = 12, Tier = Tier.Easy, Duo = 2 },
            new() { Level = 43, Figure = "L45_Fish", Cube = 0.229f, Columns = 5, Spools = 13, Duo = 2 },
            new() { Level = 44, Figure = "L47_Rocket", Cube = 0.235f, Columns = 5, Spools = 13, Duo = 3 },
            new() { Level = 45, Patch = new[] { 1, 8, 1, 1, 1 }, Colours = new[] { 0, 2, 1, 3 }, Columns = 5, Spools = 15, Tier = Tier.Hard, Locks = 2, Frozen = new[] { 4, 5 } },
            new() { Level = 46, Patch = new[] { 0, 7, 1, 1, 1 }, Colours = new[] { 3, 6, 1, 2, 5 }, Columns = 5, Spools = 13, Duo = 2, Mystery = 1 },
            new() { Level = 47, Patch = new[] { 0, 7, 1, 1, 1 }, Colours = new[] { 5, 4, 3, 0, 2 }, Columns = 5, Spools = 14, Duo = 2, Frozen = new[] { 3 } },
            new() { Level = 48, Patch = new[] { 0, 7, 1, 1, 1 }, Colours = new[] { 1, 2, 6, 4, 3 }, Columns = 5, Spools = 13, Links = 1, Mystery = 1 },
            new() { Level = 49, Patch = new[] { 1, 8, 1, 2, 1 }, Colours = new[] { 4, 6, 2, 3 }, Columns = 5, Spools = 15, Tier = Tier.Super, Frozen = new[] { 4, 5, 5, 5 }, Locks = 1 },
            new() { Level = 50, Patch = new[] { 0, 7, 1, 1, 1 }, Colours = new[] { 6, 2, 4, 1, 0 }, Columns = 5, Spools = 14, Duo = 2, Links = 1 },
        };
    }
}
