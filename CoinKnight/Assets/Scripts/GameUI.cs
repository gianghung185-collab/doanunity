using UnityEngine;

namespace CoinKnight
{
    /// <summary>Giao diện (IMGUI): menu, HUD, cửa hàng... Dùng độ phân giải ảo 720p nên co giãn theo mọi màn hình.</summary>
    public partial class Game
    {
        GUIStyle sTitle, sBig, sText, sSmall, sBtn, sBtnSel, sBtnDis, sPanel;
        bool stylesReady;
        float S = 1f, VW = 1280f;
        const float VH = 720f;
        Texture2D darkTex;
        static readonly Color Gold = new Color(1f, 0.85f, 0.25f);

        void InitStyles()
        {
            stylesReady = true;
            sTitle = new GUIStyle(GUI.skin.label) { fontSize = 84, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sBig = new GUIStyle(GUI.skin.label) { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sText = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sSmall = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            sBtn = MakeBtn(new Color(0.12f, 0.16f, 0.32f, 0.95f), Color.white);
            sBtnSel = MakeBtn(new Color(1f, 0.82f, 0.2f, 1f), new Color(0.15f, 0.1f, 0f));
            sBtnDis = MakeBtn(new Color(0.15f, 0.15f, 0.18f, 0.8f), new Color(0.5f, 0.5f, 0.55f));
            sPanel = new GUIStyle(GUI.skin.box);
            sPanel.normal.background = Gfx.Solid(new Color(0.04f, 0.05f, 0.12f, 0.88f));

            darkTex = new Texture2D(128, 128, TextureFormat.RGBA32, false);
            darkTex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[128 * 128];
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float dx = (x + 0.5f) / 64f - 1f, dy = (y + 0.5f) / 64f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - 0.35f) / 0.65f));
                    px[y * 128 + x] = new Color32(0, 0, 0, (byte)(a * 255f));
                }
            darkTex.SetPixels32(px); darkTex.Apply();
        }

        GUIStyle MakeBtn(Color bg, Color fg)
        {
            GUIStyle b = new GUIStyle(GUI.skin.button) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            Texture2D t = Gfx.Solid(bg);
            b.normal.background = t; b.hover.background = t; b.active.background = t; b.focused.background = t;
            b.normal.textColor = fg; b.hover.textColor = fg; b.active.textColor = fg; b.focused.textColor = fg;
            return b;
        }

        // ------------------------------------------------------------------ Tiện ích vẽ
        void Txt(string t, float x, float y, float w, float h, GUIStyle st, Color c)
        {
            Color old = GUI.color;
            Rect r = new Rect(x, y, w, h);
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(x + 2, y + 2, w, h), t, st);
            GUI.color = c;
            GUI.Label(r, t, st);
            GUI.color = old;
        }

        void Box(float x, float y, float w, float h, Color c)
        {
            Color old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Icon(string name, float x, float y, float s)
        {
            GUI.DrawTexture(new Rect(x, y, s, s), Gfx.Tex(name), ScaleMode.ScaleToFit);
        }

        bool Btn(float x, float y, float w, float h, string text, int idx)
        {
            bool en = ItemEnabled(idx);
            bool sel = menuIndex == idx;
            Rect r = new Rect(x, y, w, h);
            Event e = Event.current;
            if (en && (e.type == EventType.MouseMove || e.type == EventType.MouseDrag) && r.Contains(e.mousePosition) && menuIndex != idx)
                menuIndex = idx;
            bool clicked = GUI.Button(r, text, en ? (sel ? sBtnSel : sBtn) : sBtnDis);
            return clicked;
        }

        void Panel(float x, float y, float w, float h)
        {
            GUI.Box(new Rect(x, y, w, h), GUIContent.none, sPanel);
        }

        string Clock(float t)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(t));
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        // ------------------------------------------------------------------ OnGUI
        void OnGUI()
        {
            if (!stylesReady) InitStyles();
            S = Screen.height / VH;
            VW = Screen.width / S;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(S, S, 1f));

            if (state == GS.Playing || state == GS.Paused) DrawHud();
            switch (state)
            {
                case GS.Menu: DrawMenu(); break;
                case GS.Confirm: DrawMenu(); DrawConfirm(); break;
                case GS.LevelSelect: DrawLevelSelect(); break;
                case GS.Paused: DrawPause(); break;
                case GS.LevelDone: DrawLevelDone(); break;
                case GS.Shop: DrawShop(); break;
                case GS.GameOver: DrawGameOver(); break;
                case GS.Victory: DrawVictory(); break;
                case GS.Settings: DrawSettings(); break;
            }
            if (!GameInput.Working)
                Txt("Không đọc được bàn phím: bật Active Input Handling = Both trong Project Settings > Player", 0, VH - 40, VW, 30, sSmall, Color.red);
        }

        // ------------------------------------------------------------------ Menu chính
        void DrawMenu()
        {
            Box(0, 0, VW, VH, new Color(0f, 0f, 0f, 0.25f));
            Txt("COIN KNIGHT", 0, 40, VW, 100, sTitle, Gold);
            Txt("Hiệp Sĩ Xu Vàng", 0, 130, VW, 44, sBig, Color.white);
            GUI.DrawTexture(new Rect(VW / 2 - 56, 185, 112, 112), Gfx.Tex("k_idle0"), ScaleMode.ScaleToFit);
            string[] items = { "Bắt đầu", "Tiếp tục", "Cài đặt", "Thoát" };
            for (int i = 0; i < items.Length; i++)
                if (Btn(VW / 2 - 170, 320 + i * 66, 340, 54, items[i], i)) Activate(i);
            Txt("A/D hoặc ←/→: di chuyển   Space/W: nhảy   Shift: chạy   J: chém   Esc: tạm dừng", 0, VH - 70, VW, 30, sSmall, Color.white);
            Txt("Kỷ lục: " + Session.save.highScore, 0, VH - 40, VW, 30, sSmall, Gold);
        }

        void DrawConfirm()
        {
            Box(0, 0, VW, VH, new Color(0f, 0f, 0f, 0.6f));
            Panel(VW / 2 - 300, 220, 600, 260);
            Txt("Bắt đầu lại từ đầu?", VW / 2 - 300, 235, 600, 50, sBig, Gold);
            Txt("Tiến trình, xu và nâng cấp đã lưu sẽ bị xóa.", VW / 2 - 300, 295, 600, 40, sSmall, Color.white);
            if (Btn(VW / 2 - 270, 380, 250, 54, "Đồng ý", 0)) Activate(0);
            if (Btn(VW / 2 + 20, 380, 250, 54, "Hủy", 1)) Activate(1);
        }

        // ------------------------------------------------------------------ Chọn màn
        void DrawLevelSelect()
        {
            Box(0, 0, VW, VH, new Color(0f, 0f, 0f, 0.45f));
            Txt("CHỌN MÀN CHƠI", 0, 20, VW, 70, sBig, Gold);
            for (int i = 0; i < Cfg.LevelCount; i++)
            {
                int cx = i % 3, cy = i / 3;
                float x = VW / 2 - 480 + cx * 330, y = 120 + cy * 220;
                bool open = i < Session.save.unlocked;
                bool sel = menuIndex == i;
                Rect r = new Rect(x, y, 300, 190);
                Event e = Event.current;
                if (open && (e.type == EventType.MouseMove) && r.Contains(e.mousePosition)) menuIndex = i;
                Box(x - (sel ? 4 : 0), y - (sel ? 4 : 0), 300 + (sel ? 8 : 0), 190 + (sel ? 8 : 0), sel ? Gold : new Color(0.3f, 0.35f, 0.55f, 1f));
                Box(x, y, 300, 190, open ? new Color(0.08f, 0.1f, 0.22f, 1f) : new Color(0.1f, 0.1f, 0.12f, 1f));
                Theme th = Themes.All[i];
                Txt(i == 5 ? "BOSS" : "MÀN " + (i + 1), x, y + 8, 300, 40, sText, open ? Gold : Color.gray);
                Txt(open ? th.name : "Chưa mở khóa", x, y + 55, 300, 34, sSmall, open ? Color.white : Color.gray);
                if (open)
                    for (int s = 0; s < 3; s++)
                        GUI.DrawTexture(new Rect(x + 95 + s * 40, y + 110, 36, 36), Gfx.Tex(s < Session.save.stars[i] ? "star_on" : "star_off"), ScaleMode.ScaleToFit);
                if (open && GUI.Button(r, GUIContent.none, GUIStyle.none)) Activate(i);
            }
            if (Btn(VW / 2 - 120, 600, 240, 54, "Quay lại", Cfg.LevelCount)) Activate(Cfg.LevelCount);
        }

        // ------------------------------------------------------------------ HUD
        void DrawHud()
        {
            if (world == null) return;
            Player p = world.player;
            if (world.lv.dark && p != null) DrawDark(p);

            // trên trái: tim + mạng
            for (int i = 0; i < p.maxHearts; i++)
                Icon(i < p.hearts ? "heart_full" : "heart_empty", 16 + i * 42, 12, 40);
            Icon("k_idle0", 14, 56, 36);
            Txt("x " + Session.lives, 52, 56, 100, 36, sText, Color.white);

            // giữa trên: đồng hồ
            if (world.lv.time > 0)
            {
                Color tc = world.timeLeft < 30f ? Color.red : Color.white;
                Txt("THỜI GIAN", VW / 2 - 100, 4, 200, 24, sSmall, Gold);
                Txt(Clock(world.timeLeft), VW / 2 - 100, 24, 200, 44, sBig, tc);
            }

            // trên phải: xu + điểm
            Icon("coinc2", VW - 250, 14, 32);
            Txt(world.coinsGot + " / " + world.coinsTotal, VW - 214, 12, 190, 36, sText, Gold);
            Txt("ĐIỂM " + (Session.runScore + world.score), VW - 304, 50, 290, 36, sText, Color.white);
            Txt("VÍ " + Session.save.wallet, VW - 304, 84, 290, 30, sSmall, Gold);

            // dưới trái: vật phẩm đang kích hoạt
            float bx = 16, by = VH - 54;
            if (p.shield > 0f) { Icon("shield", bx, by, 40); Txt(Mathf.CeilToInt(p.shield) + "s", bx + 40, by, 60, 40, sText, Color.white); bx += 110; }
            if (p.boots > 0f) { Icon("boots", bx, by, 40); Txt(Mathf.CeilToInt(p.boots) + "s", bx + 40, by, 60, 40, sText, Color.white); bx += 110; }
            if (p.magnet > 0f) { Icon("magnet", bx, by, 40); Txt(Mathf.CeilToInt(p.magnet) + "s", bx + 40, by, 60, 40, sText, Color.white); bx += 110; }
            if (p.hasKey) { Icon("key", bx, by, 40); bx += 60; }

            // thanh máu boss
            if (world.boss != null && !world.boss.dead)
            {
                float w = 520, x = VW / 2 - w / 2, y = VH - 54;
                Box(x - 3, y - 3, w + 6, 30, Color.black);
                Box(x, y, w, 24, new Color(0.3f, 0.05f, 0.05f));
                Box(x, y, w * Mathf.Clamp01(world.boss.hp / (float)world.boss.maxHp), 24, new Color(0.9f, 0.15f, 0.2f));
                Txt("CHÚA TỂ BÓNG TỐI", x, y - 28, w, 26, sSmall, Color.white);
            }

            if (world.msgT > 0f && world.msg.Length > 0)
                Txt(world.msg, 0, 108, VW, 40, sText, Gold);

            if (bannerT > 0f && state == GS.Playing)
            {
                float a = Mathf.Clamp01(bannerT / 1f);
                Color c = new Color(1f, 1f, 1f, a);
                Txt(banner, 0, 190, VW, 60, sBig, new Color(1f, 0.85f, 0.25f, a));
                string[] tips = bannerTip.Split('|');
                for (int i = 0; i < tips.Length; i++) Txt(tips[i], 0, 255 + i * 34, VW, 34, sText, c);
            }
        }

        void DrawDark(Player p)
        {
            Vector3 sp = cam.WorldToScreenPoint(new Vector3(p.pos.x, p.pos.y + 0.6f, 0f));
            float gx = sp.x / S, gy = (Screen.height - sp.y) / S;
            float tile = VH / (cam.orthographicSize * 2f);
            float R = (6.5f + Mathf.Sin(Time.time * 9f) * 0.12f) * tile;
            Color old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.94f);
            GUI.DrawTexture(new Rect(gx - R, gy - R, R * 2f, R * 2f), darkTex);
            GUI.color = new Color(0f, 0f, 0f, 0.94f);
            Texture2D w = Texture2D.whiteTexture;
            if (gy - R > 0) GUI.DrawTexture(new Rect(0, 0, VW, gy - R), w);
            if (gy + R < VH) GUI.DrawTexture(new Rect(0, gy + R, VW, VH - (gy + R)), w);
            float y0 = Mathf.Max(0f, gy - R), y1 = Mathf.Min(VH, gy + R);
            if (gx - R > 0) GUI.DrawTexture(new Rect(0, y0, gx - R, y1 - y0), w);
            if (gx + R < VW) GUI.DrawTexture(new Rect(gx + R, y0, VW - (gx + R), y1 - y0), w);
            GUI.color = old;
        }

        // ------------------------------------------------------------------ Tạm dừng
        void DrawPause()
        {
            Box(0, 0, VW, VH, new Color(0f, 0f, 0f, 0.55f));
            Panel(VW / 2 - 230, 150, 460, 430);
            Txt("TẠM DỪNG", VW / 2 - 230, 165, 460, 60, sBig, Gold);
            string[] items = { "Tiếp tục", "Chơi lại màn", "Cài đặt", "Về menu" };
            for (int i = 0; i < items.Length; i++)
                if (Btn(VW / 2 - 160, 250 + i * 72, 320, 56, items[i], i)) Activate(i);
        }

        // ------------------------------------------------------------------ Cài đặt
        void DrawSettings()
        {
            Box(0, 0, VW, VH, new Color(0f, 0f, 0f, 0.7f));
            Panel(VW / 2 - 330, 140, 660, 420);
            Txt("CÀI ĐẶT", VW / 2 - 330, 155, 660, 60, sBig, Gold);
            DrawSlider("Nhạc nền", 0, 250, ref Session.save.musicVol);
            DrawSlider("Hiệu ứng âm thanh", 1, 340, ref Session.save.sfxVol);
            Sfx.ApplyVolumes();
            if (Btn(VW / 2 - 130, 450, 260, 56, "Quay lại", 2)) Activate(2);
            Txt("Dùng ←/→ để chỉnh âm lượng", 0, 520, VW, 30, sSmall, Color.white);
        }

        void DrawSlider(string label, int idx, float y, ref float v)
        {
            bool sel = menuIndex == idx;
            Txt(label, VW / 2 - 300, y, 600, 34, sText, sel ? Gold : Color.white);
            Rect r = new Rect(VW / 2 - 250, y + 44, 500, 24);
            float nv = GUI.HorizontalSlider(r, v, 0f, 1f);
            if (Mathf.Abs(nv - v) > 0.001f) { v = nv; menuIndex = idx; }
            Txt(Mathf.RoundToInt(v * 100f) + "%", VW / 2 + 260, y + 38, 80, 34, sSmall, Color.white);
        }

        // ------------------------------------------------------------------ Qua màn
        void DrawLevelDone()
        {
            Box(0, 0, VW, VH, new Color(0f, 0f, 0f, 0.6f));
            Panel(VW / 2 - 360, 60, 720, 600);
            Txt("HOÀN THÀNH MÀN " + (Session.currentLevel + 1) + "!", VW / 2 - 360, 75, 720, 60, sBig, Gold);
            for (int s = 0; s < 3; s++)
                GUI.DrawTexture(new Rect(VW / 2 - 66 + s * 46, 140, 42, 42), Gfx.Tex(s < doneStars ? "star_on" : "star_off"), ScaleMode.ScaleToFit);
            string[] l = {
                "Xu thu thập:   " + doneCoins + " / " + doneTotal,
                "Quái đã diệt:   " + doneKills,
                "Thời gian chơi:   " + Clock(doneTime),
                "Thưởng thời gian:   +" + doneTimeBonus,
                "Thưởng đủ 100% xu:   +" + doneCoinBonus,
                "Điểm màn:   " + doneLevelScore,
                "Tổng điểm:   " + Session.runScore
            };
            for (int i = 0; i < l.Length; i++) Txt(l[i], VW / 2 - 300, 195 + i * 40, 600, 36, sText, i >= 5 ? Gold : Color.white);
            string[] items = { "Cửa hàng", "Chơi lại màn", "Về menu" };
            for (int i = 0; i < items.Length; i++)
                if (Btn(VW / 2 - 160, 490 + i * 56, 320, 48, items[i], i)) Activate(i);
        }

        // ------------------------------------------------------------------ Cửa hàng
        void DrawShop()
        {
            SaveData s = Session.save;
            Box(0, 0, VW, VH, new Color(0f, 0f, 0f, 0.65f));
            Txt("CỬA HÀNG NÂNG CẤP", 0, 14, VW, 60, sBig, Gold);
            Icon("coinc0", VW / 2 - 90, 76, 30);
            Txt("Xu hiện có: " + s.wallet, VW / 2 - 50, 72, 300, 36, sText, Gold);
            string[] names = { "Thêm 1 tim máu (tối đa +3)", "Kiếm sắc (+1 sát thương)", "Nhảy đôi", "Nam châm vĩnh viễn" };
            string[] descs = { "Tăng máu tối đa.", "Chém mạnh hơn, hạ quái nhanh hơn.", "Mở khóa nhảy lần hai trên không.", "Hút xu trong bán kính nhỏ." };
            string[] icons = { "heart_full", "sword", "wings", "magnet" };
            string[] owned = { s.extraHearts + "/3", s.sword >= 1 ? "Đã mua" : "", s.doubleJump ? "Đã mua" : "", s.magnet ? "Đã mua" : "" };
            for (int i = 0; i < 4; i++)
            {
                float y = 120 + i * 100;
                bool sel = menuIndex == i;
                Rect r = new Rect(VW / 2 - 400, y, 800, 88);
                Event e = Event.current;
                if (e.type == EventType.MouseMove && r.Contains(e.mousePosition)) menuIndex = i;
                Box(r.x - (sel ? 3 : 0), r.y - (sel ? 3 : 0), r.width + (sel ? 6 : 0), r.height + (sel ? 6 : 0), sel ? Gold : new Color(0.3f, 0.35f, 0.55f));
                Box(r.x, r.y, r.width, r.height, new Color(0.08f, 0.1f, 0.22f));
                GUI.DrawTexture(new Rect(r.x + 14, r.y + 12, 64, 64), Gfx.Tex(icons[i]), ScaleMode.ScaleToFit);
                GUIStyle left = new GUIStyle(sText) { alignment = TextAnchor.MiddleLeft };
                GUIStyle leftS = new GUIStyle(sSmall) { alignment = TextAnchor.MiddleLeft };
                Txt(names[i], r.x + 96, r.y + 8, 500, 40, left, Color.white);
                Txt(descs[i], r.x + 96, r.y + 46, 500, 34, leftS, new Color(0.8f, 0.85f, 1f));
                Txt(owned[i], r.x + 560, r.y + 6, 220, 30, sSmall, Gold);
                Txt(ShopPrice[i] + " xu", r.x + 560, r.y + 36, 220, 44, sText, s.wallet >= ShopPrice[i] ? Gold : Color.gray);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Activate(i);
            }
            if (shopMsgT > 0f) Txt(shopMsg, 0, 524, VW, 34, sText, Color.white);
            string nxt = Session.currentLevel + 1 >= Cfg.LevelCount - 1 && Session.currentLevel + 1 == 5 ? "Đấu Boss" : "Màn tiếp theo";
            if (Btn(VW / 2 - 330, 580, 320, 56, nxt, 4)) Activate(4);
            if (Btn(VW / 2 + 10, 580, 320, 56, "Về menu", 5)) Activate(5);
        }

        // ------------------------------------------------------------------ Thua / thắng
        void DrawGameOver()
        {
            Box(0, 0, VW, VH, new Color(0f, 0f, 0f, 0.75f));
            Txt("GAME OVER", 0, 130, VW, 100, sTitle, new Color(1f, 0.3f, 0.3f));
            Txt("Bạn đã hết 3 mạng.", 0, 240, VW, 40, sText, Color.white);
            if (Btn(VW / 2 - 160, 340, 320, 56, "Thử lại", 0)) Activate(0);
            if (Btn(VW / 2 - 160, 410, 320, 56, "Về menu", 1)) Activate(1);
        }

        void DrawVictory()
        {
            Box(0, 0, VW, VH, new Color(0f, 0f, 0f, 0.7f));
            Panel(VW / 2 - 400, 60, 800, 600);
            Txt("CHIẾN THẮNG!", VW / 2 - 400, 75, 800, 90, sTitle, Gold);
            GUI.DrawTexture(new Rect(VW / 2 - 40, 170, 80, 80), Gfx.Tex("gem"), ScaleMode.ScaleToFit);
            Txt("Chúa Tể Bóng Tối đã bị đánh bại, Viên Ngọc Vàng được khôi phục.", VW / 2 - 380, 260, 760, 40, sSmall, Color.white);
            Txt("Hiệp sĩ Kai đã đem lại hòa bình cho vương quốc Aurelia!", VW / 2 - 380, 295, 760, 40, sSmall, Color.white);
            Txt("Điểm màn boss: " + doneLevelScore, 0, 360, VW, 40, sText, Color.white);
            Txt("Tổng điểm: " + Session.runScore, 0, 405, VW, 40, sText, Gold);
            Txt("Kỷ lục: " + Session.save.highScore, 0, 450, VW, 40, sText, Gold);
            if (Btn(VW / 2 - 160, 540, 320, 60, "Về menu", 0)) Activate(0);
        }
    }
}
