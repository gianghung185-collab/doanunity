using UnityEngine;

namespace CoinKnight
{
    // ------------------------------------------------------------------ Gai tĩnh
    public class Spike : Entity
    {
        Rect box;
        public override void Init()
        {
            AddSR(Gfx.Spr("spike"), 2);
            Vector3 p = transform.position;
            box = new Rect(p.x - 0.4f, p.y, 0.8f, 0.5f);
        }
        public override void Tick(float dt)
        {
            if (!Near(20f)) return;
            Player pl = world.player;
            if (pl != null && !pl.dying && Hit(box, pl.HurtBox)) pl.Hurt(1, transform.position.x);
        }
    }

    // ------------------------------------------------------------------ Gai thò ra theo chu kỳ
    public class PopSpike : Entity
    {
        SpriteRenderer sr; Sprite[] fr; Rect box; float t; bool up;
        const float Cycle = 2.7f;
        public override void Init()
        {
            fr = Gfx.Seq("pspike", 3);
            sr = AddSR(fr[0], 2);
            Vector3 p = transform.position;
            box = new Rect(p.x - 0.4f, p.y, 0.8f, 0.55f);
        }
        public override void Tick(float dt)
        {
            if (!Near(20f)) return;
            t += dt;
            float c = t % Cycle;
            if (c < 1.4f) { sr.sprite = fr[0]; up = false; }
            else if (c < 1.7f) { sr.sprite = fr[1]; up = false; }
            else { if (!up) Sfx.Play("pop", 0.3f); sr.sprite = fr[2]; up = true; }
            Player pl = world.player;
            if (up && pl != null && !pl.dying && Hit(box, pl.HurtBox)) pl.Hurt(1, transform.position.x);
        }
    }

    // ------------------------------------------------------------------ Cưa quay trên đường ray
    public class Saw : Entity
    {
        float home, y, t, amp = 2.5f;
        public override void Init()
        {
            Vector3 p = transform.position;
            home = p.x; y = p.y;
            AddSR(Gfx.Spr("saw"), 4);
            int n = Mathf.CeilToInt(amp * 2f) + 1;
            for (int i = 0; i < n; i++)
            {
                GameObject g = new GameObject("rail");
                g.transform.SetParent(transform.parent, false);
                g.transform.position = new Vector3(home - amp + i, y, 0f);
                SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = Gfx.Spr("rail"); sr.sortingOrder = 1;
            }
            t = home * 0.3f;
        }
        public override void Tick(float dt)
        {
            if (!Near(25f)) return;
            t += dt;
            float x = home + Mathf.Sin(t * 1.6f) * amp;
            transform.position = new Vector3(x, y, 0f);
            transform.Rotate(0f, 0f, -540f * dt);
            Player pl = world.player;
            if (pl != null && !pl.dying)
            {
                Rect b = new Rect(x - 0.42f, y - 0.42f, 0.84f, 0.84f);
                if (Hit(b, pl.HurtBox)) pl.Hurt(2, x);
            }
        }
    }

