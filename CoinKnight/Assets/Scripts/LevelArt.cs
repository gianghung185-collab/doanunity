using UnityEngine;

namespace CoinKnight
{
    /// <summary>Vẽ nền đất của màn thành 1 texture duy nhất và dựng phông nền nhiều lớp (parallax).</summary>
    public static class LevelArt
    {
        static int Hash(int a, int b)
        {
            unchecked
            {
                int h = a * 374761393 + b * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return (h ^ (h >> 16)) & 0x7fffffff;
            }
        }

        static Color32 Mix(Color32 a, Color32 b, float t)
        {
            return new Color32((byte)(a.r + (b.r - a.r) * t), (byte)(a.g + (b.g - a.g) * t), (byte)(a.b + (b.b - a.b) * t), 255);
        }

        static bool SolidB(LevelDef lv, int x, int ty)
        {
            if (x < 0 || x >= lv.W) return true;
            if (ty >= lv.H || ty < 0) return true;
            byte t = lv.tiles[x, ty];
            return t == 1 || t == 2;
        }

        // ------------------------------------------------------------------ Nền đất
        public static Sprite BakeTiles(LevelDef lv, Theme th)
        {
            int W = lv.W * 16, H = lv.H * 16;
            Color32[] px = new Color32[W * H];
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;

            Color32 ice = Gfx.Rgb(0xA6E3F7), iceHi = Gfx.Rgb(0xE8FBFF), iceDk = Gfx.Rgb(0x6FBFE0);
            Color32 wood = Gfx.Rgb(0x9A6A3C), woodHi = Gfx.Rgb(0xC48A4C), woodDk = Gfx.Rgb(0x5E3C1E);

            for (int ty = 0; ty < lv.H; ty++)
                for (int x = 0; x < lv.W; x++)
                {
                    byte kind = lv.tiles[x, ty];
                    if (kind == 0) continue;
                    int ox = x * 16, oy = ty * 16;
                    if (kind == 3)
                    {
                        for (int ly = 0; ly < 6; ly++)
                            for (int lx = 0; lx < 16; lx++)
                            {
                                Color32 c = wood;
                                if (ly == 0) c = woodHi; else if (ly >= 4) c = woodDk;
                                if (lx == 0 || lx == 15) c = woodDk;
                                if ((lx == 3 || lx == 12) && ly == 2) c = woodDk;
                                px[(oy + 15 - ly) * W + ox + lx] = c;
                            }
                        continue;
                    }
                    bool up = !SolidB(lv, x, ty + 1), dn = !SolidB(lv, x, ty - 1);
                    bool lf = !SolidB(lv, x - 1, ty), rt = !SolidB(lv, x + 1, ty);
                    if (ty == 0) dn = false;
                    for (int ly = 0; ly < 16; ly++)
                        for (int lx = 0; lx < 16; lx++)
                        {
                            int gx = ox + lx, gy = oy + 15 - ly;
                            int hsh = Hash(gx, gy);
                            Color32 c;
                            if (kind == 2)
                            {
                                c = ice;
                                if ((lx + ly) % 9 == 0 && ly > 1) c = iceHi;
                                if (hsh % 23 == 0) c = iceDk;
                                if (up && ly < 3) c = ly == 0 ? new Color32(255, 255, 255, 255) : iceHi;
                            }
                            else
                            {
                                c = (hsh % 9 == 0) ? th.tileFill2 : th.tileFill;
                                if (th.style == 1)
                                {
                                    // gạch
                                    int row = ly / 8;
                                    int mx = (row % 2 == 0) ? 7 : 15;
                                    if (ly % 8 == 7 || lx == mx) c = th.tileEdge;
                                    else if (ly % 8 == 0) c = th.tileTopDark;
                                }
                                else if (th.style == 2)
                                {
                                    if (hsh % 13 == 0) c = th.tileTopDark;
                                    if (hsh % 31 == 0) c = th.tileTop;
                                }
                                else if (hsh % 29 == 0) c = th.tileEdge;

                                if (up)
                                {
                                    int depth = 4 + (Hash(gx, 7) % 2);
                                    if (ly < depth)
                                    {
                                        c = ly == depth - 1 ? th.tileTopDark : th.tileTop;
                                        if (ly == 0 && th.style != 1) c = Mix(th.tileTop, Color.white, 0.25f);
                                    }
                                }
                                if (dn && ly >= 14) c = th.tileEdge;
                                if (lf && lx == 0) c = th.tileEdge;
                                if (rt && lx == 15) c = th.tileEdge;
                                if (up && ly == 0 && th.style == 1) c = th.tileTop;
                            }
                            px[gy * W + gx] = c;
                        }
                    // trang trí
                    if (up && ty + 1 < lv.H)
                    {
                        for (int lx = 0; lx < 16; lx++)
                        {
                            int hsh = Hash(ox + lx, oy + 3);
                            if (th.style == 0 && hsh % 4 == 0)
                            {
                                int h2 = 1 + hsh % 3;
                                for (int k = 0; k < h2; k++) Put(px, W, H, ox + lx, oy + 16 + k, th.tileTop);
                                if (hsh % 23 == 0) Put(px, W, H, ox + lx, oy + 16 + h2, hsh % 2 == 0 ? Gfx.Rgb(0xFFE14D) : Gfx.Rgb(0xFF7AA8));
                            }
                            else if (th.style == 1 && th.tileTop.r > 200 && th.tileTop.b > 220 && hsh % 5 == 0)
                                Put(px, W, H, ox + lx, oy + 16, Color.white);
                        }
                    }
                    if (dn && ty > 0)
                    {
                        for (int lx = 0; lx < 16; lx++)
                        {
                            int hsh = Hash(ox + lx, oy + 9);
                            if ((th.style == 2 || kind == 2 || (th.name == "Lâu đài băng")) && hsh % 5 == 0)
                            {
                                int len = 2 + hsh % 5;
                                Color32 c = kind == 2 || th.name == "Lâu đài băng" ? iceDk : th.tileFill2;
                                for (int k = 0; k < len; k++) Put(px, W, H, ox + lx, oy - 1 - k, c);
                            }
                        }
                    }
                }

            Texture2D tex = Gfx.MakeTex(W, H, px, FilterMode.Point);
            return Sprite.Create(tex, new Rect(0, 0, W, H), Vector2.zero, 16f, 0, SpriteMeshType.FullRect);
        }

