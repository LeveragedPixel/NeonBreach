using System;
using System.Collections.Generic;
using UnityEngine;
using Rnd = UnityEngine.Random;

namespace NeonBreach
{
    /// <summary>
    /// One sector of play: the browser game's reset() / update() / weapons / boss / pickups, ported 1:1.
    /// Game space is pixels with y down. Drawing is in RunDraw.cs, upgrades in Upgrades.cs.
    /// </summary>
    public partial class Run
    {
        // ---- hooks to the screen layer (set by Game) ----
        public Action<string, Color> OnBanner;
        public Action<string> OnObjective;
        public Action OnLevelUp, OnWin, OnDeath;
        public Action<int> OnSectorBanner;

        // ---- state (names follow the browser code) ----
        public LevelDef LV;
        public int levelIndex;
        public Player player;
        public Stats stats;
        public readonly List<Enemy> enemies = new();
        public readonly List<Gem> gems = new();
        public readonly List<Bolt> bullets = new();
        public readonly List<Particle> particles = new();
        public readonly List<Orb> orbs = new();
        public readonly List<Floater> floaters = new();
        public readonly List<ArcFx> arcs = new();
        public readonly List<PulseFx> pulses = new();
        public readonly List<TrailDot> trail = new();
        public readonly List<Pickup> pickups = new();
        public Node[] nodes;
        public Boss boss;
        public Vector2 objective; public float objectiveR = 22;
        public string phase; // explore, boss, escape
        public float bossPending;

        public int kills, level, xpNeeded, runCores;
        public float xp;
        public float runTime; // seconds of play in this sector (the browser's performance.now()-startTime-pausedAccum)
        public bool gameOver, won;
        public float spawnTimer, fireTimer, lightningTimer, pulseTimer, regenTimer;
        public float dashCd, dashTime, iFrames, hitFlash, shake, dmgVig, moveAng;
        public Vector2 dashDir = new(1, 0);
        public float camX, camY;
        public float W = 1138, H = 640; // visible world size, set by the camera every frame
        public readonly Dictionary<string, int> pickCounts = new();
        public int pendingLevelUps; // level-ups earned but not yet picked (several gems in one frame)
        public float clock; // always-running time for animations (the browser's performance.now()/1000)

        public static bool GodMode; // DEV: blocks all damage (the hub's God Mode toggle)

        public Run(int levelIndex, int runCores)
        {
            this.levelIndex = levelIndex;
            this.runCores = runCores;
            LV = Levels.All[Mathf.Min(levelIndex, Levels.All.Length - 1)];
            BuildUpgrades();
        }

        // ================= reset() =================
        public void Reset()
        {
            player = new Player { x = 200, y = Tuning.WorldH / 2, r = Tuning.PlayerR, speed = Tuning.PlayerSpeed, hp = Tuning.PlayerMaxHp, maxhp = Tuning.PlayerMaxHp };
            enemies.Clear(); gems.Clear(); bullets.Clear(); particles.Clear(); orbs.Clear(); boss = null; floaters.Clear();
            arcs.Clear(); pulses.Clear(); trail.Clear(); pickups.Clear();
            kills = 0; runTime = 0; spawnTimer = 0; fireTimer = 0; gameOver = false; won = false;
            dashCd = 0; dashTime = 0; dashDir = new Vector2(1, 0); iFrames = 0; moveAng = 0;
            level = 1; xp = 0; xpNeeded = 8; shake = 0; hitFlash = 0; dmgVig = 0; pendingLevelUps = 0; pickCounts.Clear();
            stats = new Stats();
            lightningTimer = 0; pulseTimer = 0; regenTimer = 0;
            // permanent Data Chest perks
            stats.damage += Save.Perk("p_dmg");
            player.maxhp += Save.Perk("p_hp") * 20; player.hp = player.maxhp;
            player.speed += Save.Perk("p_speed") * 8;
            if (Save.Perk("u_light") > 0) stats.lightningLvl = 1;
            if (Save.Perk("u_pulse") > 0) stats.pulseLvl = 1;
            if (Save.Perk("u_orb") > 0) stats.orbCount = 1;
            // four nodes spread across the map quadrants: break all to unlock the boss
            float W_ = Tuning.WorldW, H_ = Tuning.WorldH, mx = W_ * 0.26f, my = H_ * 0.26f;
            nodes = new[]
            {
                MakeNode(mx, my), MakeNode(W_ - mx, my), MakeNode(mx, H_ - my), MakeNode(W_ - mx, H_ - my),
            };
            objective = new Vector2(W_ / 2, H_ / 2);
            bossPending = 0;
            phase = "explore";
            OnObjective?.Invoke("Destroy the 4 data nodes  (0/4)");
            if (stats.orbCount > 0 && orbs.Count == 0) AddOrb();
        }

