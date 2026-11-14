using System.Collections.Generic;
using UnityEngine;
using Rnd = UnityEngine.Random;

namespace NeonBreach
{
    /// <summary>
    /// The 9 later weapons, ported 1:1 from the browser game (updateBlade .. updateHoles in index.html):
    /// Orbital Blade, Homing Wisps, Frost Field, Mine Layer, Beam Lance, Scatter Burst, Boomerang Disc,
    /// Turret Drone and Black Hole. Drawing is in RunDraw.cs, upgrade cards in Upgrades.cs.
    /// </summary>
    public partial class Run
    {
        public readonly List<Wisp> wisps = new();
        public readonly List<Mine> mines = new();
        public readonly List<Lance> lances = new();
        public readonly List<Disc> discs = new();
        public readonly List<Turret> turrets = new();
        public readonly List<Hole> holes = new();
        public float bladeAng, bladeX, bladeY, bladeReach; public bool bladeOn;
        float wispTimer, frostTimer, mineTimer, beamTimer, scatterTimer, discTimer, turretTimer, holeTimer;

        void ResetWeapons()
        {
            wisps.Clear(); mines.Clear(); lances.Clear(); discs.Clear(); turrets.Clear(); holes.Clear();
            bladeAng = 0; bladeOn = false;
            wispTimer = frostTimer = mineTimer = beamTimer = scatterTimer = discTimer = turretTimer = holeTimer = 0;
        }

        static Target Nearest(List<Target> t, float x, float y)
        {
            Target best = null; float bd = float.MaxValue;
            foreach (var e in t) { float d = Sq(e.x - x) + Sq(e.y - y); if (d < bd) { bd = d; best = e; } }
            return best;
        }

        static float Wrap(float a) { while (a > Mathf.PI) a -= 2 * Mathf.PI; while (a < -Mathf.PI) a += 2 * Mathf.PI; return a; }

        // ---- Orbital Blade: a sweeping arc around the player that damages what it passes ----
        void UpdateBlade(float dt)
        {
            if (stats.bladeLvl <= 0) return;
            src = "blade";
            bladeAng += dt * (2.4f + stats.bladeLvl * 0.3f);
            float reach = (54 + stats.bladeLvl * 8) * stats.area, dmg = 2 + stats.bladeLvl * 1.2f;
            float bx = player.x + Mathf.Cos(bladeAng) * reach, by = player.y + Mathf.Sin(bladeAng) * reach;
            foreach (var e in Snap())
            {
                // Fix: the browser never counted bladeCd down, so the blade could only ever hit each enemy once.
                if (e.bladeCd > 0) e.bladeCd -= dt;
                if (e.hp > 0 && Dist(e.x, e.y, bx, by) < e.r + 14 && e.bladeCd <= 0)
                {
                    var (d, crit) = RollDmg(dmg); HurtEnemy(e, d, crit ? Color.white : Pal.Blade); e.bladeCd = 0.3f;
                    CheckKill(e);
                }
            }
            bladeOn = true; bladeX = bx; bladeY = by; bladeReach = reach;
        }

        // ---- Homing Wisps: seekers fired on a timer that curve toward enemies ----
        void FireWisp()
        {
            if (AllTargets().Count == 0) return;
            int count = 1 + stats.wispLvl / 2;
            for (int i = 0; i < count; i++)
            {
                float a = Rnd.value * Mathf.PI * 2;
                for (int j = 0; j < 1 + (stats.evoWisp ? 2 : 0); j++)
                    wisps.Add(new Wisp { x = player.x, y = player.y, vx = Mathf.Cos(a) * 160, vy = Mathf.Sin(a) * 160, life = 2.6f, dmg = 2 + stats.wispLvl * 1.0f });
            }
        }

