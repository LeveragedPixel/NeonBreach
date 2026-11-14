using System;
using UnityEngine;
using UnityEngine.UI;

namespace NeonBreach
{
    /// <summary>Draws simple neon shapes inside a UI rect. Coordinates are -1..1 across the rect (y up).</summary>
    public class ShapeGraphic : MaskableGraphic
    {
        public Action<ShapeBuilder> build;
        public void Rebuild() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (build == null) return;
            var r = GetPixelAdjustedRect();
            build(new ShapeBuilder(vh, r, color));
        }
    }

    public readonly struct ShapeBuilder
    {
        readonly VertexHelper vh; readonly Rect r; readonly Color tint;
        public ShapeBuilder(VertexHelper vh, Rect r, Color tint) { this.vh = vh; this.r = r; this.tint = tint; }

        Vector2 P(float x, float y) => new(r.center.x + x * r.width / 2, r.center.y + y * r.height / 2);
        float S => Mathf.Min(r.width, r.height) / 2; // size of one unit in pixels

        int V(Vector2 p, Color c) { vh.AddVert(p, c * tint, Vector2.zero); return vh.currentVertCount - 1; }

        /// <summary>Line from (x1,y1) to (x2,y2); w is in pixels.</summary>
        public void Line(float x1, float y1, float x2, float y2, float w, Color c)
        {
            var a = P(x1, y1); var b = P(x2, y2); var d = b - a; if (d.sqrMagnitude < 0.0001f) return;
            var n = new Vector2(-d.y, d.x).normalized * w / 2; var e = d.normalized * w / 2; a -= e; b += e;
            int i0 = V(a + n, c), i1 = V(a - n, c), i2 = V(b - n, c), i3 = V(b + n, c);
            vh.AddTriangle(i0, i1, i2); vh.AddTriangle(i0, i2, i3);
        }

        public void Poly(float x, float y, float rad, int sides, float rot, Color? fill, Color? stroke, float w = 2.5f)
        {
            var ctr = P(x, y); float R = rad * S;
            if (fill.HasValue)
            {
                int c0 = V(ctr, fill.Value), f0 = vh.currentVertCount;
                for (int i = 0; i < sides; i++) { float a = rot + i * Mathf.PI * 2 / sides; V(ctr + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R, fill.Value); }
                for (int i = 0; i < sides; i++) vh.AddTriangle(c0, f0 + i, f0 + (i + 1) % sides);
            }
            if (stroke.HasValue)
            {
                float corr = 1f / Mathf.Cos(Mathf.PI / sides), ri = Mathf.Max(0, R - w / 2 * corr), ro = R + w / 2 * corr;
                int s0 = vh.currentVertCount;
                for (int i = 0; i < sides; i++)
                {
                    var d = new Vector2(Mathf.Cos(rot + i * Mathf.PI * 2 / sides), Mathf.Sin(rot + i * Mathf.PI * 2 / sides));
                    V(ctr + d * ri, stroke.Value); V(ctr + d * ro, stroke.Value);
                }
                for (int i = 0; i < sides; i++) { int a = s0 + i * 2, b = s0 + ((i + 1) % sides) * 2; vh.AddTriangle(a, a + 1, b + 1); vh.AddTriangle(a, b + 1, b); }
            }
        }

        public void Circle(float x, float y, float rad, Color c) => Poly(x, y, rad, 28, 0, c, null);
        public void Ring(float x, float y, float rad, float w, Color c) => Poly(x, y, rad, 32, 0, null, c, w);

        /// <summary>Axis-aligned rectangle in -1..1 space (x, y is the bottom-left corner).</summary>
        public void Box(float x, float y, float w, float h, Color c)
        {
            var a = P(x, y); var b = P(x + w, y + h);
            int i0 = V(a, c), i1 = V(new Vector2(b.x, a.y), c), i2 = V(b, c), i3 = V(new Vector2(a.x, b.y), c);
            vh.AddTriangle(i0, i1, i2); vh.AddTriangle(i0, i2, i3);
        }

        public void Path(float w, Color c, params float[] xy)
        {
            for (int i = 0; i + 3 < xy.Length; i += 2) Line(xy[i], xy[i + 1], xy[i + 2], xy[i + 3], w, c);
        }

        /// <summary>Part of a circle from angle a0 to a1 (radians, counter-clockwise), drawn as short lines.</summary>
        public void Arc(float x, float y, float rad, float w, float a0, float a1, Color c)
        {
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float t0 = Mathf.Lerp(a0, a1, i / (float)n), t1 = Mathf.Lerp(a0, a1, (i + 1) / (float)n);
                Line(x + Mathf.Cos(t0) * rad, y + Mathf.Sin(t0) * rad, x + Mathf.Cos(t1) * rad, y + Mathf.Sin(t1) * rad, w, c);
            }
        }
    }

    /// <summary>Neon icons for upgrades and perks, drawn from shapes (emoji do not render in Unity's text).</summary>
    public static class Icons
    {
        public static Color ColorFor(string id) => id switch
        {
            "proj" => Pal.Ice, "lightning" => Pal.Gold, "pulse" => Pal.PulseCol, "orb" => Pal.Drone,
            "damage" or "p_dmg" => Pal.Red, "crit" => Pal.Orange, "cdr" => Pal.CyanLight, "area" => Pal.PulseCol,
            "pspeed" => Pal.Ice, "xp" => Pal.Cyan, "magnet" => Pal.Weaver, "luck" or "p_luck" => Pal.Gold,
            "speed" or "p_speed" => Pal.Green, "armor" => Pal.BruteIn, "deflect" => Pal.Ice,
            "maxhp" or "p_hp" => Pal.Green, "regen" => Pal.Green,
            "u_light" => Pal.Gold, "u_orb" => Pal.Drone, "u_pulse" => Pal.PulseCol,
            "blade" => Pal.Blade, "wisp" => Pal.Wisp, "frost" => Pal.Frost, "mine" => Pal.Drone, "beam" => Pal.Ice,
            "scatter" => Pal.Orange, "disc" => Pal.Ice, "turret" => Pal.Drone, "hole" => Pal.Hole,
            _ => Pal.CyanLight,
        };

        public static void Draw(ShapeBuilder b, string id, Color c, float w = 3f)
        {
            var dim = Pal.A(c, 0.18f);
            switch (id)
            {
                case "proj": // three bolts
                    for (int i = -1; i <= 1; i++) b.Poly(-0.1f + Mathf.Abs(i) * -0.15f, i * 0.42f, 0.3f, 3, 0, c, null);
                    break;
                case "lightning": case "u_light":
                    b.Path(w, c, 0.25f, 0.9f, -0.3f, 0.05f, 0.3f, 0.05f, -0.25f, -0.9f); break;
                case "pulse": case "u_pulse": case "area":
                    b.Ring(0, 0, 0.85f, w, c); b.Ring(0, 0, 0.5f, w, c); b.Circle(0, 0, 0.18f, c); break;
                case "orb": case "u_orb":
                    b.Ring(0, 0, 0.7f, w * 0.6f, dim * 3); b.Circle(0.5f, 0.5f, 0.25f, c); b.Poly(0, 0, 0.32f, 3, Mathf.PI / 2, dim, c, w); break;
                case "damage": case "p_dmg":
                    b.Poly(0, 0, 0.8f, 3, Mathf.PI / 2, dim, c, w); break;
                case "crit":
                    b.Ring(0, 0, 0.75f, w, c); b.Path(w, c, -0.95f, 0, -0.45f, 0); b.Path(w, c, 0.45f, 0, 0.95f, 0); b.Path(w, c, 0, -0.95f, 0, -0.45f); b.Path(w, c, 0, 0.45f, 0, 0.95f); b.Circle(0, 0, 0.12f, c); break;
                case "cdr":
                    b.Ring(0, 0, 0.8f, w, c); b.Path(w, c, 0, 0, 0, 0.55f); b.Path(w, c, 0, 0, 0.4f, -0.2f); break;
                case "pspeed":
                    b.Path(w, c, -0.8f, 0, 0.6f, 0); b.Path(w, c, 0.2f, 0.4f, 0.7f, 0, 0.2f, -0.4f); b.Path(w * 0.7f, c, -0.8f, 0.35f, -0.2f, 0.35f); b.Path(w * 0.7f, c, -0.8f, -0.35f, -0.2f, -0.35f); break;
                case "xp":
                    b.Poly(0, 0, 0.75f, 4, 0, dim, c, w); b.Poly(0, 0, 0.3f, 4, 0, c, null); break;
                case "magnet":
                    b.Path(w * 1.3f, c, -0.5f, -0.7f, -0.5f, 0.2f); b.Path(w * 1.3f, c, 0.5f, -0.7f, 0.5f, 0.2f);
                    for (int i = 0; i <= 8; i++) { float a0 = Mathf.PI * i / 8, a1 = Mathf.PI * (i + 1) / 8; if (i < 8) b.Line(Mathf.Cos(a0) * 0.5f, 0.2f + Mathf.Sin(a0) * 0.5f, Mathf.Cos(a1) * 0.5f, 0.2f + Mathf.Sin(a1) * 0.5f, w * 1.3f, c); }
                    break;
                case "luck": case "p_luck":
                    b.Poly(0, 0, 0.8f, 4, 0, dim, c, w); b.Poly(0, 0, 0.4f, 4, 0, null, c, w * 0.7f); break;
                case "speed": case "p_speed":
                    b.Path(w, c, -0.6f, 0.7f, 0.1f, 0, -0.6f, -0.7f); b.Path(w, c, 0, 0.7f, 0.7f, 0, 0, -0.7f); break;
                case "armor":
                    b.Poly(0, 0, 0.8f, 6, Mathf.PI / 2, dim, c, w); b.Path(w * 0.7f, c, -0.45f, 0.1f, 0.45f, 0.1f); b.Path(w * 0.7f, c, -0.45f, -0.25f, 0.45f, -0.25f); break;
                case "deflect":
                    b.Ring(0, 0, 0.8f, w, Pal.A(c, 0.5f)); b.Path(w, c, -0.7f, -0.6f, 0, 0.1f, 0.7f, -0.6f); break;
                case "maxhp": case "p_hp":
                    b.Box(-0.18f, -0.7f, 0.36f, 1.4f, c); b.Box(-0.7f, -0.18f, 1.4f, 0.36f, c); break;
                case "regen":
                    b.Box(-0.12f, -0.5f, 0.24f, 1.0f, c); b.Box(-0.5f, -0.12f, 1.0f, 0.24f, c); b.Ring(0, 0, 0.85f, w * 0.6f, Pal.A(c, 0.6f)); break;
                case "blade": // sweeping arc with the blade tip
                    b.Circle(0, 0, 0.14f, Pal.A(c, 0.6f)); b.Arc(0, 0, 0.72f, w * 1.3f, 0.2f, 2.2f, c); b.Circle(Mathf.Cos(2.2f) * 0.72f, Mathf.Sin(2.2f) * 0.72f, 0.2f, c);
                    b.Arc(0, 0, 0.72f, w * 0.6f, 3.4f, 4.4f, Pal.A(c, 0.5f)); break;
                case "wisp": // two seekers curving in
                    b.Arc(-0.2f, -0.9f, 0.9f, w * 0.6f, 1.6f, 2.6f, Pal.A(c, 0.5f)); b.Poly(0.15f, 0.35f, 0.3f, 4, 0, c, null); b.Circle(0.15f, 0.35f, 0.1f, Color.white);
                    b.Poly(-0.45f, -0.4f, 0.22f, 4, 0, c, null); break;
                case "frost": // snowflake
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3 + Mathf.PI / 2, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                        b.Line(0, 0, ca * 0.85f, sa * 0.85f, w, c);
                        float px = ca * 0.55f, py = sa * 0.55f; // little V near each tip
                        b.Line(px, py, px + Mathf.Cos(a + 0.7f) * 0.25f, py + Mathf.Sin(a + 0.7f) * 0.25f, w * 0.6f, c);
                        b.Line(px, py, px + Mathf.Cos(a - 0.7f) * 0.25f, py + Mathf.Sin(a - 0.7f) * 0.25f, w * 0.6f, c);
                    }
                    break;
                case "mine": // armed triangle mine with a blast ring
                    b.Ring(0, 0, 0.85f, w * 0.5f, Pal.A(c, 0.45f)); b.Poly(0, 0, 0.5f, 3, Mathf.PI / 2, dim * 2, Color.white, w * 0.8f); b.Circle(0, 0, 0.14f, c); break;
                case "beam": // lance from the ship out to a bright tip
                    b.Line(-0.75f, -0.75f, 0.7f, 0.7f, w * 2.2f, Pal.A(c, 0.6f)); b.Line(-0.75f, -0.75f, 0.7f, 0.7f, w * 0.8f, Color.white);
                    b.Circle(0.7f, 0.7f, 0.16f, Color.white); b.Circle(-0.75f, -0.75f, 0.14f, c); break;
                case "scatter": // pellets fanning out
                    for (int i = -2; i <= 2; i++) { float a = i * 0.28f; b.Line(-0.8f, 0, -0.8f + Mathf.Cos(a) * 1.55f, Mathf.Sin(a) * 1.55f, w * 0.7f, i == 0 ? c : Pal.A(c, 0.7f)); b.Circle(-0.8f + Mathf.Cos(a) * 1.6f, Mathf.Sin(a) * 1.6f, 0.1f, c); }
                    break;
                case "disc": // spinning glaive (two arcs)
                    b.Arc(0, 0, 0.6f, w * 1.2f, 0.4f, Mathf.PI - 0.4f, c); b.Arc(0, 0, 0.6f, w * 1.2f, Mathf.PI + 0.4f, Mathf.PI * 2 - 0.4f, c);
                    b.Circle(0, 0, 0.12f, Pal.A(c, 0.6f)); break;
                case "turret": // diamond turret with a barrel
                    b.Poly(0, -0.15f, 0.55f, 4, 0, Pal.TurretIn, c, w); b.Circle(0, -0.15f, 0.15f, Pal.Ice); b.Line(0, -0.15f, 0.55f, 0.6f, w, c); break;
                case "hole": // singularity: dark centre in fading rings
                    b.Circle(0, 0, 0.85f, Pal.A(c, 0.18f)); b.Circle(0, 0, 0.55f, Pal.A(c, 0.35f)); b.Ring(0, 0, 0.62f, w * 0.7f, Pal.HoleRim);
                    b.Circle(0, 0, 0.28f, Pal.HoleCore); b.Ring(0, 0, 0.28f, w * 0.5f, c); break;
                default:
                    b.Poly(0, 0, 0.7f, 6, 0, dim, c, w); break;
            }
        }
    }
}