        static Node MakeNode(float x, float y) => new Node { x = x, y = y, r = 24, hp = 22, maxhp = 22, shootTimer = 2 + Rnd.value * 2 };

        /// <summary>Carries the build into the next sector (the browser's startLevel(true)).</summary>
        public void CarryFrom(Run prev)
        {
            stats = prev.stats.Clone();
            player.maxhp = prev.player.maxhp; player.hp = prev.player.maxhp; player.speed = prev.player.speed;
            foreach (var kv in prev.pickCounts) pickCounts[kv.Key] = kv.Value;
            kills = prev.kills; level = prev.level; xpNeeded = prev.xpNeeded;
            orbs.Clear(); for (int i = 0; i < stats.orbCount; i++) AddOrb();
        }

        // ================= feedback =================
        public void AddShake(float a) { shake = Mathf.Min(18, shake + a); }

        public void FloatNum(float x, float y, string text, Color c, bool big)
        {
            if (floaters.Count > 160) floaters.RemoveAt(0);
            floaters.Add(new Floater { x = x, y = y - 10, vy = -38, life = 0.8f, text = text, color = c, big = big });
        }

        public void Burst(float x, float y, Color c, int n)
        {
            for (int i = 0; i < n; i++)
            {
                if (particles.Count > 1400) particles.RemoveAt(0);
                float a = Rnd.value * Mathf.PI * 2, s = 40 + Rnd.value * 120;
                particles.Add(new Particle { x = x, y = y, vx = Mathf.Cos(a) * s, vy = Mathf.Sin(a) * s, life = 0.4f + Rnd.value * 0.3f, color = c });
            }
        }

        void Banner(string t, Color c) => OnBanner?.Invoke(t, c);

        public void DamagePlayer(float amt)
        {
            if (iFrames > 0) return;
            if (GodMode) return; // DEV
            if (stats.deflect > 0 && Rnd.value < stats.deflect) { FloatNum(player.x, player.y - player.r, "0", Pal.CyanLight, false); return; }
            if (stats.armor > 0) amt *= 1 - Mathf.Min(0.5f, stats.armor);
            Sfx.Play("hurt");
            player.hp -= amt; hitFlash = 0.18f; AddShake(Mathf.Min(10, amt * 0.5f + 2));
            dmgVig = Mathf.Min(0.9f, amt * 0.05f + 0.35f);
            FloatNum(player.x, player.y - player.r, Mathf.RoundToInt(amt).ToString(), Pal.Hurt, amt >= 8);
        }

        public void HurtEnemy(Target e, float amt, Color c)
        {
            if (e is Enemy en && en.shielded && !en.shields) amt *= 0.4f;
            e.hp -= amt;
            FloatNum(e.x, e.y - e.r, (Mathf.Round(amt * 10) / 10f).ToString("0.#"), c, false);
        }

        // ================= dash =================
        public void TryDash()
        {
            if (gameOver || won || dashCd > 0) return;
            var v = GameInput.Move;
            if (v == Vector2.zero) v = new Vector2(Mathf.Cos(moveAng), Mathf.Sin(moveAng));
            dashDir = v.normalized; dashTime = Tuning.DashDur; iFrames = Tuning.DashIFrames; dashCd = Tuning.DashCd;
            Sfx.Play("dash");
        }

        // ================= spawning =================
        void SpawnEnemy()
        {
            float ang = Rnd.value * Mathf.PI * 2, dist = Mathf.Max(W, H) * 0.7f;
            float x = Mathf.Clamp(player.x + Mathf.Cos(ang) * dist, 40, Tuning.WorldW - 40);
            float y = Mathf.Clamp(player.y + Mathf.Sin(ang) * dist, 40, Tuning.WorldH - 40);
            float t = runTime;
            var cand = new List<string>();
            foreach (var type in LV.roster)
            {
                switch (type)
                {
                    case "skitterer": cand.Add(type); cand.Add(type); cand.Add(type); break;
                    case "hulk": if (t > 10) cand.Add(type); break;
                    case "splitter": if (t > 40) { cand.Add(type); cand.Add(type); } break;
                    case "spitter": if (t > 25) { cand.Add(type); cand.Add(type); } break;
                    case "stalker": if (t > 55) cand.Add(type); break;
                    case "brute": if (t > 35) cand.Add(type); break;
                    case "weaver": if (t > 50) { cand.Add(type); cand.Add(type); } break;
                    // Fix: the browser version forgot these four, so they never spawned in Sectors 6-10.
                    case "shielder": if (t > 30) cand.Add(type); break;
                    case "bomber": if (t > 30) { cand.Add(type); cand.Add(type); } break;
                    case "summoner": if (t > 45) cand.Add(type); break;
                    case "juggernaut": if (t > 60) cand.Add(type); break;
                }
            }
            MakeEnemy(cand.Count > 0 ? cand[Rnd.Range(0, cand.Count)] : "skitterer", x, y);
        }

