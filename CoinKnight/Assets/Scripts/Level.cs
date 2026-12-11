using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoinKnight
{
    /// <summary>Dữ liệu một màn chơi, đọc từ Assets/Resources/Levels/levelN.txt (có thể tự chỉnh sửa bằng Notepad).</summary>
    public class LevelDef
    {
        public int index;
        public string name = "", tip = "";
        public int theme, time;
        public bool dark, boss;
        public int W, H;
        public char[,] map;     // map[x, ty]  (ty = 0 là hàng dưới cùng)
        public byte[,] tiles;   // 0 trống, 1 đặc, 2 băng, 3 bục xuyên (one-way)

        public char At(int x, int ty)
        {
            if (x < 0 || x >= W || ty < 0 || ty >= H) return '.';
            return map[x, ty];
        }

        public bool Solid(int x, int ty)
        {
            if (x < 0 || x >= W) return true;
            if (ty < 0 || ty >= H) return false;
            byte t = tiles[x, ty];
            return t == 1 || t == 2;
        }

        public bool OneWay(int x, int ty)
        {
            if (x < 0 || x >= W || ty < 0 || ty >= H) return false;
            return tiles[x, ty] == 3;
        }

        public bool Ice(int x, int ty)
        {
            if (x < 0 || x >= W || ty < 0 || ty >= H) return false;
            return tiles[x, ty] == 2;
        }

        public void SetTile(int x, int ty, byte v)
        {
            if (x < 0 || x >= W || ty < 0 || ty >= H) return;
            tiles[x, ty] = v;
        }

        /// <summary>Cạnh dưới của ô đặc đầu tiên phía trên (dùng cho dây nhện).</summary>
        public float CeilingBottom(int x, int fromTy)
        {
            for (int ty = fromTy; ty < H; ty++)
                if (Solid(x, ty)) return ty;
            return H;
        }
    }

    public static class LevelLoader
    {
        public static LevelDef Load(int index)
        {
            TextAsset ta = Resources.Load<TextAsset>("Levels/level" + (index + 1));
            if (ta == null) throw new Exception("Không tìm thấy Resources/Levels/level" + (index + 1) + ".txt");
            return Parse(ta.text, index);
        }

        public static LevelDef Parse(string text, int index)
        {
            LevelDef d = new LevelDef();
            d.index = index;
            List<string> rows = new List<string>();
            string[] lines = text.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string ln = lines[i];
                if (ln.StartsWith("@"))
                {
                    int eq = ln.IndexOf('=');
                    if (eq < 0) continue;
                    string k = ln.Substring(1, eq - 1).Trim().ToLowerInvariant();
                    string v = ln.Substring(eq + 1).Trim();
                    switch (k)
                    {
                        case "name": d.name = v; break;
                        case "tip": d.tip = v; break;
                        case "theme": int.TryParse(v, out d.theme); break;
                        case "time": int.TryParse(v, out d.time); break;
                        case "dark": d.dark = v == "1"; break;
                        case "boss": d.boss = v == "1"; break;
                    }
                }
                else if (ln.Length > 0 && !ln.StartsWith("//"))
                    rows.Add(ln);
            }

            d.H = rows.Count;
            d.W = 0;
            for (int i = 0; i < rows.Count; i++) d.W = Math.Max(d.W, rows[i].Length);
            d.map = new char[d.W, d.H];
            d.tiles = new byte[d.W, d.H];
            for (int r = 0; r < d.H; r++)
            {
                int ty = d.H - 1 - r;
                for (int x = 0; x < d.W; x++)
                {
                    char ch = x < rows[r].Length ? rows[r][x] : '.';
                    if (ch == ' ') ch = '.';
                    d.map[x, ty] = ch;
                    byte t = 0;
                    if (ch == '#') t = 1;
                    else if (ch == 'I') t = 2;
                    else if (ch == '-') t = 3;
                    d.tiles[x, ty] = t;
                }
            }
            return d;
        }
    }
}
