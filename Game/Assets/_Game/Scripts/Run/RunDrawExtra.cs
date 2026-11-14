using UnityEngine;

namespace NeonBreach
{
    /// <summary>Drawing for the 9 later weapons and all 10 bosses (the browser's draw(), ported shape by shape).</summary>
    public partial class Run
    {
        static readonly Vector2[] WispShape = { new(7, 0), new(0, 3), new(-2, 0), new(0, -3) };

        /// <summary>Frost aura, mines, wisps, blade, beam lances, discs, turrets, black holes.</summary>
        void DrawWeapons(Neon g, float t)
        {
            if (stats.frostLvl > 0)
            {
                float fr = (60 + stats.frostLvl * 16) * stats.area;
                g.Alpha = 0.05f; g.Circle(player.x, player.y, fr, Pal.Frost); // browser alpha 0.12; lower here because Unity blends in linear light, which makes thin overlays look much brighter
                g.Alpha = 0.3f; g.Ring(player.x, player.y, fr, 1.5f, Neon.Glow(Pal.Frost, 10)); g.Alpha = 1;
            }
            foreach (var m in mines)
            {
                bool armed = m.arm <= 0;
                g.Alpha = armed ? 0.7f + Mathf.Sin(t * 1000 / 120) * 0.3f : 0.4f;
                g.Poly(m.x, m.y, m.r, 3, t / 0.3f, armed ? Neon.Glow(Pal.Drone, 14) : Pal.MineDim, Color.white, armed ? 14 : 6);
            }
            g.Alpha = 1;
            foreach (var w in wisps)
            {
                g.Alpha = 0.4f; g.Circle(w.x - w.vx * 0.02f, w.y - w.vy * 0.02f, 3, Neon.Glow(Pal.WispTrail, 10)); g.Alpha = 1;
                float a = Mathf.Atan2(w.vy, w.vx);
                g.FillShape(w.x, w.y, a, WispShape, Neon.Glow(Pal.Wisp, 14));
                g.Circle(w.x + Mathf.Cos(a) * 2, w.y + Mathf.Sin(a) * 2, 1.6f, Color.white);
            }
            if (bladeOn && stats.bladeLvl > 0)
            {
                g.Alpha = 0.9f;
                g.Arc(player.x, player.y, bladeReach, 4, bladeAng - 0.5f, bladeAng + 0.5f, Neon.Glow(Pal.Blade, 16));
                g.Circle(bladeX, bladeY, 7, Neon.Glow(Pal.BladeTip, 16));
                g.Alpha = 1;
            }
            if (stats.beamLvl > 0)
                foreach (var bm in lances)
                {
                    if (bm.done || bm.reach <= 0) continue;
                    float ex = player.x + Mathf.Cos(bm.ang) * bm.reach, ey = player.y + Mathf.Sin(bm.ang) * bm.reach;
                    g.Alpha = 0.85f;
                    g.Line(player.x, player.y, ex, ey, 5 + (stats.area - 1) * 3, Neon.Glow(Pal.Ice, 14));
                    g.Line(player.x, player.y, ex, ey, 2, Color.white);
                    g.Circle(ex, ey, 4, Neon.Glow(Color.white, 8));
                    g.Alpha = 1;
                }
            foreach (var d in discs)
            {
                var dc = Neon.Glow(Pal.Ice, 12);
                g.Arc(d.x, d.y, 11, 3, d.spin + 0.4f, d.spin + Mathf.PI - 0.4f, dc);
                g.Arc(d.x, d.y, 11, 3, d.spin + Mathf.PI + 0.4f, d.spin + Mathf.PI * 2 - 0.4f, dc);
            }
            foreach (var tr in turrets)
            {
                g.Alpha = Mathf.Clamp01(tr.life);
                g.Poly(tr.x, tr.y, 10, 4, t / 0.3f, Pal.TurretIn, Pal.Drone, 12);
                g.Circle(tr.x, tr.y, 3, Neon.Glow(Pal.Ice, 8));
            }
            g.Alpha = 1;
            foreach (var h in holes)
            {
                float p = Mathf.Min(1, h.life);
                g.Alpha = 0.8f * Mathf.Max(0, p);
                g.RadialFill(h.x, h.y, h.r, Pal.Hole, Pal.Rgb(120, 50, 180, 0.4f), Pal.Rgb(10, 5, 18, 0));
                g.Circle(h.x, h.y, 8, Pal.HoleCore);
                g.Ring(h.x, h.y, h.r * (1 - p * 0.3f), 2, Neon.Glow(Pal.HoleRim, 18));
            }
            g.Alpha = 1;
        }

