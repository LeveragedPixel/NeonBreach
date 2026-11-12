using System.Collections.Generic;
using UnityEngine;

namespace NeonBreach
{
    public struct WorldLabel { public float x, y; public string text; public Color color; public int size; }

    public partial class Run
    {
        public readonly List<WorldLabel> labels = new();

        static readonly Vector2[] ShipShape = { new(17, 0), new(-10.5f, 12), new(-4.5f, 0), new(-10.5f, -12) };

        /// <summary>The browser's draw(): world shapes back to front. Text (numbers, EXIT) goes to <see cref="labels"/> for the UI.</summary>
        public void Draw(Neon g)
        {
            g.Begin(); labels.Clear();
            float t = clock;

            // grid (only what is on screen) and the glowing arena wall
            const float gs = 48;
            float x0 = Mathf.Floor(camX / gs) * gs, y0 = Mathf.Floor(camY / gs) * gs;
            var gridC = LV.grid * 1.35f; gridC.a = 1;
            for (float x = x0; x < camX + W + gs; x += gs) g.Rect(x - 0.6f, camY - gs, 1.2f, H + gs * 2, gridC);
            for (float y = y0; y < camY + H + gs; y += gs) g.Rect(camX - gs, y - 0.6f, W + gs * 2, 1.2f, gridC);
            g.StrokeRect(0, 0, Tuning.WorldW, Tuning.WorldH, 4, Neon.Glow(LV.wall, 16));

            // data nodes: dormant = dim, active (player near) = bright with a danger ring
            if (phase == "explore")
                foreach (var nd in nodes)
                {
                    if (nd.dead) continue;
                    bool act = nd.active;
                    g.Alpha = act ? 0.7f + Mathf.Sin(t * 1000 / 160) * 0.3f : 0.4f;
                    var gold = act ? Pal.Gold : new Color(0.54f, 0.48f, 0.19f);
                    g.Poly(nd.x, nd.y, nd.r, 6, t / 1.6f, Pal.A(Pal.Gold, act ? 0.18f : 0.06f), gold, act ? 18 : 8);
                    g.Alpha = 1;
                    g.Poly(nd.x, nd.y, 6, 4, 0, act ? new Color(0.02f, 0.02f, 0.05f) : new Color(0.23f, 0.2f, 0.13f), null, 0);
                    var ring = act ? Pal.Red : new Color(0.35f, 0.29f, 0.23f);
                    g.Arc(nd.x, nd.y, nd.r + 7, 3, -Mathf.PI / 2, -Mathf.PI / 2 + Mathf.PI * 2 * (nd.hp / nd.maxhp), act ? Neon.Glow(ring, 6) : ring);
                }

            // boss telegraph at the centre
            if (bossPending > 0)
            {
                g.Alpha = 0.5f + Mathf.Sin(t * 1000 / 70) * 0.5f;
                g.Ring(objective.x, objective.y, 40 + bossPending * 30, 4, Neon.Glow(Pal.Red, 30));
                g.Ring(objective.x, objective.y, 20, 4, Neon.Glow(Pal.Red, 30));
                g.Alpha = 1;
            }
            if (phase == "escape")
            {
                g.Alpha = 0.6f + Mathf.Sin(t * 1000 / 180) * 0.4f;
                g.Poly(objective.x, objective.y, objectiveR + 4, 6, t / 0.9f, Neon.Glow(Pal.Green, 6), new Color(0.77f, 1f, 0.89f), 24);
                g.Alpha = 1;
                labels.Add(new WorldLabel { x = objective.x, y = objective.y, text = "EXIT", color = new Color(0.02f, 0.07f, 0.04f), size = 15 });
            }

            foreach (var p in pulses) { g.Alpha = Mathf.Max(0, p.life * 1.6f); g.Ring(p.x, p.y, p.r, 4, Neon.Glow(Pal.PulseCol, 18)); }
            g.Alpha = 1;

            // pickups
            foreach (var pk in pickups)
            {
                g.Alpha = 0.6f + Mathf.Sin(t * 1000 / 200) * 0.35f;
                switch (pk.type)
                {
                    case "health":
                        var hc = Neon.Glow(Pal.Green, 16);
                        g.Rect(pk.x - 3, pk.y - 9, 6, 18, hc); g.Rect(pk.x - 9, pk.y - 3, 18, 6, hc); break;
                    case "core":
                        g.Poly(pk.x, pk.y, pk.r, 4, t / 0.4f, Neon.Glow(Pal.Gold, 10), new Color(1f, 0.96f, 0.75f), 14); break;
                    case "nuke":
                        for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4 + t / 0.6f; g.Line(pk.x, pk.y, pk.x + Mathf.Cos(a) * pk.r, pk.y + Mathf.Sin(a) * pk.r, 3, Neon.Glow(Pal.Red, 18)); }
                        g.Circle(pk.x, pk.y, 4, Color.white); break;
                    case "itemvac":
                        g.Ring(pk.x, pk.y, pk.r, 3, Neon.Glow(Pal.Orange, 16)); g.Ring(pk.x, pk.y, pk.r * 0.5f, 3, Neon.Glow(Pal.Orange, 16)); break;
                    default:
                        g.Ring(pk.x, pk.y, pk.r, 3, Neon.Glow(LV.accent2, 16)); g.Ring(pk.x, pk.y, pk.r * 0.5f, 3, Neon.Glow(LV.accent2, 16)); break;
                }
            }
            g.Alpha = 1;