        void UpdateWisps(float dt)
        {
            if (wisps.Count == 0) return;
            src = "wisp";
            var T = Snap();
            foreach (var w in wisps)
            {
                w.life -= dt;
                Target best = null; float bd = float.MaxValue;
                foreach (var e in T) { if (e.hp <= 0) continue; float d = Sq(e.x - w.x) + Sq(e.y - w.y); if (d < bd) { bd = d; best = e; } }
                if (best != null)
                {
                    float a = Mathf.Atan2(best.y - w.y, best.x - w.x), cur = Mathf.Atan2(w.vy, w.vx);
                    float da = Wrap(a - cur);
                    float na = cur + Mathf.Sign(da) * Mathf.Min(Mathf.Abs(da), dt * 5); const float sp = 200;
                    w.vx = Mathf.Cos(na) * sp; w.vy = Mathf.Sin(na) * sp;
                }
                w.x += w.vx * dt; w.y += w.vy * dt;
                foreach (var e in T)
                {
                    if (e.hp > 0 && Dist(e.x, e.y, w.x, w.y) < e.r + 6)
                    {
                        var (d, crit) = RollDmg(w.dmg); HurtEnemy(e, d, crit ? Color.white : Pal.Wisp); w.life = 0; Burst(w.x, w.y, Pal.WispTrail, 5);
                        CheckKill(e); break;
                    }
                }
            }
            wisps.RemoveAll(w => w.life <= 0);
        }

        // ---- Frost Field: aura that slows nearby enemies, ticks small damage and slows enemy shots ----
        void UpdateFrost(float dt)
        {
            if (stats.frostLvl <= 0) return;
            src = "frost";
            float radius = (60 + stats.frostLvl * 16) * stats.area * (stats.evoFrost ? 1.5f : 1), dmg = (0.5f + stats.frostLvl * 0.4f) * (stats.evoFrost ? 1.8f : 1);
            frostTimer -= dt; bool tick = frostTimer <= 0; if (tick) frostTimer = 0.4f;
            foreach (var e in Snap())
            {
                if (e == boss) continue;
                float d = Dist(e.x, e.y, player.x, player.y);
                if (d < radius + e.r)
                {
                    if (e is Enemy en) en.chill = 0.5f;
                    if (tick) { HurtEnemy(e, dmg, Pal.Frost); CheckKill(e); }
                }
            }
            // slow enemy projectiles caught in the field (stronger at higher levels), restore on exit
            float slow = 1 - Mathf.Min(0.7f, 0.3f + stats.frostLvl * 0.08f);
            foreach (var e in enemies)
            {
                if (!e.isProjectile) continue;
                float d = Dist(e.x, e.y, player.x, player.y);
                if (d < radius) { if (!e.chilled) { e.vx *= slow; e.vy *= slow; e.chilled = true; } }
                else if (e.chilled) { e.vx /= slow; e.vy /= slow; e.chilled = false; }
            }
        }

        // ---- Mine Layer: drops proximity mines behind the player as they move ----
        void UpdateMines(float dt)
        {
            if (stats.mineLvl <= 0) return;
            src = "mine";
            mineTimer -= dt;
            if (mineTimer <= 0) { mineTimer = Mathf.Max(0.8f, 1.8f - stats.mineLvl * 0.13f); mines.Add(new Mine { x = player.x, y = player.y, arm = 0.4f, dmg = 3 + stats.mineLvl * 1.4f }); }
            var T = Snap();
            foreach (var m in mines)
            {
                if (m.arm > 0) { m.arm -= dt; continue; }
                foreach (var e in T)
                {
                    if (e.hp > 0 && Dist(e.x, e.y, m.x, m.y) < e.r + m.r + (stats.area - 1) * 20)
                    {
                        float rad = (46 + stats.mineLvl * 8) * stats.area; m.dead = true; Burst(m.x, m.y, Pal.Drone, 24); AddShake(4);
                        foreach (var e2 in T)
                        {
                            if (e2.hp > 0 && Dist(e2.x, e2.y, m.x, m.y) < rad + e2.r)
                            {
                                var (d, crit) = RollDmg(m.dmg); HurtEnemy(e2, d, crit ? Color.white : Pal.Ice);
                                CheckKill(e2);
                            }
                        }
                        break;
                    }
                }
            }
            mines.RemoveAll(m => m.dead);
        }

