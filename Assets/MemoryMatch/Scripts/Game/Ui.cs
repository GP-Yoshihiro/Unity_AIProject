using UnityEngine;
using UnityEngine.UI;

namespace MemoryMatch.Game
{
    /// <summary>uGUI の部品をコードで作る。画像は実行時に描き、文字は OS のフォントを使う（外部アセットなし）。</summary>
    public static class Ui
    {
        static Font font;
        static Sprite round, roundSmall, ring, ringThick, circle, soft, pattern, felt;

        public static Font Font => font != null ? font : font = Font.CreateDynamicFontFromOSFont(
            new[] { "Yu Gothic UI", "Meiryo UI", "Meiryo", "MS Gothic", "Segoe UI Symbol", "Arial" }, 48);

        public static Sprite Round => round != null ? round : round = MakeRound(64, 22, 0f);
        public static Sprite RoundSmall => roundSmall != null ? roundSmall : roundSmall = MakeRound(32, 8, 0f);
        public static Sprite Ring => ring != null ? ring : ring = MakeRound(64, 22, 4f);
        public static Sprite RingThick => ringThick != null ? ringThick : ringThick = MakeRound(64, 22, 9f);
        public static Sprite Circle => circle != null ? circle : circle = MakeCircle(64, false);
        public static Sprite Soft => soft != null ? soft : soft = MakeCircle(64, true);
        public static Sprite Pattern => pattern != null ? pattern : pattern = MakePattern();
        public static Sprite Felt => felt != null ? felt : felt = MakeFelt();

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, Color color)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Text(Transform parent, string name, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Outline Outline(Graphic g, Color color, float distance = 2f)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(distance, -distance);
            return o;
        }

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.magenta;

        public static Color WithAlpha(this Color c, float a) => new Color(c.r, c.g, c.b, a);

        static Sprite MakeRound(int size, int radius, float ringWidth)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = RoundRectDistance(x + 0.5f, y + 0.5f, size, radius);
                float a = Mathf.Clamp01(0.5f - d);
                if (ringWidth > 0) a *= Mathf.Clamp01(d + ringWidth + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            float b = radius + 2;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        // 角丸四角の縁からの距離（内側が負）
        static float RoundRectDistance(float x, float y, int size, int r)
        {
            float cx = Mathf.Clamp(x, r, size - r);
            float cy = Mathf.Clamp(y, r, size - r);
            return Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
        }

        static Sprite MakeCircle(int size, bool softEdge)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float c = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c)) / c;
                float a = softEdge ? Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d) : Mathf.Clamp01((1f - d) * c);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        // カードの背の模様: 菱形の格子と細い線
        static Sprite MakePattern()
        {
            const int s = 64;
            var tex = NewTexture(s, s);
            tex.wrapMode = TextureWrapMode.Repeat;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = Mathf.Abs(((x + y) % 16) - 8) / 8f;
                float v = Mathf.Abs(((x - y + 64) % 16) - 8) / 8f;
                float line = Mathf.Min(u, v);
                float a = line < 0.18f ? 0.55f : (Mathf.Abs(u - v) < 0.12f ? 0.25f : 0f);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        // テーブルのフェルト: 中央が明るく、端が暗い
        static Sprite MakeFelt()
        {
            const int w = 128, h = 72;
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            var rnd = new System.Random(5);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x - w / 2f) / (w / 2f), dy = (y - h / 2f) / (h / 2f);
                float v = Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(Mathf.Sqrt(dx * dx * 0.8f + dy * dy) - 0.2f));
                v *= 0.96f + 0.04f * (float)rnd.NextDouble();
                byte b = (byte)(v * 255);
                px[y * w + x] = new Color32(b, b, b, 255);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        static Texture2D NewTexture(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave,
        };
    }
}
