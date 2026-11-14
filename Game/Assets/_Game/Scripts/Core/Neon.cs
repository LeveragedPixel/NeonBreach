using System.Collections.Generic;
using UnityEngine;

namespace NeonBreach
{
    /// <summary>
    /// Immediate-mode neon drawing, like the browser's canvas: each frame the game calls the shape
    /// functions in back-to-front order, and everything goes into one mesh (one draw call).
    /// Coordinates are game space (y down). Colours are HDR: "glow" pushes them above 1.0 so the
    /// camera's bloom makes them shine, which replaces the canvas shadowBlur.
    /// </summary>
    public class Neon : MonoBehaviour
    {
        readonly List<Vector3> verts = new(8192);
        readonly List<Color> cols = new(8192);
        readonly List<int> tris = new(16384);
        Mesh mesh;
        public float Alpha = 1f; // like ctx.globalAlpha

        public static Neon Create(Transform parent)
        {
            var go = new GameObject("NeonMesh");
            go.transform.SetParent(parent, false);
            var n = go.AddComponent<Neon>();
            n.mesh = new Mesh { name = "neon" };
            n.mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            n.mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = n.mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var sh = Resources.Load<Shader>("Shaders/NeonUnlit");
            if (sh == null) Debug.LogError("NeonUnlit shader missing from Resources/Shaders");
            mr.sharedMaterial = new Material(sh);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return n;
        }

        public void Begin() { verts.Clear(); cols.Clear(); tris.Clear(); Alpha = 1f; }

        public void End()
        {
            mesh.Clear();
            mesh.SetVertices(verts);
            mesh.SetColors(cols);
            mesh.SetTriangles(tris, 0, false);
            mesh.bounds = new Bounds(new Vector3(Tuning.WorldW / 2, -Tuning.WorldH / 2, 0), new Vector3(Tuning.WorldW * 4, Tuning.WorldH * 4, 10));
        }

        public int VertexCount => verts.Count;

        /// <summary>Canvas "neon(color, blur)": brighter than white so bloom picks it up. blur 8..34 maps to about 1.6..3.7.</summary>
        public static Color Glow(Color c, float blur)
        {
            if (blur <= 0) return c;
            float k = 1f + blur * 0.035f; // becomes about 1.6x .. 4x once converted to linear light
            return new Color(c.r * k, c.g * k, c.b * k, c.a);
        }

        int V(float x, float y, Color c)
        {
            verts.Add(new Vector3(x, -y, 0));
            // The project renders in linear colour space; mesh vertex colours are not converted for us, so the
            // browser's sRGB hex colours must be converted here or everything looks washed out.
            float a = c.a * Alpha;
            c = c.linear; c.a = a;
            cols.Add(c);
            return verts.Count - 1;
        }

        void T(int a, int b, int c) { tris.Add(a); tris.Add(b); tris.Add(c); }

        // ---------- primitives ----------
        public void FillPoly(float x, float y, float r, int sides, float rot, Color c)
        {
            int ctr = V(x, y, c), first = verts.Count;
            for (int i = 0; i < sides; i++) { float a = rot + i * Mathf.PI * 2 / sides; V(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, c); }
            for (int i = 0; i < sides; i++) T(ctr, first + i, first + (i + 1) % sides);
        }

        public void StrokePoly(float x, float y, float r, int sides, float rot, Color c, float w = 2.5f)
        {
            int first = verts.Count;
            float ri = Mathf.Max(0, r - w / 2), ro = r + w / 2;
            // keep the stroke width even on the edges, not just at the corners
            float corr = 1f / Mathf.Cos(Mathf.PI / sides);
            ri = Mathf.Max(0, r - w / 2 * corr); ro = r + w / 2 * corr;
            for (int i = 0; i < sides; i++)
            {
                float a = rot + i * Mathf.PI * 2 / sides, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                V(x + ca * ri, y + sa * ri, c); V(x + ca * ro, y + sa * ro, c);
            }
            for (int i = 0; i < sides; i++)
            {
                int a0 = first + i * 2, b0 = first + ((i + 1) % sides) * 2;
                T(a0, a0 + 1, b0 + 1); T(a0, b0 + 1, b0);
            }
        }