            foreach (var gm in gems) g.Poly(gm.x, gm.y, gm.r, 4, t / 0.5f, Neon.Glow(LV.accent, 8), new Color(0.75f, 0.94f, 1f), 10, 1.5f);

            foreach (var p in particles) { g.Alpha = Mathf.Clamp01(p.life * 2); g.Rect(p.x - 2, p.y - 2, 4, 4, Neon.Glow(p.color, 6)); }
            g.Alpha = 1;

            foreach (var tr in trail) { g.Alpha = Mathf.Clamp01(tr.life * 2); g.Circle(tr.x, tr.y, 4, Neon.Glow(LV.accent2, 12)); }
            g.Alpha = 1;

            foreach (var b in bullets)
            {
                var bc = b.pierce > 0 ? Color.white : Pal.Ice;
                g.FillShape(b.x, b.y, b.ang, new[] { new Vector2(b.r + 2, 0), new Vector2(-4, 3), new Vector2(-4, -3) }, Neon.Glow(bc, b.pierce > 0 ? 16 : 12));
            }

            foreach (var a in arcs)
            {
                g.Alpha = Mathf.Clamp01(a.life * 5);
                float mx = (a.x1 + a.x2) / 2 + (Random.value - 0.5f) * 16, my = (a.y1 + a.y2) / 2 + (Random.value - 0.5f) * 16;
                var ac = Neon.Glow(LV.accent2, 14);
                g.Line(a.x1, a.y1, mx, my, 3, ac); g.Line(mx, my, a.x2, a.y2, 3, ac);
            }
            g.Alpha = 1;

            foreach (var e in enemies) DrawEnemy(g, e, t);

            if (boss != null)
            {
                float p = 0.6f + Mathf.Sin(t * 1000 / 200) * 0.15f;
                // HIVE CORE body
                g.Poly(boss.x, boss.y, boss.r, 8, boss.spin * 0.3f, new Color(0.63f, 0.24f, 0.86f, 0.15f * p + 0.1f), LV.wall, 28, 3);
                g.Poly(boss.x, boss.y, boss.r * 0.5f, 8, -boss.spin, null, LV.accent2, 28, 3);
                // health bar
                g.Rect(boss.x - 52, boss.y - boss.r - 20, 104, 8, new Color(0.19f, 0.06f, 0.13f));
                g.Rect(boss.x - 52, boss.y - boss.r - 20, 104 * Mathf.Clamp01(boss.hp / boss.maxhp), 8, Neon.Glow(LV.wall, 10));
            }

            foreach (var o in orbs)
            {
                g.Circle(o.x, o.y, o.r, Neon.Glow(Pal.Drone, 14));
                g.Ring(o.x, o.y, o.r, 2, Color.white);
                if (o.shieldCd <= 0) { g.Alpha = 0.5f; g.Ring(o.x, o.y, o.r + 6, 2, Neon.Glow(Pal.Ice, 6)); g.Alpha = 1; }
            }

