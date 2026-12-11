using UnityEngine;

namespace CoinKnight
{
    /// <summary>Các thông số vật lý/gameplay. 1 đơn vị Unity = 1 ô (32 px trong bản thiết kế).</summary>
    public static class Cfg
    {
        // Theo bản phân tích thiết kế: 200 / 320 px/s, 1200 / 1600 px/s², trọng lực 1800 px/s² (1 ô = 32 px)
        public const float Walk = 6.25f;
        public const float Run = 10f;
        public const float Accel = 37.5f;
        public const float Decel = 50f;
        public const float IceAccel = 9f;
        public const float IceDecel = 2.5f;
        public const float Gravity = 56.25f;
        public const float MaxFall = 26f;

        public const float JumpV = 20f;
        public const float DoubleJumpV = 17f;
        public const float StompV = 14f;
        public const float Coyote = 0.1f;       // khoảng nhảy ân hạn
        public const float JumpBuffer = 0.1f;   // đệm lệnh nhảy
        public const float Invuln = 1.5f;       // bất tử sau khi bị thương

        public const float ShieldTime = 15f;
        public const float BootsTime = 10f;
        public const float MagnetTime = 10f;

        public const int LevelCount = 6;        // 5 màn + 1 màn boss
        public const int ExtraLifeCoins = 100;
    }

    public class Theme
    {
        public string name;
        public Color32 skyTop, skyBottom;
        public Color32 tileTop, tileTopDark, tileFill, tileFill2, tileEdge;
        public Color32 far, near;
        public int style;          // 0 = đất, 1 = gạch, 2 = đá
        public int farKind, nearKind;
        public bool clouds, stars;
        public int bpm, root;
        public bool minor;
    }

    public static class Themes
    {
        public static readonly Theme[] All = Build();

        static Color32 C(int rgb)
        {
            return new Color32((byte)((rgb >> 16) & 255), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), 255);
        }

        static Theme[] Build()
        {
            return new Theme[]
            {
                new Theme { name = "Đồng cỏ", skyTop = C(0x4FA8EE), skyBottom = C(0xCFEBFF),
                    tileTop = C(0x58C84C), tileTopDark = C(0x2F8F3A), tileFill = C(0x8A5A32), tileFill2 = C(0x754A27), tileEdge = C(0x3E2713),
                    far = C(0xA5DCA8), near = C(0x74C27A), style = 0, farKind = 0, nearKind = 0, clouds = true, bpm = 132, root = 60, minor = false },
                new Theme { name = "Khu rừng", skyTop = C(0x2C7A6A), skyBottom = C(0xA6DFA6),
                    tileTop = C(0x3BA043), tileTopDark = C(0x1F6B2E), tileFill = C(0x6B4A2B), tileFill2 = C(0x5A3C22), tileEdge = C(0x2E1D0E),
                    far = C(0x4E9E68), near = C(0x2A7A4A), style = 0, farKind = 1, nearKind = 1, clouds = true, bpm = 120, root = 57, minor = false },
                new Theme { name = "Hang động", skyTop = C(0x120E1D), skyBottom = C(0x2E2548),
                    tileTop = C(0x7A7194), tileTopDark = C(0x544C6E), tileFill = C(0x4A435F), tileFill2 = C(0x3C364F), tileEdge = C(0x1F1A2E),
                    far = C(0x261F3A), near = C(0x31294A), style = 2, farKind = 2, nearKind = 2, stars = true, bpm = 104, root = 52, minor = true },
                new Theme { name = "Lâu đài băng", skyTop = C(0x8FBDEE), skyBottom = C(0xE9F6FF),
                    tileTop = C(0xE6FAFF), tileTopDark = C(0xA8DDF2), tileFill = C(0x8EC9EA), tileFill2 = C(0x79B8DD), tileEdge = C(0x4A8DB8),
                    far = C(0xB9D8F0), near = C(0x93BEE0), style = 1, farKind = 3, nearKind = 4, clouds = true, bpm = 116, root = 62, minor = true },
                new Theme { name = "Pháo đài bóng tối", skyTop = C(0x2A0F33), skyBottom = C(0x6E2842),
                    tileTop = C(0x7A5690), tileTopDark = C(0x56396E), tileFill = C(0x432C58), tileFill2 = C(0x37244A), tileEdge = C(0x1B1128),
                    far = C(0x3C1E48), near = C(0x2B1536), style = 1, farKind = 4, nearKind = 4, stars = true, bpm = 138, root = 55, minor = true },
                new Theme { name = "Sảnh ngai vàng", skyTop = C(0x100618), skyBottom = C(0x3D1028),
                    tileTop = C(0xD9AE3E), tileTopDark = C(0x9C7A22), tileFill = C(0x4E1F32), tileFill2 = C(0x3F1827), tileEdge = C(0x1C0A12),
                    far = C(0x2B0F1E), near = C(0x1D0913), style = 1, farKind = 5, nearKind = 5, stars = true, bpm = 150, root = 50, minor = true },
            };
        }
    }
}