    // ------------------------------------------------------------------ Cột lửa
    public class FireColumn : Entity
    {
        SpriteRenderer[] flames = new SpriteRenderer[3];
        SpriteRenderer small;
        Sprite[] fr; float t; Rect box; bool on;
        const float Cycle = 3.1f;
        public override void Init()
        {
            AddSR(Gfx.Spr("fire_base"), 2);
            fr = Gfx.Seq("flame", 2);
            Vector3 p = transform.position;
            for (int i = 0; i < 3; i++)
            {
                GameObject g = new GameObject("flame");
                g.transform.SetParent(transform, false);
                g.transform.localPosition = new Vector3(0f, 1f + i, 0f);
                flames[i] = g.AddComponent<SpriteRenderer>();
                flames[i].sprite = fr[0]; flames[i].sortingOrder = 6; flames[i].enabled = false;
            }
            GameObject s = new GameObject("small");
            s.transform.SetParent(transform, false);
            s.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            small = s.AddComponent<SpriteRenderer>();
            small.sprite = Gfx.Spr("flame_small"); small.sortingOrder = 6; small.enabled = false;
            box = new Rect(p.x - 0.3f, p.y + 0.8f, 0.6f, 3.2f);
            t = (p.x * 0.53f) % Cycle;
        }
        public override void Tick(float dt)
        {
            if (!Near(25f)) return;
            t += dt;
            float c = t % Cycle;
            bool warn = c >= 1.4f && c < 2.0f;
            bool nowOn = c >= 2.0f;
            if (nowOn && !on && Near(14f)) Sfx.Play("fire", 0.25f);
            on = nowOn;
            small.enabled = warn && ((int)(t * 14f) % 2 == 0);
            int f = (int)(t * 12f) % 2;
            for (int i = 0; i < 3; i++) { flames[i].enabled = on; flames[i].sprite = fr[(f + i) % 2]; }
            Player pl = world.player;
            if (on && pl != null && !pl.dying && Hit(box, pl.HurtBox)) pl.Hurt(2, transform.position.x);
        }
    }

    // ------------------------------------------------------------------ Nham thạch (chết ngay)
    public class Lava : Entity
    {
        SpriteRenderer sr; Sprite[] fr; Rect box;
        public override void Init()
        {
            fr = Gfx.Seq("lava", 2);
            sr = AddSR(fr[0], 2);
            Vector3 p = transform.position;
            box = new Rect(p.x - 0.5f, p.y, 1f, 0.8f);
        }
        public override void Tick(float dt)
        {
            if (!Near(25f)) return;
            sr.sprite = fr[((int)(Time.time * 3f)) % 2];
            Player pl = world.player;
            if (pl != null && !pl.dying && Hit(box, pl.HurtBox)) { Fx.Burst(world, pl.pos, new Color(1f, 0.6f, 0.1f), 12, 5f); pl.Kill(); }
        }
    }

    // ------------------------------------------------------------------ Cửa khóa (cần chìa khóa)
    public class Door : Entity
    {
        int tx, ty;
        public override void Init()
        {
            AddSR(Gfx.Spr("door"), 3);
            Vector3 p = transform.position;
            tx = Mathf.FloorToInt(p.x); ty = Mathf.FloorToInt(p.y + 0.1f);
            world.lv.SetTile(tx, ty, 1); world.lv.SetTile(tx, ty + 1, 1);
        }
        public override void Tick(float dt)
        {
            Player pl = world.player;
            if (pl == null || !pl.hasKey || pl.dying) return;
            Rect r = new Rect(tx - 0.3f, ty, 1.6f, 2f);
            if (Hit(r, pl.HurtBox))
            {
                pl.hasKey = false;
                world.lv.SetTile(tx, ty, 0); world.lv.SetTile(tx, ty + 1, 0);
                Sfx.Play("door");
                Fx.Burst(world, new Vector2(tx + 0.5f, ty + 1f), new Color(0.6f, 0.4f, 0.2f), 14, 4f);
                world.Msg("Cửa bí mật đã mở!");
                Kill();
            }
        }
    }

    // ------------------------------------------------------------------ Cờ lưu (checkpoint)
    public class Checkpoint : Entity
    {
        SpriteRenderer sr; bool active; Rect box;
        public override void Init()
        {
            sr = AddSR(Gfx.Spr("flag0"), 3);
            Vector3 p = transform.position;
            box = new Rect(p.x - 0.5f, p.y, 1f, 2f);
        }
        public override void Tick(float dt)
        {
            if (active || !Near(20f)) return;
            Player pl = world.player;
            if (pl != null && !pl.dying && Hit(box, pl.HurtBox))
            {
                active = true;
                sr.sprite = Gfx.Spr("flag1");
                world.checkpoint = new Vector2(transform.position.x, transform.position.y);
                Sfx.Play("check");
                world.Msg("Đã lưu điểm hồi sinh!");
                Fx.Burst(world, transform.position + new Vector3(0f, 1.5f, 0f), new Color(0.5f, 1f, 0.5f), 10, 4f);
            }
        }
    }