            // the player's ship
            if (iFrames > 0) g.Alpha = 0.5f + Mathf.Sin(t * 1000 / 40) * 0.3f;
            bool hurt = hitFlash > 0;
            var pc = hurt ? Pal.Hurt : LV.accent2;
            g.FillShape(player.x, player.y, moveAng, ShipShape, hurt ? new Color(1f, 0.33f, 0.4f, 0.25f) : new Color(0.22f, 0.78f, 1f, 0.18f));
            g.StrokeShape(player.x, player.y, moveAng, ShipShape, 2.5f, Neon.Glow(pc, hurt ? 24 : 16));
            g.Circle(player.x, player.y, 3, Neon.Glow(pc, 16));
            g.Alpha = 1;
            g.Rect(player.x - 16, player.y - 28, 32, 4, new Color(0.06f, 0.08f, 0.13f));
            var hpc = player.hp > 30 ? Pal.Green : Pal.Pink;
            g.Rect(player.x - 16, player.y - 28, 32 * Mathf.Max(0, player.hp / player.maxhp), 4, Neon.Glow(hpc, 8));

            g.End();
        }

        void DrawEnemy(Neon g, Enemy e, float t)
        {
            if (e.isProjectile)
            {
                g.Circle(e.x, e.y, e.r, Neon.Glow(Pal.Spit, 12));
                g.Circle(e.x, e.y, e.r * 0.45f, Neon.Glow(Pal.SpitCore, 6));
                return;
            }
            switch (e.type)
            {
                case "hulk": g.Poly(e.x, e.y, e.r, 6, t * 0.5f, Pal.A(Pal.Hulk, 0.12f), Pal.Hulk, 14); break;
                case "splitter": g.Poly(e.x, e.y, e.r, 4, Mathf.PI / 4, Pal.A(Pal.Splitter, 0.12f), Pal.Splitter, 12); break;
                case "spitter": g.Poly(e.x, e.y, e.r, 4, 0, Pal.A(Pal.Spitter, 0.12f), Pal.Spitter, 12); break;
                case "stalker": g.Poly(e.x, e.y, e.r, 5, t * 1.6f, Pal.A(Pal.Stalker, 0.12f), Pal.Stalker, 13); break;
                case "brute": g.Poly(e.x, e.y, e.r, 8, t * 0.3f, Pal.A(Pal.Brute, 0.14f), Pal.Brute, 18); g.Poly(e.x, e.y, e.r * 0.5f, 8, -t * 0.6f, null, Pal.BruteIn, 6); break;
                case "weaver": g.Poly(e.x, e.y, e.r, 6, t * 3, Pal.A(Pal.Weaver, 0.14f), Pal.Weaver, 13); break;
                case "shielder":
                    g.Poly(e.x, e.y, e.r, 6, t * 0.4f, Pal.A(Pal.Shielder, 0.14f), Pal.Shielder, 14);
                    g.Alpha = 0.3f; g.Ring(e.x, e.y, 140, 2, Neon.Glow(Pal.Shielder, 10)); g.Alpha = 1; break;
                case "bomber": g.Poly(e.x, e.y, e.r, 8, t * 1.2f, Pal.A(Pal.Bomber, 0.16f), Pal.Bomber, 14); g.Circle(e.x, e.y, e.r * 0.4f, Pal.BomberIn); break;
                case "summoner": g.Poly(e.x, e.y, e.r, 5, t * 0.8f, Pal.A(Pal.Summoner, 0.14f), Pal.Summoner, 15); g.Poly(e.x, e.y, e.r * 0.55f, 5, -t, null, Pal.SummonerIn, 6); break;
                case "juggernaut":
                    g.Poly(e.x, e.y, e.r, 6, t * 0.2f, Pal.A(Pal.Jugg, 0.16f), Pal.Jugg, 20);
                    g.Poly(e.x, e.y, e.r * 0.6f, 6, -t * 0.3f, null, Pal.JuggIn, 6); g.Poly(e.x, e.y, e.r * 0.3f, 6, t * 0.5f, null, Color.white, 6); break;
                default: g.Poly(e.x, e.y, e.r, 3, t * 1.2f, Pal.A(Pal.Skitter, 0.14f), Pal.Skitter, 12); break;
            }
            if (e.shielded && !e.shields) { g.Alpha = 0.25f; g.Ring(e.x, e.y, e.r + 4, 2, Pal.Shielder); g.Alpha = 1; }
        }
    }
}