        /// <summary>Port of the browser's poly(): optional translucent fill, glowing stroke.</summary>
        public void Poly(float x, float y, float r, int sides, float rot, Color? fill, Color? stroke, float glow, float w = 2.5f)
        {
            if (fill.HasValue) FillPoly(x, y, r, sides, rot, fill.Value);
            if (stroke.HasValue) StrokePoly(x, y, r, sides, rot, Glow(stroke.Value, glow > 0 ? glow : 6), w);
        }

        static int Segs(float r) => Mathf.Clamp((int)(r * 0.6f) + 10, 12, 72);

        public void Circle(float x, float y, float r, Color c) => FillPoly(x, y, r, Segs(r), 0, c);

        public void Ring(float x, float y, float r, float w, Color c) => StrokePoly(x, y, r, Segs(r), 0, c, w);

        /// <summary>Filled circle with a three-stop radial gradient (centre, half radius, rim), like a canvas radial gradient.</summary>
        public void RadialFill(float x, float y, float r, Color c0, Color c1, Color c2)
        {
            int n = Segs(r), ctr = V(x, y, c0), mid = verts.Count;
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; V(x + Mathf.Cos(a) * r * 0.5f, y + Mathf.Sin(a) * r * 0.5f, c1); }
            int rim = verts.Count;
            for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; V(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r, c2); }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                T(ctr, mid + i, mid + j); T(mid + i, rim + i, rim + j); T(mid + i, rim + j, mid + j);
            }
        }

        public void Arc(float x, float y, float r, float w, float a0, float a1, Color c)
        {
            if (a1 < a0) return;
            int n = Mathf.Max(2, (int)(Segs(r) * (a1 - a0) / (Mathf.PI * 2)) + 1);
            int first = verts.Count;
            float ri = Mathf.Max(0, r - w / 2), ro = r + w / 2;
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n), ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                V(x + ca * ri, y + sa * ri, c); V(x + ca * ro, y + sa * ro, c);
            }
            for (int i = 0; i < n; i++) { int a = first + i * 2, b = a + 2; T(a, a + 1, b + 1); T(a, b + 1, b); }
        }

        public void Line(float x1, float y1, float x2, float y2, float w, Color c)
        {
            float dx = x2 - x1, dy = y2 - y1, len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return;
            float nx = -dy / len * w / 2, ny = dx / len * w / 2;
            // extend by half a width so joined segments do not show gaps
            float ex = dx / len * w / 2, ey = dy / len * w / 2;
            x1 -= ex; y1 -= ey; x2 += ex; y2 += ey;
            int a = V(x1 + nx, y1 + ny, c), b = V(x1 - nx, y1 - ny, c), d = V(x2 - nx, y2 - ny, c), e = V(x2 + nx, y2 + ny, c);
            T(a, b, d); T(a, d, e);
        }

        public void Rect(float x, float y, float w, float h, Color c)
        {
            int a = V(x, y, c), b = V(x + w, y, c), d = V(x + w, y + h, c), e = V(x, y + h, c);
            T(a, b, d); T(a, d, e);
        }

        public void StrokeRect(float x, float y, float w, float h, float lw, Color c)
        {
            Rect(x - lw / 2, y - lw / 2, w + lw, lw, c); Rect(x - lw / 2, y + h - lw / 2, w + lw, lw, c);
            Rect(x - lw / 2, y + lw / 2, lw, h - lw, c); Rect(x + w - lw / 2, y + lw / 2, lw, h - lw, c);
        }

        /// <summary>Fills a shape that is star-shaped around (cx, cy), after rotating the points by rot and moving them to (x, y).</summary>
        public void FillShape(float x, float y, float rot, Vector2[] pts, Color c)
        {
            float cr = Mathf.Cos(rot), sr = Mathf.Sin(rot);
            int ctr = V(x, y, c), first = verts.Count;
            foreach (var p in pts) V(x + p.x * cr - p.y * sr, y + p.x * sr + p.y * cr, c);
            for (int i = 0; i < pts.Length; i++) T(ctr, first + i, first + (i + 1) % pts.Length);
        }

        public void StrokeShape(float x, float y, float rot, Vector2[] pts, float w, Color c)
        {
            float cr = Mathf.Cos(rot), sr = Mathf.Sin(rot);
            for (int i = 0; i < pts.Length; i++)
            {
                var p = pts[i]; var q = pts[(i + 1) % pts.Length];
                Line(x + p.x * cr - p.y * sr, y + p.x * sr + p.y * cr, x + q.x * cr - q.y * sr, y + q.x * sr + q.y * cr, w, c);
            }
        }
    }
}