        public void MakeEnemy(string type, float x, float y)
        {
            float timeRamp = 1 + Mathf.Min(1f, runTime / 120f) * (levelIndex * 0.15f);
            float hm = LV.hpMult * timeRamp;
            var e = new Enemy { type = type, x = x, y = y };
            switch (type)
            {
                case "hulk": e.r = 20; e.speed = 34 + Rnd.value * 14; e.hp = 9; break;
                case "splitter": e.r = 15; e.speed = 46 + Rnd.value * 20; e.hp = 5; e.splits = true; break;
                case "spitter": e.r = 14; e.speed = 24 + Rnd.value * 10; e.hp = 4; e.shootTimer = 2 + Rnd.value * 2; e.ranged = true; break;
                case "stalker": e.r = 13; e.speed = 96 + Rnd.value * 30; e.hp = 6; break;
                case "brute": e.r = 26; e.speed = 42 + Rnd.value * 10; e.hp = 20; break;
                case "weaver": e.r = 12; e.speed = 70 + Rnd.value * 20; e.hp = 5; e.shootTimer = 1.5f + Rnd.value * 1.5f; e.ranged = true; break;
                case "shielder": e.r = 16; e.speed = 40 + Rnd.value * 12; e.hp = 10; e.shields = true; break;
                case "bomber": e.r = 15; e.speed = 60 + Rnd.value * 20; e.hp = 6; e.bomber = true; break;
                case "summoner": e.r = 17; e.speed = 30 + Rnd.value * 10; e.hp = 14; e.summonT = 2 + Rnd.value * 2; e.summoner = true; break;
                case "juggernaut": e.r = 30; e.speed = 26 + Rnd.value * 6; e.hp = 48; e.noSlow = true; break;
                default: e.type = "skitterer"; e.r = 12; e.speed = 52 + Rnd.value * 30; e.hp = 3; break;
            }
            e.hp = Mathf.Round(e.hp * hm); e.maxhp = e.hp;
            enemies.Add(e);
        }

        void SpawnSplitlings(float x, float y)
        {
            for (int i = 0; i < 2; i++)
            {
                float a = Rnd.value * Mathf.PI * 2;
                enemies.Add(new Enemy { type = "skitterer", x = x + Mathf.Cos(a) * 14, y = y + Mathf.Sin(a) * 14, r = 9, speed = 70 + Rnd.value * 30, hp = 2, maxhp = 2 });
            }
        }

        void Spit(float x, float y, float ang, float speed, float r = 6)
        {
            enemies.Add(new Enemy { type = "spit", x = x, y = y, r = r, hp = 1, vx = Mathf.Cos(ang) * speed, vy = Mathf.Sin(ang) * speed, isProjectile = true });
        }

        // ================= targets =================
        readonly List<Target> targetBuf = new();
        public List<Target> AllTargets()
        {
            targetBuf.Clear();
            foreach (var e in enemies) if (!e.isProjectile) targetBuf.Add(e);
            if (boss != null) targetBuf.Add(boss);
            if (phase == "explore" && nodes != null) foreach (var n in nodes) if (!n.dead) targetBuf.Add(n);
            return targetBuf;
        }

        (float dmg, bool crit) RollDmg(float b) => stats.crit > 0 && Rnd.value < stats.crit ? (b * 2, true) : (b, false);

        /// <summary>After a hit: finish the boss or the enemy if it is out of health.</summary>
        void CheckKill(Target t)
        {
            if (t == boss) { if (boss.hp <= 0) DefeatBoss(); }
            else if (t is Enemy e && e.hp <= 0) KillEnemy(e);
        }

        // ================= weapons =================
        void FireVolley()
        {
            Target best = null; float bd = float.MaxValue;
            foreach (var e in AllTargets()) { float d = Sq(e.x - player.x) + Sq(e.y - player.y); if (d < bd) { bd = d; best = e; } }
            if (best == null) return;
            float spd = Tuning.BoltSpeed * stats.projSpeed;
            float b = Mathf.Atan2(best.y - player.y, best.x - player.x); int n = stats.projectiles; const float spread = 0.26f;
            for (int i = 0; i < n; i++)
            {
                float off = n == 1 ? 0 : (i / (float)(n - 1) - 0.5f) * spread * (n - 1), a = b + off;
                bullets.Add(new Bolt { x = player.x, y = player.y, vx = Mathf.Cos(a) * spd, vy = Mathf.Sin(a) * spd, ang = a, r = stats.evoProj ? 7 : 5, life = Tuning.BoltLife, dmg = stats.damage, pierce = stats.evoProj ? 4 : 0 });
            }
            Sfx.Play("shoot");
        }

