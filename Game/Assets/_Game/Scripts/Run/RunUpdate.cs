using System.Collections.Generic;
using UnityEngine;
using Rnd = UnityEngine.Random;

namespace NeonBreach
{
    public partial class Run
    {
        /// <summary>One simulation step (the browser's update(dt)). dt is already clamped to 0.05 by the caller.</summary>
        public void Update(float dt)
        {
            runTime += dt; snapUsed = 0;
            // ---- movement ----
            var mv = GameInput.Move;
            float dx = mv.x, dy = mv.y;
            bool moving = Mathf.Abs(dx) > 0.05f || Mathf.Abs(dy) > 0.05f;
            if (moving) moveAng = Mathf.Atan2(dy, dx);
            if (dashTime > 0)
            {
                player.x += dashDir.x * Tuning.DashSpeed * dt; player.y += dashDir.y * Tuning.DashSpeed * dt; dashTime -= dt;
                moveAng = Mathf.Atan2(dashDir.y, dashDir.x); trail.Add(new TrailDot { x = player.x, y = player.y, life = 0.3f }); Burst(player.x, player.y, LV.accent, 1);
            }
            else
            {
                float mag = Mathf.Sqrt(dx * dx + dy * dy), m = mag > 0 ? mag : 1;
                float analog = GameInput.UsingStick ? Mathf.Min(1, mag) : 1;
                player.x += dx / m * player.speed * analog * dt; player.y += dy / m * player.speed * analog * dt;
                if (moving && Rnd.value < 0.4f) trail.Add(new TrailDot { x = player.x, y = player.y, life = 0.22f });
            }
            player.x = Mathf.Clamp(player.x, player.r, Tuning.WorldW - player.r);
            player.y = Mathf.Clamp(player.y, player.r, Tuning.WorldH - player.r);
            if (dashCd > 0) dashCd -= dt; if (iFrames > 0) iFrames -= dt; if (hitFlash > 0) hitFlash -= dt;
            if (dmgVig > 0) dmgVig = Mathf.Max(0, dmgVig - dt * 3);
            if (shake > 0) shake = Mathf.Max(0, shake - dt * 40);
            foreach (var tr in trail) tr.life -= dt;
            if (GodMode) player.hp = player.maxhp; // DEV
            if (stats.regen > 0) { regenTimer -= dt; if (regenTimer <= 0) { regenTimer = 1; player.hp = Mathf.Min(player.maxhp, player.hp + stats.regen); } }

            camX = Mathf.Clamp(player.x - W / 2, 0, Mathf.Max(0, Tuning.WorldW - W));
            camY = Mathf.Clamp(player.y - H / 2, 0, Mathf.Max(0, Tuning.WorldH - H));

            // ---- spawning ----
            if (phase != "escape")
            {
                float rate = LV.spawnBase - Mathf.Min(0.6f, runTime * 0.010f); spawnTimer -= dt;
                if (phase == "boss") rate *= levelIndex == 0 ? 2.2f : 1.6f; // ease off the swarm during the boss
                int realCount = 0; foreach (var e in enemies) if (!e.isProjectile) realCount++;
                int cap = phase == "boss" ? Mathf.FloorToInt(Tuning.EnemyCap * 0.6f) : Tuning.EnemyCap;
                if (spawnTimer <= 0 && realCount < cap) { SpawnEnemy(); spawnTimer = rate; }
            }

            // ---- weapons ----
            fireTimer -= dt; if (fireTimer <= 0) { FireVolley(); fireTimer = Tuning.FireInterval * stats.cdr; }
            if (stats.lightningLvl > 0) { lightningTimer -= dt; if (lightningTimer <= 0) { FireLightning(); lightningTimer = (stats.evoLight ? 0.35f : Mathf.Max(0.5f, 1.3f - stats.lightningLvl * 0.1f)) * stats.cdr; } }
            if (stats.pulseLvl > 0) { pulseTimer -= dt; if (pulseTimer <= 0) { FirePulse(); pulseTimer = (stats.evoPulse ? 1.2f : Mathf.Max(1.4f, 3.0f - stats.pulseLvl * 0.25f)) * stats.cdr; } }
            if (stats.wispLvl > 0) { wispTimer -= dt; if (wispTimer <= 0) { FireWisp(); wispTimer = Mathf.Max(0.6f, 1.6f - stats.wispLvl * 0.12f) * stats.cdr; } }
            UpdateBlade(dt); UpdateWisps(dt); UpdateFrost(dt); UpdateMines(dt);
            UpdateLances(dt); UpdateScatter(dt); UpdateDiscs(dt); UpdateTurrets(dt); UpdateHoles(dt);
            foreach (var e in enemies) if (e.chill > 0) e.chill -= dt;

            // ---- defense drones ----
            src = "orb";
            foreach (var o in orbs)
            {
                o.ang += dt * 2.6f;
                o.x = player.x + Mathf.Cos(o.ang) * 104; o.y = player.y + Mathf.Sin(o.ang) * 104;
                if (o.shieldCd > 0) o.shieldCd -= dt;
                bool hasShield = o.shieldCd <= 0;
                foreach (var e in new List<Target>(AllTargets()))
                {
                    if (e.hp > 0 && Dist(e.x, e.y, o.x, o.y) < e.r + o.r && e.hitCd <= 0)
                    {
                        HurtEnemy(e, o.dmg, Pal.Drone); e.hitCd = 0.25f; Burst(o.x, o.y, Pal.Drone, 4);
                        CheckKill(e);
                    }
                }
                if (hasShield)
                {
                    foreach (var e in enemies)
                    {
                        if (e.isProjectile && e.hp > 0 && Dist(e.x, e.y, o.x, o.y) < e.r + o.r + 10)
                        {
                            e.hp = 0; Burst(o.x, o.y, Pal.Ice, 8);
                            o.shieldCd = Mathf.Max(1.0f, 2.6f - stats.projLevel * 0.12f) * stats.cdr * (stats.evoOrb ? 0.5f : 1); break;
                        }
                    }
                }
            }

            // ---- shielder aura ----
            bool anyShielder = false;
            foreach (var s in enemies) if (s.shields && s.hp > 0 && !s.isProjectile) { anyShielder = true; break; }
            foreach (var e in enemies)
            {
                if (e.isProjectile) continue;
                e.shielded = false;
                if (!anyShielder) continue;
                foreach (var s in enemies) if (s != e && s.shields && s.hp > 0 && !s.isProjectile && Dist(s.x, s.y, e.x, e.y) < 140) { e.shielded = true; break; }
            }

            // ---- enemies ----
            for (int i = 0; i < enemies.Count; i++)
            {
                var e = enemies[i];
                if (e.hitCd > 0) e.hitCd -= dt;
                if (e.isProjectile)
                {
                    e.x += e.vx * dt; e.y += e.vy * dt;
                    if (Dist(e.x, e.y, player.x, player.y) < e.r + player.r) { DamagePlayer(10); e.hp = 0; }
                    continue;
                }
                float a = Mathf.Atan2(player.y - e.y, player.x - e.x);
                float sp = e.speed * ((e.chill > 0 && !e.noSlow) ? 0.5f : 1);
                if (e.summoner)
                {
                    e.summonT -= dt;
                    if (e.summonT <= 0)
                    {
                        e.summonT = 3.5f; int real = 0; foreach (var x in enemies) if (!x.isProjectile) real++;
                        if (real < Tuning.EnemyCap) { float sa = Rnd.value * Mathf.PI * 2; MakeEnemy("skitterer", e.x + Mathf.Cos(sa) * 20, e.y + Mathf.Sin(sa) * 20); Burst(e.x, e.y, Pal.Bomber, 6); }
                    }
                }
                if (e.ranged)
                {
                    float d = Dist(player.x, player.y, e.x, e.y);
                    if (d > 240) { e.x += Mathf.Cos(a) * sp * dt; e.y += Mathf.Sin(a) * sp * dt; }
                    else if (d < 180) { e.x -= Mathf.Cos(a) * sp * dt; e.y -= Mathf.Sin(a) * sp * dt; }
                    e.shootTimer -= dt;
                    if (e.shootTimer <= 0)
                    {
                        if (d < 420) { e.shootTimer = 2.4f; Spit(e.x, e.y, a, 180); }
                        else e.shootTimer = 0.5f; // out of range: no cross-screen sniping
                    }
                }
                else { e.x += Mathf.Cos(a) * sp * dt; e.y += Mathf.Sin(a) * sp * dt; }
                if (Dist(e.x, e.y, player.x, player.y) < e.r + player.r && iFrames <= 0 && e.touchCd <= 0)
                {
                    float dmg = e.type switch { "juggernaut" => 22, "brute" => 18, "hulk" => 12, "shielder" => 10, "stalker" => 9, _ => 7 };
                    DamagePlayer(dmg); e.touchCd = 0.5f;
                }
                if (e.touchCd > 0) e.touchCd -= dt;
            }

            UpdateBoss(dt);

            // ---- bolts ----
            foreach (var b in bullets)
            {
                b.x += b.vx * dt; b.y += b.vy * dt; b.life -= dt;
                if (b.life <= 0) continue;
                foreach (var e in new List<Target>(AllTargets()))
                {
                    if (e.hp > 0 && Dist(e.x, e.y, b.x, b.y) < e.r + b.r)
                    {
                        if (b.pierce > 0) { b.hitSet ??= new HashSet<Target>(); if (b.hitSet.Contains(e)) continue; b.hitSet.Add(e); }
                        var (d, crit) = RollDmg(b.dmg); src = b.src;
                        HurtEnemy(e, d, crit ? Color.white : Pal.Ice); Burst(b.x, b.y, Pal.Ice, crit ? 7 : 4); if (crit) Sfx.Play("crit");
                        CheckKill(e);
                        if (b.pierce > 0) { b.pierce--; if (b.pierce < 0) b.life = 0; }
                        else { b.life = 0; break; }
                    }
                }
            }

            foreach (var p in pulses) { p.life -= dt; p.r += (p.max - p.r) * Mathf.Min(1, dt * 10); }
            foreach (var a in arcs) a.life -= dt;
            foreach (var f in floaters) { f.y += f.vy * dt; f.vy += 60 * dt; f.life -= dt; }

            // ---- pickups ----
            foreach (var pk in pickups)
            {
                float d = Dist(pk.x, pk.y, player.x, player.y);
                if (pk.vac) { float a = Mathf.Atan2(player.y - pk.y, player.x - pk.x); pk.x += Mathf.Cos(a) * 760 * dt; pk.y += Mathf.Sin(a) * 760 * dt; }
                if (d < player.r + pk.r + 4)
                {
                    pk.dead = true;
                    switch (pk.type)
                    {
                        case "health":
                            player.hp = Mathf.Min(player.maxhp, player.hp + player.maxhp * 0.25f);
                            FloatNum(player.x, player.y - player.r, Mathf.RoundToInt(player.maxhp * 0.25f).ToString(), Pal.Green, true); Burst(player.x, player.y, Pal.Green, 20); Sfx.Play("pickup"); break;
                        case "vacuum":
                            foreach (var g in gems) g.vac = true; Banner("XP VACUUM", LV.accent2); Burst(player.x, player.y, LV.accent2, 24); Sfx.Play("pickup"); break;
                        case "itemvac":
                            foreach (var p2 in pickups) if (p2.type == "health" || p2.type == "core") p2.vac = true;
                            Banner("ITEM VACUUM", Pal.Orange); Burst(player.x, player.y, Pal.Orange, 24); Sfx.Play("pickup"); break;
                        case "nuke": Detonate(); break;
                        case "core": runCores++; FloatNum(player.x, player.y - player.r, "+1", Pal.Gold, false); Burst(player.x, player.y, Pal.Gold, 10); Sfx.Play("gem"); break;
                    }
                }
            }
            pickups.RemoveAll(p => p.dead);

            // ---- XP gems ----
            foreach (var g in gems)
            {
                float d = Dist(g.x, g.y, player.x, player.y);
                if (g.vac || d < Tuning.GemMagnet * stats.magnet)
                {
                    float a = Mathf.Atan2(player.y - g.y, player.x - g.x), sp = g.vac ? 900 : 260;
                    g.x += Mathf.Cos(a) * sp * dt; g.y += Mathf.Sin(a) * sp * dt;
                }
                if (d < player.r + g.r)
                {
                    g.dead = true; Sfx.Play("gem"); xp += stats.xpGain;
                    if (xp >= xpNeeded) { level++; xp = 0; xpNeeded = Mathf.FloorToInt(xpNeeded * 1.6f + 2); Sfx.Play("levelup"); pendingLevelUps++; }
                }
            }

            // ---- data nodes: dormant until you are close, then they shoot back; break all 4 to wake the boss ----
            if (phase == "explore")
            {
                foreach (var nd in nodes)
                {
                    if (nd.dead) continue;
                    bool near = Dist(player.x, player.y, nd.x, nd.y) < Tuning.NodeRange;
                    nd.active = near;
                    if (near)
                    {
                        nd.shootTimer -= dt;
                        if (nd.shootTimer <= 0) { nd.shootTimer = 2.6f; Spit(nd.x, nd.y, Mathf.Atan2(player.y - nd.y, player.x - nd.x), 160, 7); }
                    }
                    else if (nd.shootTimer < 0.4f) nd.shootTimer = 0.8f; // no instant shot when you come back into range
                    if (nd.hp <= 0)
                    {
                        nd.dead = true; Burst(nd.x, nd.y, LV.accent2, 40); AddShake(6); Sfx.Play("bossDie");
                        int done = 0; foreach (var n in nodes) if (n.dead) done++;
                        if (done < 4) OnObjective?.Invoke($"Destroy the 4 data nodes  ({done}/4)");
                    }
                }
                int dn = 0; foreach (var n in nodes) if (n.dead) dn++;
                if (dn >= 4 && bossPending <= 0 && boss == null)
                {
                    bossPending = 1.6f; // brief telegraph at the centre before the boss appears
                    OnObjective?.Invoke("CORE SIGNATURE DETECTED: centre of the map"); Banner("SOMETHING AWAKENS", Pal.Red);
                }
            }
            if (bossPending > 0)
            {
                bossPending -= dt; AddShake(1);
                if (bossPending <= 0) { phase = "boss"; SpawnBoss(); OnObjective?.Invoke("BOSS ENGAGED: destroy it"); }
            }

            if (phase == "escape" && Dist(objective.x, objective.y, player.x, player.y) < objectiveR + player.r + 6) { won = true; OnWin?.Invoke(); }

            foreach (var p in particles) { p.x += p.vx * dt; p.y += p.vy * dt; p.life -= dt; }

            enemies.RemoveAll(e => e.hp <= 0); bullets.RemoveAll(b => b.life <= 0); gems.RemoveAll(g => g.dead);
            particles.RemoveAll(p => p.life <= 0); floaters.RemoveAll(f => f.life <= 0); arcs.RemoveAll(a => a.life <= 0);
            pulses.RemoveAll(p => p.life <= 0); trail.RemoveAll(t => t.life <= 0);

            if (player.hp <= 0 && !gameOver && !won) { gameOver = true; OnDeath?.Invoke(); }
            else if (pendingLevelUps > 0 && !won && !gameOver) OnLevelUp?.Invoke();
        }

        /// <summary>Things that keep moving while the game is paused or a menu is up: floating numbers fade, etc. (none for now).</summary>
        static float Dist(float x1, float y1, float x2, float y2) { float a = x1 - x2, b = y1 - y2; return Mathf.Sqrt(a * a + b * b); }
    }
}
