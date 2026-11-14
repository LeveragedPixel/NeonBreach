using UnityEngine;

namespace NeonBreach
{
    /// <summary>
    /// Every tunable number, copied from the browser version (index.html v2.7, CFG / LEVELS / CHEST_POOL).
    /// Game space is the browser's: pixels, x to the right, y DOWN. Neon.cs flips y when drawing.
    /// </summary>
    public static class Tuning
    {
        public const float WorldW = 2700, WorldH = 1800;
        public const float ViewH = 640;            // world units visible top to bottom (browser "medium" window was 900 x 640)

        public const float PlayerR = 15, PlayerSpeed = 175, PlayerMaxHp = 100;
        public const float DashDur = 0.16f, DashIFrames = 0.28f, DashCd = 1.1f, DashSpeed = 720;
        public const float FireInterval = 0.75f, BoltSpeed = 420, BoltLife = 1.4f;
        public const float GemMagnet = 75;
        public const int ChestCost = 20;
        public const int EnemyCap = 110;
        public const float ChainRange = 140;
        public const int RerollBase = 5;
        public const float NodeRange = 420;

        public const int EvoProj = 5, EvoLightning = 5, EvoPulse = 5, EvoOrb = 6;
        public const int EvoNew = 6; // the 9 later weapons all evolve at level 6
    }

    public class LevelDef
    {
        public string name;
        public Color accent, accent2, grid, wall, floor;
        public string[] roster;
        public float spawnBase, hpMult;
        public float bossHp;
        public string bossKind;
        public int coreReward;
    }

    public static class Levels
    {
        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        static LevelDef L(string name, string a, string a2, string grid, string wall, string floor, string[] roster,
            float spawnBase, float hpMult, float bossHp, string bossKind, int coreReward) => new LevelDef
        {
            name = name, accent = C(a), accent2 = C(a2), grid = C(grid), wall = C(wall), floor = C(floor),
            roster = roster, spawnBase = spawnBase, hpMult = hpMult, bossHp = bossHp, bossKind = bossKind, coreReward = coreReward
        };

        /// <summary>
        /// All 10 sectors from the browser game. The Unity build plays only the first <see cref="Playable"/> for now;
        /// the others are kept here so later batches only need their bosses and enemy art.
        /// </summary>
        public static readonly LevelDef[] All =
        {
            L("The Breach",    "#37c6ff","#6fe9ff","#0c1428","#3a6edb","#05060e", new[]{"skitterer","splitter","hulk"}, 1.00f, 1.0f, 170, "core", 15),
            L("Deep Sector",   "#ff3df0","#ff9bf5","#1a0c22","#a02fd0","#0a040e", new[]{"skitterer","splitter","hulk","spitter","stalker"}, 0.85f, 1.6f, 280, "twin", 30),
            L("Data Vault",    "#37ff8f","#a0ffcf","#08210f","#2fd06e","#040e07", new[]{"skitterer","splitter","hulk","spitter","stalker","brute"}, 0.72f, 2.6f, 430, "warden", 45),
            L("Molten Core",   "#ff8a2e","#ffc27a","#241205","#d0702f","#0e0704", new[]{"skitterer","hulk","spitter","stalker","brute","weaver"}, 0.62f, 4.0f, 620, "reaver", 60),
            L("The Nexus",     "#c77dff","#e3c4ff","#160a26","#8a2fd0","#0a0512", new[]{"skitterer","splitter","hulk","spitter","stalker","brute","weaver"}, 0.52f, 6.0f, 950, "nexus", 100),
            L("Crimson Wound", "#ff2f4e","#ff8fa0","#260a12","#d0304a","#0e0407", new[]{"skitterer","stalker","brute","spitter","splitter","shielder"}, 0.50f, 8.0f, 1250, "hivemind", 130),
            L("The Foundry",   "#ffd23f","#ffe79b","#241f05","#d0b02f","#0e0c04", new[]{"skitterer","hulk","brute","spitter","bomber","shielder"}, 0.48f, 10.5f, 1600, "architect", 160),
            L("Mirror Abyss",  "#3fffe7","#a0fff5","#052422","#2fd0c0","#040e0d", new[]{"skitterer","stalker","weaver","spitter","bomber","summoner"}, 0.46f, 13.5f, 2000, "mirror", 200),
            L("The Maw",       "#ff8a2e","#ffbf87","#241305","#d07a2f","#0e0704", new[]{"stalker","brute","weaver","bomber","summoner","juggernaut"}, 0.44f, 17.0f, 2600, "devourer", 260),
            L("Singularity",   "#ffffff","#bfe6ff","#1a1a2e","#8fa0ff","#06060c", new[]{"skitterer","stalker","brute","weaver","spitter","bomber","summoner","juggernaut","shielder"}, 0.42f, 22.0f, 3600, "omega", 400),
        };