        static void Put(Color32[] px, int W, int H, int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            if (px[y * W + x].a != 0) return;
            px[y * W + x] = c;
        }

        // ------------------------------------------------------------------ Phông nền
        public static void CreateBackdrop(Transform parent, Theme th, Camera cam, LevelDef lv)
        {
            GameObject root = new GameObject("Backdrop");
            root.transform.SetParent(parent, false);
            Backdrop bd = root.AddComponent<Backdrop>();
            bd.Setup(th, cam);
        }

        static Sprite Sky(Theme th)
        {
            int h = 64;
            Color32[] px = new Color32[h * 2];
            for (int y = 0; y < h; y++)
            {
                Color32 c = Mix(th.skyBottom, th.skyTop, y / (float)(h - 1));
                px[y * 2] = c; px[y * 2 + 1] = c;
            }
            return Sprite.Create(Gfx.MakeTex(2, h, px, FilterMode.Bilinear), new Rect(0, 0, 2, h), new Vector2(0.5f, 0.5f), 1f);
        }

        /// <summary>Lớp silhouette lặp lại (rộng 256 px). kind: 0 đồi, 1 thông, 2 măng đá, 3 núi băng, 4 tháp, 5 cột.</summary>
        static Sprite Layer(int kind, Color32 col, int seed)
        {
            int W = 256, H = 96;
            Color32[] px = new Color32[W * H];
            int[] hgt = new int[W];
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W * Mathf.PI * 2f;
                float v = 0f;
                switch (kind)
                {
                    case 0:
                        v = 36f + 14f * Mathf.Sin(u * 2f + seed) + 7f * Mathf.Sin(u * 5f + seed * 2f); break;
                    case 1:
                        {
                            int period = 20;
                            int m = x % period; float tri = Mathf.Abs(m - period / 2f) / (period / 2f);
                            int tree = x / period;
                            float tall = 40f + 22f * ((Hash(tree, seed) % 100) / 100f);
                            v = 16f + (1f - tri) * tall * 0.9f; break;
                        }
                    case 2:
                        {
                            int period = 16;
                            int m = x % period; float tri = Mathf.Abs(m - period / 2f) / (period / 2f);
                            int tree = x / period;
                            float tall = 18f + 36f * ((Hash(tree, seed) % 100) / 100f);
                            v = 8f + (1f - tri) * tall; break;
                        }
                    case 3:
                        {
                            int period = 64;
                            int m = x % period; float tri = Mathf.Abs(m - period / 2f) / (period / 2f);
                            int p = x / period;
                            float tall = 30f + 30f * ((Hash(p, seed) % 100) / 100f);
                            v = 10f + (1f - tri) * tall; break;
                        }
                    case 4:
                        {
                            int period = 32;
                            int p = x / period; int m = x % period;
                            float tall = 34f + 40f * ((Hash(p, seed) % 100) / 100f);
                            bool body = m >= 6 && m < 26;
                            v = body ? tall : 0f;
                            if (body && (m % 6) < 3) v += 4f;   // lỗ chỉa
                            break;
                        }
                    default:
                        {
                            int period = 40;
                            int m = x % period;
                            bool body = m >= 12 && m < 28;
                            v = body ? 86f : 0f;
                            break;
                        }
                }
                hgt[x] = Mathf.Clamp((int)v, 0, H);
            }
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    px[y * W + x] = y < hgt[x] ? col : clear;
            return Sprite.Create(Gfx.MakeTex(W, H, px, FilterMode.Point), new Rect(0, 0, W, H), new Vector2(0f, 0f), 8f);
        }