        // ---- Beam Lance: extends, sweeps around you like a radar arm, then retracts ----
        void UpdateLances(float dt)
        {
            if (stats.beamLvl <= 0) return;
            src = "beam";
            int evoBonus = stats.evoBeam ? 2 : 0; // Prism Storm: +2 beams
            beamTimer -= dt;
            if (beamTimer <= 0 && (lances.Count == 0 || lances.TrueForAll(b => b.done)))
            {
                beamTimer = Mathf.Max(0.7f, 1.7f - stats.beamLvl * 0.09f) * stats.cdr;
                lances.Clear();
                int count = 1 + stats.beamLvl / 2 + evoBonus;
                float sweep = Mathf.Min(Mathf.PI * 2, (Mathf.PI / 2) * (1 + (stats.beamLvl - 1) * 0.35f)) * (stats.evoBeam ? 1.4f : 1);
                var near = Nearest(AllTargets(), player.x, player.y);
                float startBase = near != null ? Mathf.Atan2(near.y - player.y, near.x - player.x) : moveAng;
                float dir = Rnd.value < 0.5f ? 1 : -1;
                for (int i = 0; i < count; i++)
                    lances.Add(new Lance { ang0 = startBase + i * (Mathf.PI * 2 / count) - sweep / 2, sweep = sweep, dir = dir, ang = startBase });
            }
            float maxReach = 180 + stats.beamLvl * 12, dmg = 2 + stats.beamLvl * 0.8f;
            float dur = 0.7f * Mathf.Max(0.5f, stats.cdr);
            var T = Snap();
            foreach (var bm in lances)
            {
                if (bm.done) continue;
                bm.t += dt;
                float ext = 0.18f * Mathf.Max(0.5f, stats.cdr), ret = ext, hold = dur - ext - ret, reach;
                if (bm.t < ext) reach = maxReach * (bm.t / ext);
                else if (bm.t < ext + hold) { reach = maxReach; float p = (bm.t - ext) / hold; bm.ang = bm.ang0 + bm.dir * bm.sweep * p; }
                else if (bm.t < dur) reach = maxReach * (1 - (bm.t - (ext + hold)) / ret);
                else { bm.done = true; continue; }
                bm.reach = reach;
                foreach (var e in T)
                {
                    if (e.hp <= 0) continue;
                    float dx = e.x - player.x, dy = e.y - player.y, dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > reach) continue;
                    float da = Wrap(Mathf.Atan2(dy, dx) - bm.ang);
                    if (Mathf.Cos(da) > 0 && Mathf.Abs(Mathf.Sin(da)) * dist < 14 + (stats.area - 1) * 8)
                    {
                        if (bm.lastHit.TryGetValue(e, out var until) && until > runTime) continue;
                        bm.lastHit[e] = runTime + 0.15f; // re-hittable as the beam sweeps (0.15 s per enemy)
                        var (d, crit) = RollDmg(dmg); HurtEnemy(e, d, crit ? Color.white : Pal.Ice);
                        CheckKill(e);
                    }
                }
            }
            if (lances.Count > 0 && lances.TrueForAll(b => b.done)) lances.Clear();
        }

        // ---- Scatter Burst: shotgun spread of short-range pellets at the nearest enemy ----
        void UpdateScatter(float dt)
        {
            if (stats.scatterLvl <= 0) return;
            scatterTimer -= dt;
            if (scatterTimer <= 0)
            {
                scatterTimer = Mathf.Max(0.5f, 1.2f - stats.scatterLvl * 0.08f) * stats.cdr;
                var best = Nearest(AllTargets(), player.x, player.y);
                float b = best != null ? Mathf.Atan2(best.y - player.y, best.x - player.x) : moveAng;
                int n = 3 + stats.scatterLvl + (stats.evoScatter ? 4 : 0); float spread = 0.5f + stats.scatterLvl * 0.05f + (stats.evoScatter ? 0.4f : 0);
                for (int i = 0; i < n; i++)
                {
                    float a = b + (i / (float)(n - 1) - 0.5f) * spread;
                    bullets.Add(new Bolt { x = player.x, y = player.y, vx = Mathf.Cos(a) * 520, vy = Mathf.Sin(a) * 520, ang = a, r = 4, life = 0.4f, dmg = 2 + stats.scatterLvl * 0.8f, src = "scatter" });
                }
            }
        }