        /// <summary>How many sectors are playable in Unity (all 10 since the full port, 2026-11-14).</summary>
        public const int Playable = 10;
    }

    public class PerkDef
    {
        public string id, name; public int max; public System.Func<int, string> desc;
        public PerkDef(string id, string name, int max, System.Func<int, string> desc) { this.id = id; this.name = name; this.max = max; this.desc = desc; }
    }

    public static class Perks
    {
        /// <summary>Permanent Data Chest upgrades (CHEST_POOL in the browser game).</summary>
        public static readonly PerkDef[] Pool =
        {
            new PerkDef("p_dmg",   "Overclock",       5, l => $"+{l} starting weapon power"),
            new PerkDef("p_hp",    "Reinforced Hull", 5, l => $"+{l * 20} max integrity"),
            new PerkDef("p_speed", "Servo Boost",     5, l => $"+{l * 8} move speed"),
            new PerkDef("p_luck",  "Core Magnet",     5, l => $"+{l} Data Core drop luck"),
            new PerkDef("u_light", "Arc Module",      1, l => "Start runs with Chain Lightning"),
            new PerkDef("u_orb",   "Drone Bay",       1, l => "Start runs with a Defense Drone"),
            new PerkDef("u_pulse", "Nova Core",       1, l => "Start runs with Pulse Nova"),
        };
    }

    /// <summary>Shared colours (hex values from the browser game's CSS and canvas code).</summary>
    public static class Pal
    {
        static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        public static readonly Color Cyan = C("#37c6ff"), CyanLight = C("#6fe9ff"), Ice = C("#7dffff"), Drone = C("#37f6ff");
        public static readonly Color Gold = C("#ffe14f"), Green = C("#5effa8"), Red = C("#ff5a6e"), Pink = C("#ff3d8b");
        public static readonly Color Hurt = C("#ff5566"), Orange = C("#ff9f2e"), Spit = C("#ff5a2e"), SpitCore = C("#ffd0a0");
        public static readonly Color Text = C("#dfe8f0"), Dim = C("#8890a4"), Muted = C("#556677"), Card = C("#101827");
        public static readonly Color CardEdge = C("#22304a"), Bg = C("#04050a"), PulseCol = C("#5effc8"), Evo = C("#fff2a0");
        public static readonly Color Hulk = C("#ff4d5e"), Splitter = C("#ff9f2e"), Spitter = C("#b26bff"), Stalker = C("#5effa8");
        public static readonly Color Brute = C("#ff7828"), BruteIn = C("#ffb070"), Weaver = C("#e050ff"), Shielder = C("#ED93B1");
        public static readonly Color Bomber = C("#EF9F27"), BomberIn = C("#FAC775"), Summoner = C("#EFB427"), SummonerIn = C("#FAD775");
        public static readonly Color Jugg = C("#E24B4A"), JuggIn = C("#F09595"), Skitter = C("#ff3d8b");
        // later weapons
        public static readonly Color Blade = C("#8fe0d1"), BladeTip = C("#c4fff0"), Wisp = C("#ff8ff5"), WispTrail = C("#ff5af0");
        public static readonly Color Frost = C("#bfe8ff"), MineDim = C("#1a5a6a"), TurretIn = C("#0a2a33"), Hole = C("#c77dff"), HoleRim = C("#e3c4ff"), HoleCore = C("#1a0a2a");
        // bosses
        public static readonly Color BeamWarn = C("#ffe14f"), BeamFire = C("#ff3820"), CoreArc = C("#ff8fa0"), WallEdge = C("#ffe79b"), WallBanner = C("#ffd23f");
        public static readonly Color MirrorBanner = C("#3fffe7"), CloneEdge = C("#a0fff5"), TwinIn = C("#ffd0f5"), WardenIn = C("#c4ffd8"), Maw = C("#1a0a04"), Charge = C("#ff8a2e");
        public static readonly Color[] NexusPhase = { C("#c77dff"), C("#e3c4ff"), C("#ff8fd1"), C("#fff2a0") };
        public static readonly Color[] OmegaPhase = { C("#ffffff"), C("#bfe6ff"), C("#ff8fd1"), C("#a0ffcf"), C("#ffe14f") };
        public static Color Rgb(int r, int g, int b, float a) => new(r / 255f, g / 255f, b / 255f, a);
        public static Color A(Color c, float a) { c.a = a; return c; }
    }
}