        static Sprite Decor(Theme th)
        {
            int W = 256, H = 96;
            Color32[] px = new Color32[W * H];
            Color32 clear = new Color32(0, 0, 0, 0);
            for (int i = 0; i < px.Length; i++) px[i] = clear;
            if (th.clouds)
            {
                for (int k = 0; k < 5; k++)
                {
                    int cx = 25 + k * 50 + Hash(k, 3) % 14, cy = 50 + Hash(k, 5) % 36;
                    for (int dx = -14; dx <= 14; dx++)
                        for (int dy = -4; dy <= 5; dy++)
                        {
                            float e = (dx * dx) / 196f + (dy * dy) / 20f;
                            float bump = (Mathf.Abs(dx) < 7 && dy > 0) ? ((dy * dy) / 30f + (dx * dx) / 60f) : e;
                            if (bump < 1f)
                            {
                                int x = (cx + dx + W) % W, y = cy + dy;
                                if (y >= 0 && y < H) px[y * W + x] = new Color32(255, 255, 255, 235);
                            }
                        }
                }
            }
            if (th.stars)
            {
                for (int k = 0; k < 40; k++)
                {
                    int x = Hash(k, 11) % W, y = 20 + Hash(k, 13) % 76;
                    byte a = (byte)(120 + Hash(k, 17) % 130);
                    px[y * W + x] = new Color32(255, 240, 200, a);
                    if (k % 5 == 0 && x + 1 < W) px[y * W + x + 1] = new Color32(255, 240, 200, (byte)(a / 2));
                }
            }
            return Sprite.Create(Gfx.MakeTex(W, H, px, FilterMode.Point), new Rect(0, 0, W, H), new Vector2(0f, 0f), 8f);
        }

        public static Sprite MakeSky(Theme th) { return Sky(th); }
        public static Sprite MakeLayer(int kind, Color32 c, int seed) { return Layer(kind, c, seed); }
        public static Sprite MakeDecor(Theme th) { return Decor(th); }
    }

    /// <summary>Phông nền: bầu trời + các lớp trôi chậm hơn camera.</summary>
    public class Backdrop : MonoBehaviour
    {
        class Lay { public Transform root; public float stick, yOff; public float width; }
        Lay[] lays;
        Transform sky;
        Camera cam;

        public void Setup(Theme th, Camera c)
        {
            cam = c;
            GameObject s = new GameObject("Sky");
            s.transform.SetParent(transform, false);
            SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
            sr.sprite = LevelArt.MakeSky(th); sr.sortingOrder = -100;
            sky = s.transform;

            lays = new Lay[3];
            lays[0] = MakeLay(LevelArt.MakeDecor(th), 0.93f, 0f, -98, true);
            lays[1] = MakeLay(LevelArt.MakeLayer(th.farKind, th.far, 3), 0.75f, 0f, -95, false);
            lays[2] = MakeLay(LevelArt.MakeLayer(th.nearKind, th.near, 7), 0.5f, -1f, -90, false);
        }

        Lay MakeLay(Sprite sp, float stick, float yOff, int order, bool top)
        {
            Lay l = new Lay();
            GameObject g = new GameObject("Layer");
            g.transform.SetParent(transform, false);
            l.root = g.transform; l.stick = stick; l.yOff = top ? 99f : yOff;
            l.width = sp.rect.width / sp.pixelsPerUnit;
            for (int i = -1; i < 4; i++)
            {
                GameObject p = new GameObject("p" + i);
                p.transform.SetParent(g.transform, false);
                p.transform.localPosition = new Vector3(i * l.width, 0f, 0f);
                SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = sp; sr.sortingOrder = order;
            }
            return l;
        }

        void LateUpdate()
        {
            if (cam == null) return;
            Vector3 cp = cam.transform.position;
            float hh = cam.orthographicSize, hw = hh * cam.aspect;
            sky.position = new Vector3(cp.x, cp.y, 0f);
            sky.localScale = new Vector3(hw * 2f + 1f, (hh * 2f + 1f) / 64f, 1f);
            for (int i = 0; i < lays.Length; i++)
            {
                Lay l = lays[i];
                float shift = Mathf.Repeat(cp.x * (1f - l.stick), l.width);
                float y = l.yOff > 90f ? cp.y + hh - 12f : cp.y - hh + l.yOff - 0.5f;
                l.root.position = new Vector3(cp.x - shift - l.width * 0f - hw * 0f, y, 0f);
            }
        }
    }
}