        // ---- Boomerang Disc: glaives that fly out and return, hitting both ways ----
        void UpdateDiscs(float dt)
        {
            if (stats.discLvl <= 0) return;
            src = "disc";
            discTimer -= dt;
            if (discTimer <= 0)
            {
                discTimer = Mathf.Max(1.4f, 2.8f - stats.discLvl * 0.18f) * stats.cdr;
                int count = 1 + stats.discLvl / 2 + (stats.evoDisc ? 2 : 0);
                var best = Nearest(AllTargets(), player.x, player.y);
                float b = best != null ? Mathf.Atan2(best.y - player.y, best.x - player.x) : 0;
                for (int i = 0; i < count; i++)
                    discs.Add(new Disc { x = player.x, y = player.y, ang = b + i * (Mathf.PI * 2 / count), dmg = 2 + stats.discLvl * 0.7f });
            }
            float reach = 260 * stats.area;
            var T = Snap();
            foreach (var d in discs)
            {
                d.t += dt; d.spin += dt * 16;
                float progress = d.outward ? d.t / 0.6f : 1 - ((d.t - 0.6f) / 0.6f);
                float dist = reach * Mathf.Sin(Mathf.Min(1, progress) * Mathf.PI / 2);
                d.x = player.x + Mathf.Cos(d.ang) * dist; d.y = player.y + Mathf.Sin(d.ang) * dist;
                if (d.outward && d.t >= 0.6f) { d.outward = false; d.hitSet.Clear(); }
                if (!d.outward && d.t >= 1.2f) d.dead = true;
                foreach (var e in T)
                {
                    if (e.hp > 0 && !d.hitSet.Contains(e) && Dist(e.x, e.y, d.x, d.y) < e.r + 12)
                    {
                        d.hitSet.Add(e); var (dd, crit) = RollDmg(d.dmg); HurtEnemy(e, dd, crit ? Color.white : Pal.Ice); Burst(d.x, d.y, Pal.Ice, 3);
                        CheckKill(e);
                    }
                }
            }
            discs.RemoveAll(d => d.dead);
        }

        // ---- Turret Drone: stationary auto-turrets that fire for a few seconds ----
        void UpdateTurrets(float dt)
        {
            if (stats.turretLvl <= 0) return;
            int maxTurrets = 1 + stats.turretLvl / 2 + (stats.evoTurret ? 2 : 0); // War Platform +2
            turretTimer -= dt;
            if (turretTimer <= 0 && turrets.Count < maxTurrets)
            {
                turretTimer = Mathf.Max(2.5f, 5.0f - stats.turretLvl * 0.4f) * stats.cdr;
                float a = Rnd.value * Mathf.PI * 2, dist = 40 + Rnd.value * 40;
                turrets.Add(new Turret { x = player.x + Mathf.Cos(a) * dist, y = player.y + Mathf.Sin(a) * dist, life = 6 + stats.turretLvl * 0.6f, dmg = 2 + stats.turretLvl });
            }
            foreach (var tr in turrets)
            {
                tr.life -= dt; tr.fireT -= dt;
                if (tr.fireT <= 0)
                {
                    tr.fireT = 0.4f;
                    var best = Nearest(AllTargets(), tr.x, tr.y);
                    if (best != null)
                    {
                        float a = Mathf.Atan2(best.y - tr.y, best.x - tr.x);
                        bullets.Add(new Bolt { x = tr.x, y = tr.y, vx = Mathf.Cos(a) * 440, vy = Mathf.Sin(a) * 440, ang = a, r = 4, life = 1.2f, dmg = tr.dmg, src = "turret" });
                    }
                }
            }
            turrets.RemoveAll(tr => tr.life <= 0);
        }

        // ---- Black Hole: a singularity dropped at your feet that pulls enemies in and crushes them ----
        void UpdateHoles(float dt)
        {
            if (stats.holeLvl <= 0) return;
            src = "hole";
            holeTimer -= dt;
            if (holeTimer <= 0)
            {
                holeTimer = Mathf.Max(2.5f, 5.0f - stats.holeLvl * 0.35f) * stats.cdr;
                holes.Add(new Hole { x = player.x, y = player.y, life = 2.6f, r = (46 + stats.holeLvl * 9) * stats.area * (stats.evoHole ? 1.6f : 1),
                    dmg = (1 + stats.holeLvl * 0.5f) * (stats.evoHole ? 1.8f : 1), evo = stats.evoHole });
            }
            var T = Snap();
            foreach (var h in holes)
            {
                h.life -= dt; h.tick -= dt; bool doTick = h.tick <= 0; if (doTick) h.tick = 0.25f;
                foreach (var e in T)
                {
                    if (e == boss && !h.evo) continue; // only Event Horizon can hurt bosses
                    float d = Dist(e.x, e.y, h.x, h.y);
                    if (d < h.r)
                    {
                        if (e != boss) { float a = Mathf.Atan2(h.y - e.y, h.x - e.x), pull = Mathf.Min(120, h.r - d) * dt * 3.2f; e.x += Mathf.Cos(a) * pull; e.y += Mathf.Sin(a) * pull; }
                        if (doTick) { HurtEnemy(e, h.dmg, Pal.Hole); CheckKill(e); }
                    }
                }
            }
            holes.RemoveAll(h => h.life <= 0);
        }
    }
}
