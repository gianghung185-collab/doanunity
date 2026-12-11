using System.Collections.Generic;
using UnityEngine;

namespace CoinKnight
{
    /// <summary>Thực thể trong thế giới game. World gọi Tick(dt) theo bước nhỏ (tối đa 1/120 giây).</summary>
    public abstract class Entity : MonoBehaviour
    {
        [System.NonSerialized] public World world;
        public bool dead;

        public virtual void Init() { }
        public virtual void Tick(float dt) { }
        public void Kill() { dead = true; }

        protected SpriteRenderer AddSR(Sprite s, int order)
        {
            SpriteRenderer sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            return sr;
        }

        public static bool Hit(Rect a, Rect b)
        {
            return a.xMin < b.xMax && a.xMax > b.xMin && a.yMin < b.yMax && a.yMax > b.yMin;
        }

        /// <summary>Thực thể ở xa người chơi thì không cần cập nhật.</summary>
        protected bool Near(float range)
        {
            return world.player == null || Mathf.Abs(transform.position.x - world.player.pos.x) < range;
        }
    }

    /// <summary>Vật thể có va chạm với bản đồ ô (tự viết, không dùng Physics2D).</summary>
    public abstract class Actor : Entity
    {
        public Vector2 pos, vel;
        public float hw = 0.35f, hh = 0.9f;
        public bool onGround, hitL, hitR, hitCeil, onIce;
        public Platform standing;
        const float EPS = 0.001f;

        public Rect Box { get { return new Rect(pos.x - hw, pos.y, hw * 2f, hh); } }

        public override void Init() { pos = transform.position; }

        protected void Sync() { transform.position = new Vector3(pos.x, pos.y, 0f); }

        protected void Move(float dt, bool gravity, float gravScale)
        {
            onGround = false; hitL = false; hitR = false; hitCeil = false; onIce = false;
            if (standing != null)
            {
                if (standing.Solid && !standing.dead) pos.x += standing.Delta;
                standing = null;
            }
            if (gravity)
            {
                vel.y -= Cfg.Gravity * gravScale * dt;
                if (vel.y < -Cfg.MaxFall) vel.y = -Cfg.MaxFall;
            }
            pos.x += vel.x * dt;
            ResolveX();
            float prevBottom = pos.y;
            pos.y += vel.y * dt;
            ResolveY(prevBottom);
        }

        protected void Move(float dt) { Move(dt, true, 1f); }

        void ResolveX()
        {
            LevelDef lv = world.lv;
            int x0 = Mathf.FloorToInt(pos.x - hw), x1 = Mathf.FloorToInt(pos.x + hw);
            int y0 = Mathf.FloorToInt(pos.y + EPS), y1 = Mathf.FloorToInt(pos.y + hh - EPS);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if (!lv.Solid(x, y)) continue;
                    if (vel.x > 0f || (vel.x == 0f && pos.x < x + 0.5f)) { pos.x = x - hw - 0.0005f; hitR = true; }
                    else { pos.x = x + 1f + hw + 0.0005f; hitL = true; }
                    vel.x = 0f;
                    return;
                }
        }