        void FireLightning()
        {
            var t = new List<Target>(AllTargets()); if (t.Count == 0) return;
            Target cur = null; float bd = float.MaxValue;
            foreach (var e in t) { float d = Sq(e.x - player.x) + Sq(e.y - player.y); if (d < bd) { bd = d; cur = e; } }
            if (cur == null || Mathf.Sqrt(bd) > Tuning.ChainRange + 120) return;
            int jumps = 1 + stats.lightningLvl + (stats.evoLight ? 4 : 0);
            float dmg = (2 + stats.lightningLvl * 1.0f) * (stats.evoLight ? 1.4f : 1);
            var hit = new HashSet<Target>(); float fx = player.x, fy = player.y;
            for (int j = 0; j <= jumps; j++)
            {
                if (cur == null) break; hit.Add(cur);
                arcs.Add(new ArcFx { x1 = fx, y1 = fy, x2 = cur.x, y2 = cur.y, life = 0.18f });
                HurtEnemy(cur, dmg, LV.accent2);
                CheckKill(cur);
                fx = cur.x; fy = cur.y; Target next = null; float nd = Tuning.ChainRange * Tuning.ChainRange;
                foreach (var e in t) { if (hit.Contains(e) || e.hp <= 0) continue; float d = Sq(e.x - cur.x) + Sq(e.y - cur.y); if (d < nd) { nd = d; next = e; } }
                cur = next;
            }
            Sfx.Play("lightning");
        }

        void FirePulse()
        {
            float radius = (70 + stats.pulseLvl * 22) * (stats.evoPulse ? 1.5f : 1) * stats.area, dmg = (3 + stats.pulseLvl * 1.5f) * (stats.evoPulse ? 1.6f : 1);
            pulses.Add(new PulseFx { x = player.x, y = player.y, r = 12, max = radius, life = 0.45f, dmg = dmg, evo = stats.evoPulse });
            foreach (var e in new List<Target>(AllTargets()))
            {
                float d = Mathf.Sqrt(Sq(e.x - player.x) + Sq(e.y - player.y));
                if (d < radius + e.r)
                {
                    HurtEnemy(e, dmg, Pal.PulseCol);
                    if (stats.evoPulse && e != boss) { float a = Mathf.Atan2(player.y - e.y, player.x - e.x); e.x += Mathf.Cos(a) * 40; e.y += Mathf.Sin(a) * 40; }
                    CheckKill(e);
                }
            }
            AddShake(stats.evoPulse ? 4 : 2);
            Sfx.Play("pulse");
        }

        public void AddOrb()
        {
            orbs.Add(new Orb { x = player.x, y = player.y, dmg = 1 + stats.projLevel * 0.5f });
            for (int i = 0; i < orbs.Count; i++) orbs[i].ang = i * (Mathf.PI * 2 / orbs.Count);
        }

        // ================= kills, drops =================
        void KillEnemy(Enemy e)
        {
            if (e.isProjectile) return;
            if (e.dead_) return; e.dead_ = true;
            kills++; gems.Add(new Gem { x = e.x, y = e.y }); Burst(e.x, e.y, new Color(1f, 0.48f, 0.31f), 8); Sfx.Play("hitEnemy");
            if (e.splits) SpawnSplitlings(e.x, e.y);
            if (e.bomber)
            {
                for (int i = 0; i < 10; i++) Spit(e.x, e.y, i / 10f * Mathf.PI * 2, 200);
                Burst(e.x, e.y, Pal.Bomber, 24); AddShake(4);
            }
            int luck = Save.Perk("p_luck") + stats.luck;
            float r = Rnd.value;
            if (r < 0.015f) pickups.Add(new Pickup { type = "health", x = e.x, y = e.y, r = 11 });
            else if (r < 0.025f) pickups.Add(new Pickup { type = "nuke", x = e.x, y = e.y, r = 12 });
            else if (r < 0.031f) pickups.Add(new Pickup { type = "vacuum", x = e.x, y = e.y, r = 11 });
            else if (r < 0.037f) pickups.Add(new Pickup { type = "itemvac", x = e.x, y = e.y, r = 11 });
            else if (r < 0.037f + 0.05f + luck * 0.02f) pickups.Add(new Pickup { type = "core", x = e.x, y = e.y, r = 9 });
        }