        /// <summary>Per-kind boss bodies, plus their laser beams, walls, clones and satellite cores.</summary>
        void DrawBoss(Neon g, float t)
        {
            float p = 0.6f + Mathf.Sin(t * 1000 / 200) * 0.15f;
            float x = boss.x, y = boss.y, r = boss.r, sp = boss.spin;
            // laser beams first, behind the boss: yellow telegraph, then the solid red beam
            foreach (var bm in boss.beams)
            {
                bool tel = bm.life > bm.max - 0.35f;
                g.Alpha = tel ? 0.3f + 0.3f * Mathf.Sin(t * 1000 / 60) : Mathf.Min(1, bm.life * 2);
                g.Line(x, y, x + Mathf.Cos(bm.ang) * bm.r, y + Mathf.Sin(bm.ang) * bm.r, tel ? 3 : 14, Neon.Glow(tel ? Pal.BeamWarn : Pal.BeamFire, 18));
            }
            g.Alpha = 1;
            switch (boss.kind)
            {
                case "twin": // two counter-rotating triangles
                    g.Poly(x, y, r, 3, sp * 2, Pal.Rgb(255, 60, 240, 0.12f + 0.1f * p), LV.wall, 24, 3);
                    g.Poly(x, y, r * 0.8f, 3, -sp * 2 + Mathf.PI, null, LV.accent2, 14, 3);
                    g.Poly(x, y, r * 0.35f, 6, sp, LV.wall, Pal.TwinIn, 14);
                    break;
                case "warden": // hexagon core with a rotating aiming ring
                    g.Poly(x, y, r, 6, sp * 0.4f, Pal.Rgb(60, 220, 120, 0.12f + 0.1f * p), LV.wall, 26, 3);
                    g.Alpha = 0.6f; g.Arc(x, y, r * 1.2f, 2, sp, sp + 2.2f, Neon.Glow(LV.accent2, 8)); g.Alpha = 1;
                    g.Poly(x, y, r * 0.4f, 6, -sp, LV.wall, Pal.WardenIn, 14);
                    break;
                case "reaver": // spiked diamond, flashes white while charging
                {
                    bool chg = boss.charge > 0;
                    g.Poly(x, y, r, 4, sp * 0.5f, chg ? new Color(1, 1, 1, 0.3f) : Pal.Rgb(255, 138, 46, 0.12f + 0.1f * p), chg ? Color.white : LV.wall, chg ? 34 : 26, 3);
                    g.Poly(x, y, r * 0.55f, 4, -sp * 0.8f + 0.7f, null, LV.accent2, 14, 3);
                    break;
                }
                case "hivemind": // central core + orbiting satellite cores linked by energy
                {
                    g.Alpha = 0.4f;
                    foreach (var c in boss.cores) if (!c.dead) g.Line(x, y, c.x, c.y, 2, LV.accent2);
                    g.Alpha = 1;
                    bool shielded = boss.cores.Exists(c => !c.dead);
                    g.Poly(x, y, r, 6, sp * 0.4f, Pal.Rgb(208, 48, 74, 0.14f + 0.1f * p), shielded ? Pal.CyanLight : LV.wall, 26, 3);
                    g.Poly(x, y, r * 0.4f, 6, -sp, null, LV.accent2, 14, 3);
                    foreach (var c in boss.cores)
                    {
                        if (c.dead) continue;
                        g.Poly(c.x, c.y, c.r, 6, -sp, Pal.Rgb(208, 48, 74, 0.2f), Pal.CoreArc, 16);
                        g.Arc(c.x, c.y, c.r + 4, 2, -Mathf.PI / 2, -Mathf.PI / 2 + Mathf.PI * 2 * Mathf.Clamp01(c.hp / c.maxhp), Neon.Glow(Pal.Red, 8));
                    }
                    break;
                }
                case "architect": // walls + a boxy core
                {
                    foreach (var w in boss.walls)
                    {
                        bool building = w.build > 0;
                        g.Alpha = building ? 0.4f : 0.9f;
                        var pts = new[] { new Vector2(-w.w / 2, -6), new Vector2(w.w / 2, -6), new Vector2(w.w / 2, 6), new Vector2(-w.w / 2, 6) };
                        g.FillShape(w.x, w.y, w.ang, pts, Pal.Rgb(208, 176, 47, 0.5f));
                        g.StrokeShape(w.x, w.y, w.ang, pts, 2, Neon.Glow(Pal.WallEdge, building ? 6 : 12));
                    }
                    g.Alpha = 1;
                    float h = r * 0.7f;
                    var box = new[] { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, h), new Vector2(-h, h) };
                    g.FillShape(x, y, sp * 0.3f, box, Pal.Rgb(208, 176, 47, 0.15f + 0.1f * p));
                    g.StrokeShape(x, y, sp * 0.3f, box, 3, Neon.Glow(LV.wall, 26));
                    break;
                }
                case "mirror": // reflective diamond + clones
                    foreach (var c in boss.clones) g.Poly(c.x, c.y, 13, 4, sp, Pal.Rgb(63, 255, 231, 0.2f), Pal.CloneEdge, 14);
                    g.Poly(x, y, r, 4, sp * 0.5f, Pal.Rgb(47, 208, 192, 0.14f + 0.1f * p), LV.wall, 28, 3);
                    g.Poly(x, y, r * 0.5f, 4, -sp + 0.8f, null, LV.accent2, 14, 3);
                    break;
                case "devourer": // pulsing maw that grows
                    g.Poly(x, y, r, 7, sp * 0.3f, Pal.Rgb(208, 122, 47, 0.16f + 0.12f * p), LV.wall, 30, 3);
                    g.Poly(x, y, r * 0.6f, 7, -sp * 0.8f, null, LV.accent2, 14, 3);
                    g.Circle(x, y, r * 0.3f * (1 + 0.1f * Mathf.Sin(t * 1000 / 200)), Pal.Maw);
                    break;
                case "omega": // final: white phase-shifting star
                {
                    var pc = Pal.OmegaPhase[Mathf.Clamp(boss.phase, 0, 4)];
                    g.Poly(x, y, r, 12, sp * 0.3f, Pal.Rgb(180, 200, 255, 0.15f + 0.12f * p), pc, 34, 3);
                    g.Poly(x, y, r * 0.7f, 12, -sp * 0.7f, null, LV.accent2, 14, 3);
                    g.Poly(x, y, r * 0.35f, 12, sp * 1.4f, pc, Color.white, 14);
                    break;
                }
                case "nexus": // phase-coloured octagon with triple rings
                {
                    var pc = Pal.NexusPhase[Mathf.Clamp(boss.phase, 0, 3)];
                    g.Poly(x, y, r, 8, sp * 0.3f, Pal.Rgb(160, 60, 220, 0.15f * p + 0.12f), pc, 30, 3);
                    g.Poly(x, y, r * 0.65f, 8, -sp, null, LV.accent2, 14, 3);
                    g.Poly(x, y, r * 0.32f, 8, sp * 1.5f, pc, Color.white, 14);
                    break;
                }
                default: // core: HIVE CORE
                    g.Poly(x, y, r, 8, sp * 0.3f, new Color(0.63f, 0.24f, 0.86f, 0.15f * p + 0.1f), LV.wall, 28, 3);
                    g.Poly(x, y, r * 0.5f, 8, -sp, null, LV.accent2, 28, 3);
                    break;
            }
            // health bar
            g.Rect(x - 52, y - r - 20, 104, 8, new Color(0.19f, 0.06f, 0.13f));
            g.Rect(x - 52, y - r - 20, 104 * Mathf.Clamp01(boss.hp / boss.maxhp), 8, Neon.Glow(LV.wall, 10));
        }
    }
}
