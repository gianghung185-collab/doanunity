using System;
using System.Collections.Generic;
using UnityEngine;

namespace CoinKnight
{
    /// <summary>Một màn chơi đang chạy: dựng bản đồ, cập nhật thực thể, luật chơi, camera.</summary>
    public class World : MonoBehaviour
    {
        public LevelDef lv;
        public Theme theme;
        public Player player;
        public Boss boss;
        public Camera cam;
        public readonly List<Entity> ents = new List<Entity>();
        public readonly List<Enemy> enemies = new List<Enemy>();
        public readonly List<Platform> platforms = new List<Platform>();
        public readonly List<Projectile> projectiles = new List<Projectile>();
        readonly List<Entity> pending = new List<Entity>();
        bool ticking;
        Transform entRoot;

        public Vector2 checkpoint;
        public float timeLeft;
        public int coinsGot, coinsTotal, killCount, score;
        public int result;                  // 0 đang chơi, 1 hoàn thành, 2 game over
        public string msg = ""; public float msgT;
        public float elapsed;
        float shakeT, shakeAmp, bossT = -1f;
        Vector2 camPos;

        // ------------------------------------------------------------------ Dựng màn
        public void Build(LevelDef def, Camera camera)
        {
            lv = def; cam = camera;
            theme = Themes.All[Mathf.Clamp(def.theme, 0, Themes.All.Length - 1)];
            timeLeft = def.time;

            LevelArt.CreateBackdrop(transform, theme, cam, def);

            GameObject tg = new GameObject("Tiles");
            tg.transform.SetParent(transform, false);
            SpriteRenderer tsr = tg.AddComponent<SpriteRenderer>();
            tsr.sprite = LevelArt.BakeTiles(lv, theme);
            tsr.sortingOrder = 0;

            entRoot = new GameObject("Entities").transform;
            entRoot.SetParent(transform, false);

            // 1) bục di chuyển / bục vỡ
            bool[,] used = new bool[lv.W, lv.H];
            for (int ty = 0; ty < lv.H; ty++)
                for (int x = 0; x < lv.W; x++)
                {
                    char ch = lv.At(x, ty);
                    if (ch == 'c')
                    {
                        Add<Platform>(new Vector2(x + 0.5f, ty + 1f), p => { p.kind = Platform.Kind.Crumble; p.tiles = 1; });
                    }
                    else if ((ch == '~' || ch == '=') && !used[x, ty])
                    {
                        int n = 0;
                        while (lv.At(x + n, ty) == ch) { used[x + n, ty] = true; n++; }
                        int w = n; float amp = ch == '~' ? 2.5f : 1.5f; float ph = (x % 2) * Mathf.PI;
                        Add<Platform>(new Vector2(x + w * 0.5f, ty + 1f), p => { p.kind = Platform.Kind.Moving; p.tiles = w; p.amp = amp; p.phase = ph; });
                    }
                }

            // 2) người chơi
            Vector2 start = new Vector2(2.5f, 3f);
            for (int ty = 0; ty < lv.H; ty++)
                for (int x = 0; x < lv.W; x++)
                    if (lv.At(x, ty) == 'P') start = new Vector2(x + 0.5f, ty);
            checkpoint = start;
            player = Add<Player>(start, null);

            // 3) phần còn lại
            for (int ty = 0; ty < lv.H; ty++)
                for (int x = 0; x < lv.W; x++)
                {
                    char ch = lv.At(x, ty);
                    Vector2 b = new Vector2(x + 0.5f, ty), c = new Vector2(x + 0.5f, ty + 0.5f);
                    switch (ch)
                    {
                        case 'S': Add<Slime>(b, null); break;
                        case 'b': Add<Bat>(b + new Vector2(0f, 0.2f), null); break;
                        case 'p': Add<Spider>(b, null); break;
                        case 'K': Add<Skeleton>(b, null); break;
                        case 'M': Add<Mage>(b, null); break;
                        case 'X': Add<Boss>(b, null); break;
                        case '^': Add<Spike>(b, null); break;
                        case 's': Add<PopSpike>(b, null); break;
                        case 'O': Add<Saw>(c, null); break;
                        case 'F': Add<FireColumn>(b, null); break;
                        case 'L': Add<Lava>(b, null); break;
                        case 'D': if (lv.At(x, ty - 1) != 'D') Add<Door>(b, null); break;
                        case 'C': Add<Checkpoint>(b, null); break;
                        case 'E': Add<Goal>(b, null); break;
                        case 'o': AddItem(ItemKind.Copper, c, false); coinsTotal++; break;
                        case '$': AddItem(ItemKind.Silver, c, false); coinsTotal++; break;
                        case 'G': AddItem(ItemKind.BigGold, c, false); coinsTotal++; break;
                        case 'h': AddItem(ItemKind.Potion, b, false); break;
                        case 'H': AddItem(ItemKind.GoldHeart, b, false); break;
                        case 'z': AddItem(ItemKind.Shield, b, false); break;
                        case 'y': AddItem(ItemKind.Boots, b, false); break;
                        case 'n': AddItem(ItemKind.Magnet, b, false); break;
                        case 'k': AddItem(ItemKind.Key, b, false); break;
                    }
                }
            MergePending();
            camPos = new Vector2(player.pos.x, player.pos.y + 2f);
            UpdateCamera(1f);
        }

        void AddItem(ItemKind k, Vector2 p, bool bonus)
        {
            Add<Pickup>(p, it => { it.kind = k; it.bonus = bonus; });
        }

