using UnityEngine;
using Rnd = UnityEngine.Random;

namespace NeonBreach
{
    /// <summary>
    /// All 10 bosses, ported 1:1 from the browser game (spawnBoss / updateBoss / updateBeams in index.html):
    /// core (radial burst), twin (pinwheel spirals), warden (laser sweeps), reaver (shotgun + charge),
    /// nexus (4 phases), hivemind (3 shield cores that revive), architect (walls), mirror (clones),
    /// devourer (grows, summons bombers), omega (5 phases). Drawing is in RunDraw.cs.
    /// </summary>
    public partial class Run
    {
        void SpawnBoss()
        {
            string k = LV.bossKind ?? "core";
            float bigR = (k == "omega" || k == "devourer") ? 70 : (k == "nexus" || k == "architect" || k == "mirror") ? 62 : k == "reaver" ? 50 : 48;
            boss = new Boss { x = objective.x, y = objective.y - 40, r = bigR, hp = LV.bossHp, maxhp = LV.bossHp, shootTimer = 1.4f, kind = k };
            // Hivemind: 3 linked satellite cores that must be broken
            if (k == "hivemind")
                for (int i = 0; i < 3; i++)
                {
                    float a = i * (Mathf.PI * 2 / 3);
                    boss.cores.Add(new BossCore { ang = a, x = boss.x + Mathf.Cos(a) * 120, y = boss.y + Mathf.Sin(a) * 120, r = 26, hp = LV.bossHp * 0.34f, maxhp = LV.bossHp * 0.34f });
                }
            Banner((BossNames.TryGetValue(k, out var n) ? n : "BOSS") + " AWAKENS", LV.wall);
            Sfx.Play("bossWake"); OnBossWake?.Invoke();
        }

        void BossShoot(int n, float speed, float spin, float r = 7)
        {
            for (int i = 0; i < n; i++) Spit(boss.x, boss.y, i / (float)n * Mathf.PI * 2 + spin, speed, r);
            Sfx.Play("bossFire");
        }

        void BossAimed(int n, float spread, float speed)
        {
            float a0 = Mathf.Atan2(player.y - boss.y, player.x - boss.x);
            for (int i = 0; i < n; i++) Spit(boss.x, boss.y, a0 + (i / (float)(n - 1 == 0 ? 1 : n - 1) - 0.5f) * spread, speed, 7);
            Sfx.Play("bossFire");
        }

        void FireBeam(float angle, float life) => boss.beams.Add(new BossBeam { ang = angle, life = life, max = life, r = Mathf.Max(W, H) });

        void UpdateBeams(float dt)
        {
            if (boss == null) return;
            foreach (var bm in boss.beams)
            {
                bm.life -= dt;
                // damage if the player is near the beam line, in front of the boss, after the 0.35 s telegraph
                float dx = player.x - boss.x, dy = player.y - boss.y, dist = Mathf.Sqrt(dx * dx + dy * dy);
                float da = Wrap(Mathf.Atan2(dy, dx) - bm.ang);
                float perp = Mathf.Abs(Mathf.Sin(da)) * dist;
                if (bm.life < bm.max - 0.35f && perp < 16 && Mathf.Cos(da) > 0)
                    if (iFrames <= 0 && boss.beamHitCd <= 0) { DamagePlayer(boss.kind == "nexus" ? 20 : 14); boss.beamHitCd = 0.4f; }
            }
            if (boss.beamHitCd > 0) boss.beamHitCd -= dt;
            boss.beams.RemoveAll(b => b.life <= 0);
        }

        static float TouchDamage(string k) => k switch
        {
            "core" => 11, "twin" => 15, "warden" => 16, "reaver" => 20, "nexus" => 24, "hivemind" => 20,
            "architect" => 22, "mirror" => 24, "devourer" => 28, "omega" => 30, _ => 20,
        };