    // ------------------------------------------------------------------ Cổng/cờ đích
    public class Goal : Entity
    {
        SpriteRenderer sr; Sprite[] fr; Rect box; bool done;
        public override void Init()
        {
            fr = Gfx.Seq("goal", 2);
            sr = AddSR(fr[0], 3);
            Vector3 p = transform.position;
            box = new Rect(p.x - 0.5f, p.y, 1f, 3f);
        }
        public override void Tick(float dt)
        {
            sr.sprite = fr[((int)(Time.time * 3f)) % 2];
            Player pl = world.player;
            if (!done && pl != null && !pl.dying && Hit(box, pl.HurtBox))
            {
                done = true;
                world.OnGoal();
            }
        }
    }

    // ------------------------------------------------------------------ Xu và vật phẩm
    public class Pickup : Entity
    {
        public ItemKind kind;
        public bool bonus;          // xu rơi từ quái: không tính vào tổng số xu của màn
        SpriteRenderer sr; Sprite[] fr; Vector3 basePos; float t; bool coin;

        public override void Init()
        {
            coin = kind == ItemKind.Copper || kind == ItemKind.Silver || kind == ItemKind.BigGold;
            switch (kind)
            {
                case ItemKind.Copper: fr = Gfx.Seq("coinc", 4); break;
                case ItemKind.Silver: fr = Gfx.Seq("coins", 4); break;
                case ItemKind.BigGold: fr = Gfx.Seq("gold", 4); break;
                case ItemKind.Potion: fr = new Sprite[] { Gfx.Spr("potion") }; break;
                case ItemKind.GoldHeart: fr = new Sprite[] { Gfx.Spr("goldheart") }; break;
                case ItemKind.Shield: fr = new Sprite[] { Gfx.Spr("shield") }; break;
                case ItemKind.Boots: fr = new Sprite[] { Gfx.Spr("boots") }; break;
                case ItemKind.Magnet: fr = new Sprite[] { Gfx.Spr("magnet") }; break;
                default: fr = new Sprite[] { Gfx.Spr("key") }; break;
            }
            sr = AddSR(fr[0], 4);
            basePos = transform.position;
            t = Random.value * 6f;
        }

        public override void Tick(float dt)
        {
            Player pl = world.player;
            if (pl == null || !Near(22f)) return;
            t += dt;
            if (coin)
            {
                sr.sprite = fr[((int)(t * 8f)) % 4];
                float mr = pl.dying ? 0f : pl.MagnetRadius();
                if (mr > 0f)
                {
                    Vector2 c = pl.pos + new Vector2(0f, 0.5f);
                    Vector2 d = c - (Vector2)basePos;
                    if (d.magnitude < mr) basePos += (Vector3)(d.normalized * 13f * dt);
                }
                transform.position = basePos;
            }
            else
                transform.position = basePos + new Vector3(0f, Mathf.Sin(t * 3f) * 0.08f, 0f);

            if (pl.dying) return;
            float rad = coin ? (kind == ItemKind.BigGold ? 0.55f : 0.42f) : 0.5f;
            Vector2 center = coin ? (Vector2)transform.position : (Vector2)transform.position + new Vector2(0f, 0.5f);
            Rect r = new Rect(center.x - rad, center.y - rad, rad * 2f, rad * 2f);
            if (Hit(r, pl.HurtBox))
            {
                if (coin) world.CollectCoin(kind, bonus); else pl.Give(kind);
                Fx.Burst(world, center, coin ? new Color(1f, 0.9f, 0.3f) : new Color(1f, 1f, 1f), 6, 3f);
                Kill();
            }
        }
    }
}
