using System.Collections.Generic;
using UnityEngine;

namespace CoinKnight
{
    /// <summary>Tạo sprite pixel-art từ dữ liệu chuỗi trong SpriteData (không cần file ảnh ngoài).</summary>
    public static class Gfx
    {
        static Dictionary<string, string[]> data;
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Texture2D> texs = new Dictionary<string, Texture2D>();
        static readonly Dictionary<char, Color32> pal = new Dictionary<char, Color32>();
        static readonly Dictionary<int, Texture2D> solids = new Dictionary<int, Texture2D>();

        public static void Init()
        {
            if (data != null) return;
            data = SpriteData.Build();
            for (int i = 0; i < SpriteData.PaletteKeys.Length; i++)
                pal[SpriteData.PaletteKeys[i]] = Rgb(SpriteData.PaletteVals[i]);
        }

        public static Color32 Rgb(int v)
        {
            return new Color32((byte)((v >> 16) & 255), (byte)((v >> 8) & 255), (byte)(v & 255), 255);
        }

        public static Texture2D MakeTex(int w, int h, Color32[] px, FilterMode fm)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.filterMode = fm;
            t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels32(px);
            t.Apply();
            return t;
        }

        /// <summary>Texture 1x1 đơn sắc dùng cho giao diện.</summary>
        public static Texture2D Solid(Color c)
        {
            Color32 c32 = c;
            int key = (c32.r << 24) | (c32.g << 16) | (c32.b << 8) | c32.a;
            Texture2D t;
            if (solids.TryGetValue(key, out t) && t != null) return t;
            t = MakeTex(1, 1, new Color32[] { c32 }, FilterMode.Point);
            solids[key] = t;
            return t;
        }

        public static Texture2D Tex(string name)
        {
            Init();
            Texture2D t;
            if (texs.TryGetValue(name, out t) && t != null) return t;
            string[] rows;
            if (!data.TryGetValue(name, out rows)) { Debug.LogWarning("Thiếu sprite: " + name); rows = data["px"]; }
            int h = rows.Length, w = rows[0].Length;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    char ch = rows[y][x];
                    Color32 c = ch == '.' ? new Color32(0, 0, 0, 0) : pal[ch];
                    px[(h - 1 - y) * w + x] = c;
                }
            t = MakeTex(w, h, px, FilterMode.Point);
            texs[name] = t;
            return t;
        }

        static Vector2 PivotFor(string n)
        {
            if (n.StartsWith("coin") || n.StartsWith("gold") && n != "goldheart" || n.StartsWith("saw") || n.StartsWith("orb") ||
                n.StartsWith("fireb") || n == "gem" || n == "slash" || n == "px" || n == "rail" || n.StartsWith("flame_small"))
                return new Vector2(0.5f, 0.5f);
            if (n.StartsWith("plank")) return new Vector2(0.5f, 1f);
            return new Vector2(0.5f, 0f);
        }

        public static Sprite Spr(string name)
        {
            Init();
            Sprite s;
            if (sprites.TryGetValue(name, out s) && s != null) return s;
            Texture2D t = Tex(name);
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), PivotFor(name), 16f);
            s.name = name;
            sprites[name] = s;
            return s;
        }

        public static Sprite[] Seq(string prefix, int n)
        {
            Sprite[] a = new Sprite[n];
            for (int i = 0; i < n; i++) a[i] = Spr(prefix + i);
            return a;
        }

        static Sprite bubble, pixel, glow;

        /// <summary>Quả cầu khiên (vòng tròn xanh trong suốt).</summary>
        public static Sprite Bubble()
        {
            if (bubble != null) return bubble;
            int n = 40;
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f);
                    byte a = 0;
                    if (d < 1f) a = (byte)(d > 0.88f ? 200 : 36);
                    px[y * n + x] = new Color32(120, 230, 255, a);
                }
            bubble = Sprite.Create(MakeTex(n, n, px, FilterMode.Bilinear), new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 20f);
            return bubble;
        }

        /// <summary>1x1 pixel trắng, gốc ở giữa (dùng cho hạt, dây tơ...). Kích thước = 1 đơn vị.</summary>
        public static Sprite Pixel()
        {
            if (pixel != null) return pixel;
            pixel = Sprite.Create(Solid(Color.white), new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return pixel;
        }

        public static Sprite PixelTop()
        {
            return Sprite.Create(Solid(Color.white), new Rect(0, 0, 1, 1), new Vector2(0.5f, 1f), 1f);
        }

        /// <summary>Vầng sáng tròn mờ dần (dùng cho hiệu ứng ánh sáng).</summary>
        public static Sprite Glow()
        {
            if (glow != null) return glow;
            int n = 64;
            Color32[] px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x + 0.5f - n / 2f, dy = y + 0.5f - n / 2f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            glow = Sprite.Create(MakeTex(n, n, px, FilterMode.Bilinear), new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 32f);
            return glow;
        }
    }
}
