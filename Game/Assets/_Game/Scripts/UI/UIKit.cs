using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace NeonBreach
{
    /// <summary>Small helpers for building the code-made UI (no prefabs, no scenes).</summary>
    public static class UIKit
    {
        static Font font;
        public static Font Font
        {
            get
            {
                if (font == null)
                {
                    try { font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Segoe UI Symbol", "Arial" }, 32); } catch { }
                    if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return font;
            }
        }

        static Material glowMat;
        /// <summary>UI material whose colour is pushed above white, so the camera bloom makes titles glow like the browser's text-shadow.</summary>
        public static Material GlowMat
        {
            get
            {
                if (glowMat == null) { glowMat = new Material(Canvas.GetDefaultCanvasMaterial()); glowMat.color = new Color(1.9f, 1.9f, 1.9f, 1); }
                return glowMat;
            }
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Anchor helper: anchors (ax, ay) with pivot equal to the anchor, at position (x, y) and size (w, h).</summary>
        public static RectTransform Place(this RectTransform r, float ax, float ay, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(ax, ay); r.pivot = new Vector2(ax, ay);
            r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
            return r;
        }

        public static RectTransform Fill(this RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool bold = false, bool glow = false)
        {
            var r = Rect(parent, "Text");
            var t = r.gameObject.AddComponent<Text>();
            t.font = Font; t.fontSize = size; t.color = color; t.alignment = anchor; t.text = text;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; t.supportRichText = true;
            if (glow) t.material = GlowMat;
            return t;
        }

        public static Image Panel(Transform parent, Color c, string name = "Panel")
        {
            var r = Rect(parent, name);
            var i = r.gameObject.AddComponent<Image>(); i.color = c;
            return i;
        }

        public class NeonButton
        {
            public Button button; public Frame frame; public Text text; public RectTransform rect;
            public bool primary;
            public void SetText(string s) => text.text = s;
            public void SetInteractable(bool on)
            {
                button.interactable = on;
                var a = on ? 1f : 0.4f;
                frame.SetAlpha(a); text.color = new Color(text.color.r, text.color.g, text.color.b, a);
            }
        }

        /// <summary>A neon button: cyan fill (primary) or cyan outline (ghost), like the browser's buttons.</summary>
        public static NeonButton Button(Transform parent, string label, int size, UnityAction onClick, bool primary = false, Color? accent = null)
        {
            var c = accent ?? Pal.Cyan;
            var r = Rect(parent, "Button " + label);
            var f = r.gameObject.AddComponent<Frame>();
            f.fill = primary ? c : new Color(0.02f, 0.03f, 0.06f, 0.6f);
            f.border = c; f.borderWidth = 2; f.cut = 8;
            var b = r.gameObject.AddComponent<Button>();
            b.targetGraphic = f;
            var colors = b.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f); colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.selectedColor = new Color(1.2f, 1.2f, 1.2f); colors.disabledColor = Color.white; colors.fadeDuration = 0.08f;
            b.colors = colors;
            b.onClick.AddListener(() => Sfx.Play("ui"));
            b.onClick.AddListener(onClick);
            var t = Label(r, label, size, primary ? new Color(0.02f, 0.07f, 0.1f) : Color.Lerp(c, Color.white, 0.35f), TextAnchor.MiddleCenter, true);
            t.rectTransform.Fill();
            return new NeonButton { button = b, frame = f, text = t, rect = r, primary = primary };
        }

        public static Texture2D RadialTexture(Color inner, Color outer, int size = 128, float power = 1f, Vector2? centre = null)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var c = centre ?? new Vector2(0.5f, 0.5f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x / (size - 1f), y / (size - 1f)), c) / 0.7071f;
                    tex.SetPixel(x, y, Color.Lerp(inner, outer, Mathf.Pow(Mathf.Clamp01(d), power)));
                }
            tex.Apply();
            return tex;
        }

        public static RawImage Raw(Transform parent, Texture tex, string name = "Raw")
        {
            var r = Rect(parent, name);
            var i = r.gameObject.AddComponent<RawImage>(); i.texture = tex; i.raycastTarget = false;
            return i;
        }
    }

    /// <summary>A panel with chamfered (cut) corners, a fill and a border. Used for buttons and cards.</summary>
    public class Frame : MaskableGraphic
    {
        public Color fill = new(0.06f, 0.09f, 0.15f, 0.9f);
        public Color border = new(0.13f, 0.19f, 0.29f, 1);
        public float borderWidth = 2, cut = 10;
        float alpha = 1;

        public void SetAlpha(float a) { alpha = a; SetVerticesDirty(); }
        public void SetColors(Color f, Color b) { fill = f; border = b; SetVerticesDirty(); }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            Vector2[] Outline(float inset)
            {
                float x0 = r.xMin + inset, x1 = r.xMax - inset, y0 = r.yMin + inset, y1 = r.yMax - inset, c = Mathf.Max(0, cut - inset * 0.4f);
                return new[] { new Vector2(x0 + c, y0), new Vector2(x1 - c, y0), new Vector2(x1, y0 + c), new Vector2(x1, y1 - c),
                               new Vector2(x1 - c, y1), new Vector2(x0 + c, y1), new Vector2(x0, y1 - c), new Vector2(x0, y0 + c) };
            }
            var o = Outline(0); var i = Outline(borderWidth);
            var fc = fill; fc.a *= alpha; var bc = border; bc.a *= alpha;
            // fill (fan from centre)
            int ctr = vh.currentVertCount; vh.AddVert(r.center, fc * color, Vector2.zero);
            foreach (var p in i) vh.AddVert(p, fc * color, Vector2.zero);
            for (int k = 0; k < 8; k++) vh.AddTriangle(ctr, ctr + 1 + k, ctr + 1 + (k + 1) % 8);
            if (borderWidth <= 0) return;
            int b0 = vh.currentVertCount;
            for (int k = 0; k < 8; k++) { vh.AddVert(o[k], bc * color, Vector2.zero); vh.AddVert(i[k], bc * color, Vector2.zero); }
            for (int k = 0; k < 8; k++)
            {
                int a = b0 + k * 2, n = b0 + ((k + 1) % 8) * 2;
                vh.AddTriangle(a, n, n + 1); vh.AddTriangle(a, n + 1, a + 1);
            }
        }
    }
}
