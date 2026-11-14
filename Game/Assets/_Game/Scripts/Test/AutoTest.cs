using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NeonBreach
{
    /// <summary>
    /// Hidden self-test. Run the built game with "-batchmode -autotest &lt;folder&gt;". An autopilot plays a full
    /// Sector 1 (level-ups, 4 nodes, boss, escape), then the test banks the cores, checks the save survives a
    /// reload, opens the Data Chest, checks the perk applies in a new run, pauses, dies, and quits with exit code
    /// 1 if any check failed or any error was logged. Screenshots and autotest_log.txt go to the folder.
    /// It uses its own save file there, never the real save.
    /// </summary>
    public class AutoTest : MonoBehaviour
    {
        public static bool Active;
        static string dir;
        static RenderTexture rt;
        const int SW = 1280, SH = 720;
        static float speed = 3f;

        readonly List<string> log = new();
        int errors, passed, failed;
        float lastProgress;
        Game g;
        readonly List<float> frameMs = new();
        int levelUps;

        public static void Prepare()
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-autotest") { Active = true; dir = i + 1 < args.Length ? args[i + 1] : Path.Combine(Application.persistentDataPath, "autotest"); }
                if (args[i] == "-testspeed" && i + 1 < args.Length) float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out speed);
            }
            if (!Active) return;
            AudioListener.volume = 0f; // the hidden test must never make sound on this PC (music still "plays" silently so it can be checked)
            Directory.CreateDirectory(dir);
            Save.PathOverride = Path.Combine(dir, "test_save.json");
            if (File.Exists(Save.PathOverride)) File.Delete(Save.PathOverride);
        }

        public static void TryStart(GameObject host)
        {
            if (!Active) return;
            rt = new RenderTexture(SW, SH, 24);
            Game.I.cam.targetTexture = rt;
            host.AddComponent<AutoTest>();
        }

        void Log(string s) { lastProgress = Time.realtimeSinceStartup; log.Add($"[{Time.realtimeSinceStartup:0.0}s] {s}"); Debug.Log("AUTOTEST " + s); }
        void Check(string name, bool ok, string detail = "")
        {
            if (ok) passed++; else failed++;
            Log((ok ? "PASS  " : "FAIL  ") + name + (detail.Length > 0 ? "  (" + detail + ")" : ""));
        }

        void OnEnable() => Application.logMessageReceived += OnLog;
        void OnDisable() => Application.logMessageReceived -= OnLog;
        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error) { errors++; log.Add("ERROR: " + msg + "\n" + stack); }
        }

        void Start() { g = Game.I; lastProgress = Time.realtimeSinceStartup; StartCoroutine(Main()); }

        void Update()
        {
            if (lastProgress > 0 && Time.realtimeSinceStartup - lastProgress > 90f) { failed++; log.Add("WATCHDOG: no progress for 90 s. errors=" + errors); Finish(); }
            if (g.state == Game.State.Play) { frameMs.Add(Time.unscaledDeltaTime * 1000); Drive(); }
            else GameInput.BotMove = Vector2.zero;
            if (g.state == Game.State.LevelUp && autoPick) AutoPick();
        }

        // ---------------- autopilot (same idea as the browser playtest bot) ----------------
        float orbitA;
        bool holdStill; // weapon pass: stand still and let the enemies come
        bool swing = true; // full Sector 1 run: swing in close now and then (short-range builds); the God Mode boss pass keeps a steady 230 px orbit
        void Drive()
        {
            if (holdStill) { GameInput.BotMove = Vector2.zero; return; }
            var r = g.run; var p = r.player;
            float tx = p.x, ty = p.y;
            if (r.phase == "explore")
            {
                Node best = null; float bd = 1e9f;
                foreach (var n in r.nodes) if (!n.dead) { float d = Vector2.Distance(new Vector2(n.x, n.y), new Vector2(p.x, p.y)); if (d < bd) { bd = d; best = n; } }
                if (best != null) { float a = Mathf.Atan2(p.y - best.y, p.x - best.x); float sd = swing ? 70 + 80 * (0.5f + 0.5f * Mathf.Sin(Time.time * 0.7f)) : 150; tx = best.x + Mathf.Cos(a) * sd; ty = best.y + Mathf.Sin(a) * sd; } // swing in and out so short-range weapons reach the node
                else { tx = r.objective.x + 250; ty = r.objective.y; }
            }
            else if (r.phase == "boss" && r.boss != null)
            {
                orbitA += 0.012f * speed;
                float od = swing ? 120 + 110 * (0.5f + 0.5f * Mathf.Sin(Time.time * 0.5f)) : 230; // swing in and out so short-range builds hit too
                tx = r.boss.x + Mathf.Cos(orbitA) * od; ty = r.boss.y + Mathf.Sin(orbitA) * od;
            }
            else if (r.phase == "escape") { tx = r.objective.x; ty = r.objective.y; }
            if (r.phase != "escape")
            {
                object tgt = null; float gd = 90;
                foreach (var gm in r.gems) { float d = Dist(gm.x, gm.y, p.x, p.y); if (d < gd) { gd = d; tgt = gm; } }
                foreach (var pk in r.pickups) { float d = Dist(pk.x, pk.y, p.x, p.y); if (d < 200 && d < gd + 60) { gd = d; tgt = pk; } }
                if (tgt is Gem gg) { tx = gg.x; ty = gg.y; } else if (tgt is Pickup pp) { tx = pp.x; ty = pp.y; }
            }
            var v = new Vector2(tx - p.x, ty - p.y); if (v.sqrMagnitude > 1) v.Normalize(); else v = Vector2.zero;
            Vector2 rep = Vector2.zero;
            foreach (var e in r.enemies)
            {
                float d = Dist(e.x, e.y, p.x, p.y), R = e.isProjectile ? 110 : 150;
                if (d < R && d > 0) rep += new Vector2(p.x - e.x, p.y - e.y) / d * ((e.isProjectile ? 2.2f : 1f) * (R - d) / R);
            }
            if (r.boss != null) { float d = Dist(r.boss.x, r.boss.y, p.x, p.y); if (d < (swing ? r.boss.r + 60 : 200)) rep += new Vector2(p.x - r.boss.x, p.y - r.boss.y) / d * 2; }
            var m = v + rep * 1.6f;
            bool near = false;
            foreach (var e in r.enemies) if (!e.isProjectile && Dist(e.x, e.y, p.x, p.y) < e.r + p.r + 18) { near = true; break; }
            // snap to 8 directions like a keyboard player
            var key = new Vector2(m.x > 0.3f ? 1 : m.x < -0.3f ? -1 : 0, m.y > 0.3f ? 1 : m.y < -0.3f ? -1 : 0);
            GameInput.BotMove = key;
            if (near && r.dashCd <= 0) GameInput.BotDash = true;
        }

        bool autoPick;
        readonly List<string> picks = new();
        void AutoPick()
        {
            var cards = g.ui.shownCards; if (cards.Count == 0) return;
            int i = BestCard(cards);
            picks.Add($"L{g.run.level}: [{string.Join(" | ", cards.ConvertAll(c => c.name))}] -> {cards[i].name}");
            levelUps++;
            g.PickCard(i);
        }

        // The autopilot's card choice (test strategy only, not game behaviour): crowd-clearing weapons first,
        // because Sector 1's slow start can swarm a bot that blindly takes the first weapon card.
        static readonly string[] PickOrder = { "pulse", "orb", "lightning", "frost", "blade", "beam", "disc", "proj", "maxhp", "regen", "armor", "deflect", "damage", "cdr", "speed",
            "wisp", "scatter", "turret", "mine", "hole", "area", "crit", "pspeed", "magnet", "xp", "luck" }; // slow-starting weapons last
        static int BestCard(List<UpgradeDef> cards)
        {
            foreach (var id in PickOrder) { int k = cards.FindIndex(c => c.id == id); if (k >= 0) return k; }
            int w = cards.FindIndex(c => c.kind == "wpn"); return w < 0 ? 0 : w;
        }

        static float Dist(float x1, float y1, float x2, float y2) => Mathf.Sqrt((x1 - x2) * (x1 - x2) + (y1 - y2) * (y1 - y2));

        // ---------------- the test ----------------
        IEnumerator Main()
        {
            GameInput.BotActive = true;
            Time.timeScale = speed;
            Log($"start: test speed x{speed}, save file {Save.FilePath}");
            yield return Wait(1f);

            Check("hub shows on start", g.state == Game.State.Hub && g.ui.hub.activeSelf);
            Check("fresh test save starts at 0 cores", Save.Data.cores == 0 && Save.Data.perks.Count == 0, "cores=" + Save.Data.cores);
            Check("neon shader loaded", Resources.Load<Shader>("Shaders/NeonUnlit") != null && Resources.Load<Shader>("Shaders/NeonUnlit").isSupported);
            Check("bloom profile shipped", Resources.Load<UnityEngine.Rendering.VolumeProfile>("NeonVolume") != null);
            yield return Shot("01_hub");

            // ---- full Sector 1 ----
            g.StartRun();
            yield return Wait(0.5f);
            Check("run starts in Sector 1", g.state == Game.State.Play && g.run != null && g.run.LV.name == "The Breach");
            Check("4 data nodes placed", g.run.nodes.Length == 4);
            Check("music: Sector 1 calm track playing", g.music.NowPlaying == "level1_calm", "now=" + g.music.NowPlaying);
            int startVerts = 0;

            // first level-up: picked by the test (screenshot first)
            yield return WaitUntil(() => g.state == Game.State.LevelUp, 240);
            Check("first level-up reached", g.state == Game.State.LevelUp, $"at {g.run.runTime:0}s game time, kills {g.run.kills}");
            var first = g.ui.shownCards;
            Check("level-up offers 3 different cards", first.Count == 3 && first[0] != first[1] && first[1] != first[2] && first[0] != first[2], string.Join(", ", first.ConvertAll(c => c.name)));
            yield return Shot("02_levelup");
            int wi = BestCard(first);
            var chosen = first[wi];
            float hpBefore = g.run.player.hp;
            picks.Add($"L{g.run.level}: [{string.Join(" | ", first.ConvertAll(c => c.name))}] -> {chosen.name} (test pick)");
            g.PickCard(wi); levelUps++;
            Check("picking a card resumes play", g.state == Game.State.Play || g.state == Game.State.LevelUp);
            Check("the pick was recorded", g.run.pickCounts.ContainsKey(chosen.id), chosen.id);
            autoPick = true;

            yield return WaitUntil(() => g.run.runTime > 75 && g.state == Game.State.Play, 120);
            startVerts = g.neon.VertexCount;
            yield return Shot("03_play");
            Log($"mid-run: {g.run.runTime:0}s, level {g.run.level}, kills {g.run.kills}, hp {g.run.player.hp:0}/{g.run.player.maxhp}, enemies {g.run.enemies.Count}, mesh vertices {startVerts}");

            yield return WaitUntil(() => g.run.phase == "boss" || g.state == Game.State.Over, 600);
            int nodesDead = 0; foreach (var n in g.run.nodes) if (n.dead) nodesDead++;
            Check("all 4 nodes destroyed, boss woke", g.run.phase == "boss" && nodesDead == 4 && g.run.boss != null, $"nodes {nodesDead}/4 at {g.run.runTime:0}s");
            if (g.run.boss != null) Check("Sector 1 boss has 170 HP", Mathf.Approximately(g.run.boss.maxhp, 170));
            yield return Wait(2.5f);
            Check("music: crossfaded to the boss track", g.music.BossMode && g.music.NowPlaying == "level1_boss", "now=" + g.music.NowPlaying);
            yield return Shot("04_boss");

            int coresBeforeBoss = g.run.runCores;
            yield return WaitUntil(() => g.run.phase == "escape" || g.state == Game.State.Over, 400);
            Check("boss destroyed", g.run.phase == "escape", $"at {g.run.runTime:0}s");
            Check("boss paid 15 Data Cores", g.run.runCores >= coresBeforeBoss + 15, $"{coresBeforeBoss} -> {g.run.runCores}");
            yield return WaitUntil(() => g.state == Game.State.Win || g.state == Game.State.Over, 120);
            Check("reached the exit: SECTOR CLEARED", g.state == Game.State.Win && g.ui.win.activeSelf);
            Log($"sector 1: {g.run.runTime:0}s game time, {g.run.kills} kills, char level {g.run.level}, {g.run.runCores} cores, {levelUps} level-ups, hp {g.run.player.hp:0}/{g.run.player.maxhp}");
            foreach (var p in picks) Log("  pick " + p);
            yield return Shot("05_win");
            autoPick = false;

            // ---- bank, save, reload ----
            int runCores = g.run.runCores;
            g.ToHub();
            yield return Wait(0.3f);
            Check("Bank & Return adds the run's cores", Save.Data.cores == runCores, $"saved {Save.Data.cores}, run had {runCores}");
            Check("save file written", File.Exists(Save.FilePath));
            Save.Data = new SaveData(); Save.Load();
            Check("progress survives a reload (the browser version lost it)", Save.Data.cores == runCores, "reloaded cores=" + Save.Data.cores);
            g.ui.RefreshHub();

            // ---- Data Chest ----
            if (Save.Data.cores < Tuning.ChestCost) { Log($"only {Save.Data.cores} cores; topping up to {Tuning.ChestCost} so the chest can be tested"); Save.Data.cores = Tuning.ChestCost; g.ui.RefreshHub(); }
            int before = Save.Data.cores;
            g.OpenChest();
            string perk = g.LastChest;
            Check("Data Chest costs 20 cores and grants a perk", Save.Data.cores == before - Tuning.ChestCost && perk != null && Save.Perk(perk) == 1, $"perk {perk}, cores {before} -> {Save.Data.cores}");
            Save.Data = new SaveData(); Save.Load();
            Check("perk is saved", perk != null && Save.Perk(perk) == 1);
            g.ui.RefreshHub();
            yield return Wait(0.3f);
            yield return Shot("06_chest");

            // ---- perk applies in a new run ----
            g.StartRun();
            yield return Wait(0.3f);
            var s = g.run.stats; var pl = g.run.player;
            bool applied = perk switch
            {
                "p_dmg" => Mathf.Approximately(s.damage, 2), "p_hp" => Mathf.Approximately(pl.maxhp, 120), "p_speed" => Mathf.Approximately(pl.speed, 183),
                "p_luck" => Save.Perk("p_luck") == 1, "u_light" => s.lightningLvl == 1, "u_orb" => s.orbCount == 1 && g.run.orbs.Count == 1, "u_pulse" => s.pulseLvl == 1, _ => false,
            };
            Check("the chest perk applies in the next run", applied, perk);

            // ---- pause ----
            yield return Wait(2f);
            g.Pause();
            float t0 = g.run.runTime;
            yield return Wait(1f);
            Check("pause stops the game clock", g.state == Game.State.Pause && Mathf.Approximately(g.run.runTime, t0));
            yield return Shot("07_pause");
            g.Resume();
            Check("resume", g.state == Game.State.Play);

            // ---- death ----
            Run.GodMode = false;
            yield return Wait(1f);
            int deathCores = Save.Data.cores;
            g.run.runCores += 3; int carried = g.run.runCores;
            g.run.iFrames = 0; g.run.DamagePlayer(99999);
            yield return Wait(0.3f);
            Check("dying shows SIGNAL LOST", g.state == Game.State.Over && g.ui.over.activeSelf);
            Check("dying banks the run's cores", Save.Data.cores == deathCores + carried, $"{deathCores} + {carried} = {Save.Data.cores}");
            yield return Shot("08_over");
            g.ToHub();
            yield return Wait(0.3f);
            g.ui.ShowSettings(g.ui.hub);
            yield return Wait(0.3f);
            yield return Shot("09_settings");
            g.ui.CloseSettings();

            // ---- codex ("VIEW UPGRADES") ----
            g.ui.ShowCodex();
            yield return Wait(0.3f);
            Check("codex lists all 13 weapons and 13 passives", g.ui.CodexOpen && g.ui.CodexWeapons == 13 && g.ui.CodexPassives == 13, $"{g.ui.CodexWeapons} weapons, {g.ui.CodexPassives} passives");
            yield return Shot("10_codex");
            g.ui.ScrollCodex(5000);
            yield return Wait(0.2f);
            yield return Shot("11_codex_cheatsheet");
            g.ui.CloseCodex();
            Check("codex closes", !g.ui.CodexOpen);

            yield return WeaponPass();
            yield return DevModePass();
            yield return SectorPass();

            // ---- performance ----
            if (frameMs.Count > 0)
            {
                frameMs.Sort();
                float avg = 0; foreach (var f in frameMs) avg += f; avg /= frameMs.Count;
                Log($"frame time while playing (hidden, x{speed} speed, no vsync cap): avg {avg:0.0} ms, 95th percentile {frameMs[(int)(frameMs.Count * 0.95f)]:0.0} ms over {frameMs.Count} frames");
            }
            Finish();
        }

        static readonly string[] WeaponIds = { "proj", "lightning", "pulse", "orb", "blade", "wisp", "frost", "mine", "beam", "scatter", "disc", "turret", "hole" };
        static readonly string[] NewWeapons = { "blade", "wisp", "frost", "mine", "beam", "scatter", "disc", "turret", "hole" };

        UpgradeDef Up(string id) => g.run.Upgrades.Find(u => u.id == id);

        void SpawnRing(Run r, int n, float rad)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n; r.MakeEnemy("hulk", r.player.x + Mathf.Cos(a) * rad, r.player.y + Mathf.Sin(a) * rad);
                var e = r.enemies[r.enemies.Count - 1]; e.hp = e.maxhp = 400; // tough enough to walk all the way in, so contact weapons (mines, small black holes) get a turn
            }
        }

        IEnumerator FeedEnemies(Run r, float gameSeconds)
        {
            float t0 = r.runTime, next = 0;
            while (r.runTime - t0 < gameSeconds && g.state != Game.State.Over && g.run == r)
            {
                int real = 0; foreach (var e in r.enemies) if (!e.isProjectile) real++;
                if (r.runTime >= next && real < 60) { SpawnRing(r, 12, 140 + Random.value * 80); next = r.runTime + 1.2f; }
                yield return null;
            }
        }

        /// <summary>Every one of the 13 weapons must actually damage enemies, before and after evolving.</summary>
        IEnumerator WeaponPass()
        {
            Log("---- weapon pass: all 13 weapons ----");
            Run.GodMode = true; autoPick = true; holdStill = true;
            g.StartSectorForTest(0);
            yield return Wait(0.3f);
            var r = g.run;
            foreach (var id in WeaponIds) if (id != "proj") Up(id).apply();
            bool all = true; foreach (var id in WeaponIds) if (r.WeaponLevel(id) <= 0) all = false;
            Check("all 13 weapons equipped at once", all);
            yield return FeedEnemies(r, 25);
            foreach (var id in WeaponIds)
            {
                r.dmgBy.TryGetValue(id, out var d);
                Check($"weapon deals damage: {Up(id).name}", d > 0, $"{d:0} damage in 25 s");
            }
            yield return Shot("12_all_weapons");

            // evolve the 9 later weapons (level 6) and check they still hit
            var before = new Dictionary<string, float>(r.dmgBy);
            foreach (var id in NewWeapons)
            {
                var u = Up(id); int guard = 0;
                while (r.WeaponLevel(id) < Tuning.EvoNew && guard++ < 10) u.apply();
                string lvl = u.lvl();
                Check($"{u.name} evolves at level 6", r.WeaponLevel(id) >= Tuning.EvoNew && lvl.StartsWith(EvoName(id)), lvl);
            }
            yield return FeedEnemies(r, 15);
            foreach (var id in NewWeapons)
            {
                r.dmgBy.TryGetValue(id, out var d); before.TryGetValue(id, out var b0);
                Check($"evolved {Up(id).name} deals damage", d > b0, $"+{d - b0:0}");
            }
            yield return Shot("13_all_weapons_evolved");
            Log($"weapon pass: {r.kills} kills, {r.enemies.Count} enemies alive, mesh vertices {g.neon.VertexCount}");
            holdStill = false;
            g.ToHub();
            yield return Wait(0.3f);
        }

        static string EvoName(string id) => id switch
        {
            "blade" => "Ronin Halo", "wisp" => "Spirit Swarm", "frost" => "Absolute Zero", "mine" => "Cluster Field", "beam" => "Prism Storm",
            "scatter" => "Flak Cannon", "disc" => "Storm Discs", "turret" => "War Platform", "hole" => "Event Horizon", _ => "?",
        };

        IEnumerator DevModePass()
        {
            Log("---- Dev Mode ----");
            autoPick = false;
            g.StartHardMode();
            yield return Wait(0.3f);
            Check("Dev Mode starts at Sector 6 (Crimson Wound) with 1300 cores and 25 level-ups", g.levelIndex == 5 && g.run.LV.name == "Crimson Wound"
                && g.run.runCores == 1300 && g.run.pendingLevelUps == 25 && g.state == Game.State.LevelUp && g.run.level == 26,
                $"sector {g.levelIndex + 1}, cores {g.run.runCores}, pending {g.run.pendingLevelUps}, state {g.state}");
            yield return Shot("14_devmode_levelup");
            autoPick = true;
            yield return WaitUntil(() => g.state == Game.State.Play && g.run.pendingLevelUps == 0, 30);
            int total = 0; foreach (var kv in g.run.pickCounts) total += kv.Value;
            Check("Dev Mode: all 25 level-ups picked, then play continues", g.state == Game.State.Play && total >= 25, $"{total} picks");
            yield return Wait(3f);
            yield return Shot("15_devmode_play");
            g.ToHub();
            yield return Wait(0.3f);
        }

        /// <summary>Kit for the boss pass, so each fight is quick: strong evolved bolts, Tesla Storm, Overclock maxed.</summary>
        void Kit(Run r)
        {
            r.stats.damage += 30;
            for (int i = 0; i < 4; i++) Up("proj").apply();
            for (int i = 0; i < 5; i++) Up("lightning").apply();
            for (int i = 0; i < 7; i++) Up("cdr").apply();
        }

        /// <summary>Sectors 2-10 with God Mode: nodes broken, boss spawns, shows its attacks, takes damage, dies, the exit works, next sector.</summary>
        IEnumerator SectorPass()
        {
            Log("---- sectors 2-10 (God Mode) ----");
            swing = false;
            Run.GodMode = true; autoPick = true; holdStill = false;
            g.StartSectorForTest(1);
            yield return Wait(0.3f);
            Kit(g.run);
            for (int i = 1; i < Levels.All.Length; i++)
            {
                var r = g.run; var lv = Levels.All[i]; string tag = $"S{i + 1} {lv.name}";
                Check($"{tag}: sector starts", (g.state == Game.State.Play || g.state == Game.State.LevelUp) && r.levelIndex == i && r.LV == lv, $"state {g.state}, sector {r.levelIndex + 1}");
                foreach (var n in r.nodes) n.hp = 0; // node hunting is covered by the full Sector 1 run
                yield return WaitUntil(() => r.boss != null, 15);
                var b = r.boss;
                Check($"{tag}: boss {lv.bossKind} spawns with {lv.bossHp} HP", b != null && b.kind == lv.bossKind && Mathf.Approximately(b.maxhp, lv.bossHp));
                if (b == null) { Log("  no boss, stopping the sector pass"); yield break; }

                // watch its attacks for 8 s while it cannot be hurt, and take the boss screenshot
                Run.TestBossInvulnerable = true;
                float t0 = r.runTime; bool mech = false, shot = false, moved = false; int spits = 0; float coreHit = 0;
                while (r.runTime - t0 < 8 && r.boss == b)
                {
                    foreach (var e in r.enemies) if (e.isProjectile) spits++;
                    foreach (var c in b.cores) if (c.dead || c.hp < c.maxhp) coreHit++;
                    mech |= b.kind switch
                    {
                        "twin" => spits > 0, "warden" => b.beams.Count > 0, "reaver" => b.charge > 0, "nexus" => b.phase != 0,
                        "hivemind" => b.cores.Count == 3 && coreHit > 0, "architect" => b.walls.Count > 0, "mirror" => b.clones.Count > 0,
                        "devourer" => b.growth > 0.1f && b.r > 70, "omega" => b.phase != 0, _ => spits > 0,
                    };
                    if (!moved && r.runTime - t0 > 6.3f) { moved = true; r.player.x = b.x; r.player.y = Mathf.Min(Tuning.WorldH - 20, b.y + 170); } // test only: put the boss in frame for its photo
                    if (!shot && r.runTime - t0 > 6.6f) { shot = true; yield return Shot($"boss_{i + 1:00}_{b.kind}"); }
                    yield return null;
                }
                Check($"{tag}: {b.kind} attack seen ({MechName(b.kind)})", mech);
                Run.TestBossInvulnerable = false;

                yield return WaitUntil(() => r.boss == null || r.boss.hp < r.boss.maxhp, 60);
                Check($"{tag}: boss takes damage", r.boss == null || r.boss.hp < r.boss.maxhp, r.boss != null ? $"{r.boss.hp:0}/{r.boss.maxhp:0}" : "already down");
                int coresBefore = r.runCores; float fightStart = r.runTime;
                yield return WaitUntil(() => r.phase == "escape", 420); // the Devourer can take 3-4 min: its bombers soak up the auto-aimed shots
                Check($"{tag}: boss destroyed, paid {lv.coreReward} cores", r.phase == "escape" && r.runCores >= coresBefore + lv.coreReward, $"fight {r.runTime - fightStart:0}s, level {r.level}");
                yield return WaitUntil(() => g.state == Game.State.Win, 90);
                bool last = i == Levels.All.Length - 1;
                Check($"{tag}: exit reached, win screen", g.state == Game.State.Win && g.ui.win.activeSelf);
                if (!last)
                {
                    Check($"{tag}: NEXT SECTOR offered", g.ui.NextShown);
                    g.NextSector();
                    yield return Wait(1.5f);
                    Check($"{tag}: build carries into sector {i + 2}", g.run != r && g.run.stats.evoProj && g.run.level == r.level, $"level {g.run.level}");
                }
                else
                {
                    Check("final sector: BREACH SEALED, no next sector", g.ui.WinTitle == "BREACH SEALED" && !g.ui.NextShown, g.ui.WinTitle);
                    yield return Shot("16_breach_sealed");
                }
            }
            Run.GodMode = false;
            g.ToHub();
            yield return Wait(0.3f);
        }

        static string MechName(string k) => k switch
        {
            "twin" => "pinwheel spirals", "warden" => "laser sweep", "reaver" => "charge lunge", "nexus" => "phase change",
            "hivemind" => "3 satellite cores", "architect" => "walls", "mirror" => "clones", "devourer" => "grows", "omega" => "phase change", _ => "shots",
        };

        IEnumerator Wait(float t) { float e = 0; while (e < t) { e += Time.unscaledDeltaTime; yield return null; } }

        /// <summary>Waits (in game seconds) until cond is true, the run dies, or the timeout passes.</summary>
        IEnumerator WaitUntil(System.Func<bool> cond, float gameSeconds)
        {
            float e = 0, lastLog = 0;
            while (!cond() && e < gameSeconds)
            {
                e += Time.deltaTime;
                if (e - lastLog > 20 && g.run != null) { lastLog = e; Log($"  ... {g.run.runTime:0}s level {g.run.level} kills {g.run.kills} hp {g.run.player.hp:0} phase {g.run.phase} state {g.state}" + (g.run.boss != null ? $" boss {g.run.boss.hp:0}/{g.run.boss.maxhp:0}" : "")); }
                if (g.state == Game.State.Over && !cond()) { Log("  run ended in death while waiting"); break; }
                yield return null;
            }
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            g.cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(SW, SH, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, SW, SH), 0, 0); t.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG());
            Destroy(t);
            Log("shot " + name);
        }

        void Finish()
        {
            lastProgress = float.MaxValue;
            log.Add($"RESULT: {passed} passed, {failed} failed, {errors} errors logged");
            File.WriteAllLines(Path.Combine(dir, "autotest_log.txt"), log);
            Application.Quit(failed > 0 || errors > 0 ? 1 : 0);
        }
    }
}