        void ResolveY(float prevBottom)
        {
            LevelDef lv = world.lv;
            int x0 = Mathf.FloorToInt(pos.x - hw + 0.01f), x1 = Mathf.FloorToInt(pos.x + hw - 0.01f);
            if (vel.y > 0f)
            {
                int ty = Mathf.FloorToInt(pos.y + hh);
                for (int x = x0; x <= x1; x++)
                    if (lv.Solid(x, ty))
                    {
                        pos.y = ty - hh - 0.0005f;
                        vel.y = 0f; hitCeil = true;
                        return;
                    }
            }
            else
            {
                int ty = Mathf.FloorToInt(pos.y);
                bool landed = false; bool ice = false;
                for (int x = x0; x <= x1; x++)
                {
                    bool solid = lv.Solid(x, ty);
                    if (!solid && !(lv.OneWay(x, ty) && prevBottom >= ty + 1f - 0.02f)) continue;
                    landed = true;
                    if (lv.Ice(x, ty)) ice = true;
                }
                if (landed)
                {
                    pos.y = ty + 1f; vel.y = 0f; onGround = true; onIce = ice;
                }
                // bục di chuyển / bục vỡ
                List<Platform> pl = world.platforms;
                for (int i = 0; i < pl.Count; i++)
                {
                    Platform p = pl[i];
                    if (!p.Solid || p.dead) continue;
                    if (pos.x + hw > p.Left && pos.x - hw < p.Right && prevBottom >= p.Top - 0.06f && pos.y <= p.Top + 0.0001f)
                    {
                        pos.y = p.Top; vel.y = 0f; onGround = true; onIce = false;
                        standing = p; p.OnStand(this);
                    }
                }
            }
        }
    }

    /// <summary>Bục đứng (chỉ xuyên từ dưới lên): bục di chuyển ngang hoặc bục vỡ.</summary>
    public class Platform : Entity
    {
        public enum Kind { Moving, Crumble }
        public Kind kind;
        public int tiles = 1;
        public float amp = 2.5f, phase;
        public float Top, Left, Right, Delta;
        public bool Solid = true;
        Vector2 home;
        float t, crumbleT = -1f, fallT, respawnT, vy;
        Transform[] parts;
        SpriteRenderer[] srs;

        public override void Init()
        {
            home = transform.position;
            Top = home.y;
            parts = new Transform[tiles];
            srs = new SpriteRenderer[tiles];
            Sprite sp = Gfx.Spr(kind == Kind.Crumble ? "plank_crumble" : "plank");
            for (int i = 0; i < tiles; i++)
            {
                GameObject g = new GameObject("p" + i);
                g.transform.SetParent(transform, false);
                g.transform.localPosition = new Vector3(i - (tiles - 1) * 0.5f, 0f, 0f);
                SpriteRenderer sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = sp; sr.sortingOrder = 3;
                parts[i] = g.transform; srs[i] = sr;
            }
            world.platforms.Add(this);
            Recalc();
        }

        void Recalc()
        {
            float cx = transform.position.x;
            Left = cx - tiles * 0.5f;
            Right = cx + tiles * 0.5f;
        }

        public void OnStand(Actor a)
        {
            if (kind == Kind.Crumble && crumbleT < 0f && Solid && a is Player)
                crumbleT = 0.5f;
        }

        public override void Tick(float dt)
        {
            if (!Near(40f)) { Delta = 0f; return; }
            t += dt;
            if (kind == Kind.Moving)
            {
                float nx = home.x + Mathf.Sin(t * 1.25f + phase) * amp;
                Delta = nx - transform.position.x;
                transform.position = new Vector3(nx, Top, 0f);
                Recalc();
            }
            else
            {
                Delta = 0f;
                if (Solid)
                {
                    if (crumbleT >= 0f)
                    {
                        crumbleT -= dt;
                        float sh = Mathf.Sin(t * 70f) * 0.04f;
                        transform.position = new Vector3(home.x + sh, Top, 0f);
                        if (crumbleT < 0f)
                        {
                            Solid = false; fallT = 0f; vy = 0f; respawnT = 3.5f;
                            Sfx.Play("crumble", 0.6f);
                            Fx.Burst(world, new Vector2(home.x, Top), new Color(0.6f, 0.6f, 0.65f), 8, 3f);
                        }
                    }
                }
                else
                {
                    fallT += dt; vy -= Cfg.Gravity * dt;
                    transform.position += new Vector3(0f, vy * dt, 0f);
                    respawnT -= dt;
                    float a = Mathf.Clamp01(1f - fallT * 1.4f);
                    for (int i = 0; i < srs.Length; i++) srs[i].color = new Color(1f, 1f, 1f, a);
                    if (respawnT <= 0f)
                    {
                        Solid = true; crumbleT = -1f;
                        transform.position = new Vector3(home.x, Top, 0f);
                        for (int i = 0; i < srs.Length; i++) srs[i].color = Color.white;
                    }
                }
            }
        }
    }

    /// <summary>Hạt hiệu ứng nhỏ.</summary>
    public class Fx : Entity
    {
        public Vector2 vel;
        public float life = 0.5f, size = 0.2f, grav = 12f;
        public Color color = Color.white;
        float t;
        SpriteRenderer sr;

        public static void Burst(World w, Vector2 p, Color c, int n, float speed)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float s = speed * (0.4f + Random.value * 0.8f);
                Vector2 v = new Vector2(Mathf.Cos(a) * s, Mathf.Sin(a) * s + speed * 0.4f);
                w.Add<Fx>(p, f => { f.vel = v; f.color = c; f.life = 0.3f + Random.value * 0.4f; f.size = 0.12f + Random.value * 0.14f; });
            }
        }

        public override void Init()
        {
            sr = AddSR(Gfx.Pixel(), 12);
            sr.color = color;
            transform.localScale = new Vector3(size, size, 1f);
        }

        public override void Tick(float dt)
        {
            t += dt;
            vel.y -= grav * dt;
            transform.position += new Vector3(vel.x * dt, vel.y * dt, 0f);
            float a = 1f - t / life;
            if (a <= 0f) { Kill(); return; }
            Color c = color; c.a = a;
            sr.color = c;
        }
    }

    /// <summary>Vệt chém hình lưỡi liềm theo người chơi.</summary>
    public class SlashFx : Entity
    {
        public Player owner;
        float t;
        SpriteRenderer sr;

        public override void Init()
        {
            sr = AddSR(Gfx.Spr("slash"), 11);
            transform.localScale = new Vector3(1.3f, 1.3f, 1f);
        }

        public override void Tick(float dt)
        {
            t += dt;
            if (owner == null || t > 0.18f) { Kill(); return; }
            float f = owner.facing;
            transform.position = new Vector3(owner.pos.x + f * 0.75f, owner.pos.y + 0.5f, 0f);
            sr.flipX = f < 0f;
            sr.color = new Color(1f, 1f, 1f, 1f - t / 0.18f);
        }
    }
}