        public T Add<T>(Vector2 pos, Action<T> setup) where T : Entity
        {
            GameObject go = new GameObject(typeof(T).Name);
            go.transform.SetParent(entRoot, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            T e = go.AddComponent<T>();
            e.world = this;
            if (setup != null) setup(e);
            e.Init();
            if (ticking) pending.Add(e); else ents.Add(e);
            return e;
        }

        void MergePending()
        {
            if (pending.Count > 0) { ents.AddRange(pending); pending.Clear(); }
        }

        // ------------------------------------------------------------------ Mô phỏng
        public void Step(float dt)
        {
            if (result != 0 && bossT < 0f) return;
            elapsed += dt;
            if (msgT > 0f) msgT -= dt;

            if (lv.time > 0 && result == 0 && player != null && !player.dying && bossT < 0f)
            {
                timeLeft -= dt;
                if (timeLeft <= 0f) { timeLeft = 0f; Msg("Hết thời gian!"); player.Kill(); }
            }
            if (bossT >= 0f)
            {
                bossT -= dt;
                if (bossT < 0f && result == 0) { result = 1; Sfx.Play("win"); }
            }

            ticking = true;
            for (int i = 0; i < ents.Count; i++)
            {
                Entity e = ents[i];
                if (e != null && !e.dead) e.Tick(dt);
            }
            ticking = false;
            MergePending();
            Cleanup();
        }

        void Cleanup()
        {
            bool any = false;
            for (int i = 0; i < ents.Count; i++) if (ents[i].dead) { any = true; break; }
            if (!any) return;
            for (int i = ents.Count - 1; i >= 0; i--)
                if (ents[i].dead) { Destroy(ents[i].gameObject); ents.RemoveAt(i); }
            enemies.RemoveAll(e => e == null || e.dead);
            platforms.RemoveAll(e => e == null || e.dead);
            projectiles.RemoveAll(e => e == null || e.dead);
        }

        // ------------------------------------------------------------------ Luật chơi
        public void CollectCoin(ItemKind k, bool bonus)
        {
            int val = k == ItemKind.Copper ? 1 : (k == ItemKind.Silver ? 5 : 20);
            int pts = k == ItemKind.Copper ? 10 : (k == ItemKind.Silver ? 50 : 200);
            if (!bonus) coinsGot++;
            score += pts;
            Session.save.wallet += val;
            Session.lifeCoins += val;
            while (Session.lifeCoins >= Cfg.ExtraLifeCoins)
            {
                Session.lifeCoins -= Cfg.ExtraLifeCoins;
                Session.lives++;
                Msg("+1 mạng! (đủ 100 xu)");
                Sfx.Play("power");
            }
            Sfx.Play(k == ItemKind.Copper ? "coin" : (k == ItemKind.Silver ? "silver" : "gold"), 0.6f);
        }

        public void AddScore(int s) { score += s; }

        public void SpawnDrop(Vector2 p)
        {
            float r = UnityEngine.Random.value;
            if (r < 0.35f) Add<Pickup>(p + new Vector2(0f, 0.4f), it => { it.kind = ItemKind.Copper; it.bonus = true; });
            else if (r < 0.46f) Add<Pickup>(p, it => { it.kind = ItemKind.Potion; });
        }

        public void Msg(string s) { msg = s; msgT = 3f; }

        public void Shake(float amp) { shakeAmp = Mathf.Max(shakeAmp, amp); shakeT = 0.3f; }

        public void OnPlayerDying() { }

        public void OnPlayerDead()
        {
            Session.lives--;
            if (Session.lives <= 0)
            {
                result = 2;
                Sfx.Play("lose");
                return;
            }
            player.Respawn(checkpoint);
            if (lv.time > 0 && timeLeft < 60f) timeLeft = 60f;
            Msg("Hồi sinh tại điểm lưu - còn " + Session.lives + " mạng");
        }

        public void OnGoal()
        {
            if (result != 0) return;
            result = 1;
            Sfx.Play("win");
            Sfx.StopMusic();
        }

        public void OnBossDefeated()
        {
            bossT = 2.8f;
            if (player != null) player.invuln = 99f;
            Sfx.StopMusic();
            Msg("Chúa Tể Bóng Tối đã bị đánh bại!");
        }

        // ------------------------------------------------------------------ Camera
        public void UpdateCamera(float dt)
        {
            if (cam == null || player == null) return;
            float hh = cam.orthographicSize, hw = hh * cam.aspect;
            Vector2 target = new Vector2(player.pos.x + player.facing * 2f, player.pos.y + 1.8f);
            float k = dt >= 1f ? 1f : 1f - Mathf.Exp(-6f * dt);
            camPos = Vector2.Lerp(camPos, target, k);
            float minX = hw, maxX = lv.W - hw, minY = hh, maxY = lv.H - hh;
            float cx = maxX < minX ? lv.W * 0.5f : Mathf.Clamp(camPos.x, minX, maxX);
            float cy = maxY < minY ? lv.H * 0.5f : Mathf.Clamp(camPos.y, minY, maxY);
            Vector2 off = Vector2.zero;
            if (shakeT > 0f)
            {
                shakeT -= dt;
                off = new Vector2(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)) * shakeAmp * Mathf.Clamp01(shakeT / 0.3f);
                if (shakeT <= 0f) shakeAmp = 0f;
            }
            cam.transform.position = new Vector3(cx + off.x, cy + off.y, -10f);
        }

        public void Dispose() { Destroy(gameObject); }
    }
}