        void UpdateBoss(float dt)
        {
            if (boss == null) return;
            boss.spin += dt * 1.4f;
            if (boss.hitCd > 0) boss.hitCd -= dt;
            string k = boss.kind;

            // movement (the reaver lunges; the others drift toward you)
            float chase = k == "twin" ? 40 : k == "nexus" ? 34 : k == "reaver" ? 30 : 26;
            float a = Mathf.Atan2(player.y - boss.y, player.x - boss.x);
            if (k == "reaver" && boss.charge > 0) { boss.x += Mathf.Cos(boss.chargeDir) * 420 * dt; boss.y += Mathf.Sin(boss.chargeDir) * 420 * dt; boss.charge -= dt; }
            else { boss.x += Mathf.Cos(a) * chase * dt; boss.y += Mathf.Sin(a) * chase * dt; }
            boss.x = Mathf.Clamp(boss.x, boss.r, Tuning.WorldW - boss.r); boss.y = Mathf.Clamp(boss.y, boss.r, Tuning.WorldH - boss.r);
            float bd = Dist(boss.x, boss.y, player.x, player.y);
            if (bd < boss.r + player.r && iFrames <= 0)
            {
                // deep inside the boss body = heavy rapid damage (can't camp its centre)
                if (bd < boss.r * 0.6f) { if (boss.coreCd <= 0) { DamagePlayer(k == "nexus" ? 40 : 32); boss.coreCd = 0.2f; } }
                else if (boss.touchCd <= 0) { DamagePlayer(TouchDamage(k)); boss.touchCd = 0.5f; }
            }
            if (boss.touchCd > 0) boss.touchCd -= dt;
            if (boss.coreCd > 0) boss.coreCd -= dt;

            boss.shootTimer -= dt;
            bool fire = boss.shootTimer <= 0;

            switch (k)
            {
                case "core": // gentler first boss: fewer, slower projectiles
                    if (fire) { boss.shootTimer = 1.9f; BossShoot(9, 120, boss.spin); }
                    break;

                case "twin": // alternating counter-rotating spiral arms (pinwheel)
                    if (fire) { boss.shootTimer = 0.5f; BossShoot(3, 150, boss.spin * 2.2f); BossShoot(3, 150, -boss.spin * 2.2f + Mathf.PI); }
                    break;

                case "warden": // sweeping laser beams plus a ring of shots
                    if (fire) { boss.shootTimer = 1.2f; BossShoot(8, 120, boss.spin); }
                    boss.beamTimer -= dt;
                    if (boss.beamTimer <= 0)
                    {
                        boss.beamTimer = 3.2f;
                        float b = Mathf.Atan2(player.y - boss.y, player.x - boss.x);
                        FireBeam(b, 1.6f); FireBeam(b + Mathf.PI, 1.6f); Banner("BEAM SWEEP", Pal.BeamWarn); Sfx.Play("laser");
                    }
                    break;

                case "reaver": // aimed shotgun blasts + periodic charge lunge
                    if (fire) { boss.shootTimer = 1.3f; BossAimed(7, 0.9f, 200); }
                    boss.chargeCd -= dt;
                    if (boss.chargeCd <= 0)
                    {
                        boss.chargeCd = 4.5f; boss.charge = 0.6f; boss.chargeDir = Mathf.Atan2(player.y - boss.y, player.x - boss.x);
                        AddShake(6); Banner("REAVER CHARGE", Pal.Charge); Sfx.Play("charge");
                    }
                    break;

                case "nexus": // phase cycling: spiral, lance, swarm, nova
                    boss.phaseTimer -= dt;
                    if (boss.phaseTimer <= 0)
                    {
                        boss.phase = (boss.phase + 1) % 4; boss.phaseTimer = 6;
                        Banner("NEXUS: " + new[] { "SPIRAL", "LANCE", "SWARM", "NOVA" }[boss.phase], Pal.Hole);
                    }
                    if (boss.phase == 0) { if (fire) { boss.shootTimer = 0.45f; BossShoot(4, 140, boss.spin * 2); BossShoot(4, 160, -boss.spin * 2.4f); } }
                    else if (boss.phase == 1) { boss.beamTimer -= dt; if (boss.beamTimer <= 0) { boss.beamTimer = 1.4f; TripleBeam(); } }
                    else if (boss.phase == 2) { boss.summonTimer -= dt; if (boss.summonTimer <= 0) { boss.summonTimer = 1.6f; Summon("stalker", "stalker", 80); } }
                    else { if (fire) { boss.shootTimer = 1.0f; BossShoot(20, 120, boss.spin); BossShoot(20, 150, boss.spin + 0.15f); } }
                    break;

                case "hivemind": // 3 satellite cores orbit and revive each other; the core is shielded until they are down
                {
                    int alive = 0;
                    foreach (var c in boss.cores)
                    {
                        if (c.dead)
                        {
                            c.reviveT -= dt;
                            if (c.reviveT <= 0 && boss.cores.Exists(o => !o.dead)) { c.dead = false; c.hp = c.maxhp * 0.5f; Burst(c.x, c.y, Pal.Red, 20); }
                            continue;
                        }
                        alive++;
                        c.ang += dt * 0.8f; c.x = boss.x + Mathf.Cos(c.ang) * 120; c.y = boss.y + Mathf.Sin(c.ang) * 120;
                        if (fire) Spit(c.x, c.y, Mathf.Atan2(player.y - c.y, player.x - c.x), 150, 6);
                    }
                    if (fire) boss.shootTimer = 1.3f;
                    boss.coresAlive = alive;
                    break;
                }

                case "architect": // raises walls that box you in, plus aimed volleys
                    if (fire) { boss.shootTimer = 1.1f; BossAimed(5, 0.8f, 190); }
                    boss.wallTimer -= dt;
                    if (boss.wallTimer <= 0)
                    {
                        boss.wallTimer = 3.5f;
                        float wa = Rnd.value * Mathf.PI * 2, wd = 140 + Rnd.value * 80;
                        boss.walls.Add(new Wall { x = player.x + Mathf.Cos(wa) * wd, y = player.y + Mathf.Sin(wa) * wd, w = 90 + Rnd.value * 70, ang = Rnd.value * Mathf.PI, life = 6, build = 0.6f });
                        Banner("WALL RAISED", Pal.WallBanner);
                    }
                    foreach (var w in boss.walls)
                    {
                        w.life -= dt; if (w.build > 0) w.build -= dt;
                        if (w.build <= 0 && iFrames <= 0)
                        {
                            float dx = player.x - w.x, dy = player.y - w.y, ca = Mathf.Cos(-w.ang), sa = Mathf.Sin(-w.ang);
                            float lx = dx * ca - dy * sa, ly = dx * sa + dy * ca;
                            if (Mathf.Abs(lx) < w.w / 2 && Mathf.Abs(ly) < 10 + player.r && boss.wallHitCd <= 0) { DamagePlayer(12); boss.wallHitCd = 0.4f; }
                        }
                    }
                    if (boss.wallHitCd > 0) boss.wallHitCd -= dt;
                    boss.walls.RemoveAll(w => w.life <= 0);
                    break;

                case "mirror": // clones that chase and fire back, plus a spiral
                    if (fire) { boss.shootTimer = 0.6f; BossShoot(5, 150, boss.spin * 1.8f); }
                    boss.summonTimer -= dt;
                    if (boss.summonTimer <= 0 && boss.clones.Count < 3)
                    {
                        boss.summonTimer = 4;
                        float ca = Rnd.value * Mathf.PI * 2; boss.clones.Add(new Clone { x = boss.x + Mathf.Cos(ca) * 100, y = boss.y + Mathf.Sin(ca) * 100, fireT = 1.5f });
                        Banner("MIRROR CLONE", Pal.MirrorBanner);
                    }
                    foreach (var c in boss.clones)
                    {
                        float ca = Mathf.Atan2(player.y - c.y, player.x - c.x);
                        c.x += Mathf.Cos(ca) * 60 * dt; c.y += Mathf.Sin(ca) * 60 * dt; c.fireT -= dt;
                        if (c.fireT <= 0) { c.fireT = 1.8f; Spit(c.x, c.y, ca, 200, 6); }
                        if (Dist(c.x, c.y, player.x, player.y) < 14 + player.r && iFrames <= 0 && c.hitCd <= 0) { DamagePlayer(10); c.hitCd = 0.5f; }
                        if (c.hitCd > 0) c.hitCd -= dt;
                    }
                    break;

                case "devourer": // slowly grows over the fight; bigger = wider spreads. Summons bombers.
                    boss.growth = Mathf.Min(1.5f, boss.growth + dt * 0.02f);
                    boss.r = 70 * (1 + boss.growth * 0.3f);
                    if (fire) { boss.shootTimer = 0.9f; BossAimed(6 + Mathf.FloorToInt(boss.growth * 3), 1.0f, 180); }
                    boss.summonTimer -= dt;
                    if (boss.summonTimer <= 0) { boss.summonTimer = 3.5f; Summon("bomber", "bomber", 90); }
                    break;

                case "omega": // FINAL: cycles through every earlier mechanic, phase by phase
                    boss.phaseTimer -= dt;
                    if (boss.phaseTimer <= 0)
                    {
                        boss.phase = (boss.phase + 1) % 5; boss.phaseTimer = 7;
                        Banner("SINGULARITY: " + new[] { "RADIAL", "SPIRAL", "LANCE", "SWARM", "NOVA" }[boss.phase], Color.white);
                    }
                    if (boss.phase == 0) { if (fire) { boss.shootTimer = 1.0f; BossShoot(14, 130, boss.spin); } }
                    else if (boss.phase == 1) { if (fire) { boss.shootTimer = 0.4f; BossShoot(4, 150, boss.spin * 2.4f); BossShoot(4, 170, -boss.spin * 2.4f); } }
                    else if (boss.phase == 2) { boss.beamTimer -= dt; if (boss.beamTimer <= 0) { boss.beamTimer = 1.3f; TripleBeam(); } }
                    else if (boss.phase == 3) { boss.summonTimer -= dt; if (boss.summonTimer <= 0) { boss.summonTimer = 1.5f; Summon(null, null, 80); } }
                    else { if (fire) { boss.shootTimer = 1.0f; BossShoot(24, 120, boss.spin); BossShoot(24, 150, boss.spin + 0.13f); } }
                    break;
            }

            UpdateBeams(dt);
        }

        void TripleBeam()
        {
            float b = Mathf.Atan2(player.y - boss.y, player.x - boss.x);
            FireBeam(b, 1.3f); FireBeam(b + 2.1f, 1.3f); FireBeam(b - 2.1f, 1.3f);
            Sfx.Play("laser");
        }

        /// <summary>Two enemies near the boss. A null type means stalker or bomber at random (the Singularity's swarm).</summary>
        void Summon(string t1, string t2, float dist)
        {
            for (int i = 0; i < 2; i++)
            {
                float ang = Rnd.value * Mathf.PI * 2;
                string t = (i == 0 ? t1 : t2) ?? (Rnd.value < 0.5f ? "stalker" : "bomber");
                MakeEnemy(t, boss.x + Mathf.Cos(ang) * dist, boss.y + Mathf.Sin(ang) * dist);
            }
        }
    }
}