        void Detonate()
        {
            Banner("OVERLOAD", Pal.Red); AddShake(16);
            const float margin = 60;
            Burst(player.x, player.y, Color.white, 40);
            foreach (var e in new List<Enemy>(enemies))
            {
                if (e.isProjectile || e.hp <= 0) continue;
                if (e.x > camX - margin && e.x < camX + W + margin && e.y > camY - margin && e.y < camY + H + margin)
                {
                    e.hp = 0; e.dead_ = true; kills++; gems.Add(new Gem { x = e.x, y = e.y }); Burst(e.x, e.y, Color.white, 6);
                    if (e.splits) SpawnSplitlings(e.x, e.y);
                }
            }
            Sfx.Play("nuke");
        }

        // ================= boss =================
        static readonly Dictionary<string, string> BossNames = new()
        {
            { "core", "HIVE CORE" }, { "twin", "TWIN WARDENS" }, { "warden", "THE WARDEN" }, { "reaver", "THE REAVER" }, { "nexus", "THE NEXUS" },
            { "hivemind", "THE HIVEMIND" }, { "architect", "THE ARCHITECT" }, { "mirror", "THE MIRROR" }, { "devourer", "THE DEVOURER" }, { "omega", "THE SINGULARITY" },
        };

        public Action OnBossWake, OnBossDown;

        void SpawnBoss()
        {
            string k = LV.bossKind ?? "core";
            float bigR = (k == "omega" || k == "devourer") ? 70 : (k == "nexus" || k == "architect" || k == "mirror") ? 62 : k == "reaver" ? 50 : 48;
            boss = new Boss { x = objective.x, y = objective.y - 40, r = bigR, hp = LV.bossHp, maxhp = LV.bossHp, shootTimer = 1.4f, kind = k };
            Banner((BossNames.TryGetValue(k, out var n) ? n : "BOSS") + " AWAKENS", LV.wall);
            Sfx.Play("bossWake"); OnBossWake?.Invoke();
        }

        void BossShoot(int n, float speed, float spin, float r = 7)
        {
            for (int i = 0; i < n; i++) Spit(boss.x, boss.y, i / (float)n * Mathf.PI * 2 + spin, speed, r);
            Sfx.Play("bossFire");
        }

        void UpdateBoss(float dt)
        {
            if (boss == null) return;
            boss.spin += dt * 1.4f;
            if (boss.hitCd > 0) boss.hitCd -= dt;
            const float chase = 26; // Sector 1 boss drift speed
            float a = Mathf.Atan2(player.y - boss.y, player.x - boss.x);
            boss.x += Mathf.Cos(a) * chase * dt; boss.y += Mathf.Sin(a) * chase * dt;
            boss.x = Mathf.Clamp(boss.x, boss.r, Tuning.WorldW - boss.r); boss.y = Mathf.Clamp(boss.y, boss.r, Tuning.WorldH - boss.r);
            float bd = Mathf.Sqrt(Sq(boss.x - player.x) + Sq(boss.y - player.y));
            if (bd < boss.r + player.r && iFrames <= 0)
            {
                // deep inside the boss body = heavy rapid damage (can't camp its centre)
                if (bd < boss.r * 0.6f) { if (boss.coreCd <= 0) { DamagePlayer(32); boss.coreCd = 0.2f; } }
                else if (boss.touchCd <= 0) { DamagePlayer(11); boss.touchCd = 0.5f; }
            }
            if (boss.touchCd > 0) boss.touchCd -= dt;
            if (boss.coreCd > 0) boss.coreCd -= dt;
            boss.shootTimer -= dt;
            // HIVE CORE: radial burst (gentler first boss: fewer, slower projectiles)
            if (boss.shootTimer <= 0) { boss.shootTimer = 1.9f; BossShoot(9, 120, boss.spin); }
        }

        void DefeatBoss()
        {
            if (boss == null) return;
            Burst(boss.x, boss.y, LV.wall, 60); AddShake(16); Sfx.Play("bossDie");
            boss = null; phase = "escape";
            runCores += LV.coreReward; FloatNum(player.x, player.y - 30, "+" + LV.coreReward, Pal.Gold, true);
            OnObjective?.Invoke("Boss destroyed: reach the EXIT to escape");
            Banner("BOSS DESTROYED: ESCAPE!", Pal.Green);
            enemies.RemoveAll(e => e.isProjectile);
            OnBossDown?.Invoke();
        }

        static float Sq(float v) => v * v;
    }
}
