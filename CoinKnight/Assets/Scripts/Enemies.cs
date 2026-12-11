using UnityEngine;

namespace CoinKnight
{
    public abstract class Enemy : Actor
    {
        public int hp = 1, contactDmg = 1, score = 100;
        public bool stompable = true, bounceOnly = false;
        protected SpriteRenderer sr;
        protected float flash, animT;
        protected int dir = -1;

        public override void Init()
        {
            base.Init();
            world.enemies.Add(this);
        }

        protected bool Active()
        {
            Player p = world.player;
            return p != null && Mathf.Abs(pos.x - p.pos.x) < 30f;
        }

        protected void Contact()
        {
            Player p = world.player;
            if (p != null && !p.dying && !dead && Hit(Box, p.HurtBox)) p.TouchEnemy(this);
        }

        protected void FlashTick(float dt)
        {
            if (flash > 0f) flash -= dt;
            if (sr != null) sr.color = flash > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white;
        }

        public virtual void OnSwordHit(Player p, int dmg)
        {
            Hurt(dmg);
            if (!dead) { vel.x = (pos.x >= p.pos.x ? 1f : -1f) * 3f; }
        }

        public virtual void OnStomp(Player p) { Hurt(1); }

        public virtual void Hurt(int dmg)
        {
            hp -= dmg;
            flash = 0.15f;
            if (hp <= 0) Die();
            else Sfx.Play("hit", 0.7f);
        }

        protected virtual void Die()
        {
            if (dead) return;
            Sfx.Play("kill", 0.8f);
            Fx.Burst(world, pos + new Vector2(0f, hh * 0.5f), new Color(1f, 0.95f, 0.6f), 12, 5f);
            world.AddScore(score);
            world.killCount++;
            world.SpawnDrop(pos + new Vector2(0f, 0.2f));
            Kill();
        }

        protected bool LedgeAhead()
        {
            float fx = pos.x + dir * (hw + 0.2f);
            int tx = Mathf.FloorToInt(fx), ty = Mathf.FloorToInt(pos.y - 0.2f);
            if (world.lv.Solid(tx, ty) || world.lv.OneWay(tx, ty)) return false;
            for (int i = 0; i < world.platforms.Count; i++)
            {
                Platform p = world.platforms[i];
                if (p.Solid && fx > p.Left && fx < p.Right && Mathf.Abs(pos.y - p.Top) < 0.4f) return false;
            }
            return true;
        }
    }

    // ------------------------------------------------------------------ Slime xanh
    public class Slime : Enemy
    {
        Sprite[] fr;

        public override void Init()
        {
            base.Init();
            hw = 0.4f; hh = 0.6f; hp = 1; contactDmg = 1; score = 100;
            fr = Gfx.Seq("slime", 2);
            sr = AddSR(fr[0], 5);
            dir = Random.value < 0.5f ? -1 : 1;
        }

        public override void Tick(float dt)
        {
            if (!Active()) return;
            animT += dt;
            vel.x = dir * 1.5f;
            Move(dt);
            if (hitL || hitR) dir = -dir;
            else if (onGround && LedgeAhead()) { dir = -dir; pos.x += dir * 0.05f; }
            sr.sprite = fr[((int)(animT * 3f)) % 2];
            sr.flipX = dir > 0;
            FlashTick(dt);
            Sync();
            Contact();
        }
    }

    // ------------------------------------------------------------------ Dơi
    public class Bat : Enemy
    {
        Vector2 home, target;
        int state;
        float stT, cd = 1f, t;
        Sprite[] fr;

        public override void Init()
        {
            base.Init();
            hw = 0.38f; hh = 0.55f; hp = 1; contactDmg = 1; score = 100;
            home = pos;
            fr = Gfx.Seq("bat", 2);
            sr = AddSR(fr[0], 5);
            t = Random.value * 6f;
        }

        public override void Tick(float dt)
        {
            if (!Active()) return;
            t += dt; animT += dt;
            Player p = world.player;
            float oldX = pos.x;
            if (state == 0)
            {
                Vector2 want = new Vector2(home.x + Mathf.Sin(t * 0.9f) * 3f, home.y + Mathf.Sin(t * 3f) * 0.9f);
                pos = Vector2.MoveTowards(pos, want, 7f * dt);
                cd -= dt;
                if (cd <= 0f && !p.dying && Mathf.Abs(p.pos.x - pos.x) < 5.5f && p.pos.y < pos.y + 0.3f && pos.y - p.pos.y < 7f)
                {
                    state = 1; stT = 0.85f; target = p.pos + new Vector2(0f, 0.3f);
                }
            }
            else if (state == 1)
            {
                Vector2 d = target - pos;
                stT -= dt;
                if (d.magnitude < 0.3f || stT <= 0f) state = 2;
                else pos += d.normalized * 8f * dt;
            }
            else
            {
                pos = Vector2.MoveTowards(pos, home, 5f * dt);
                if (Vector2.Distance(pos, home) < 0.3f) { state = 0; cd = 2f; }
            }
            if (Mathf.Abs(pos.x - oldX) > 0.001f) sr.flipX = pos.x > oldX;
            sr.sprite = fr[((int)(animT * (state == 1 ? 18f : 10f))) % 2];
            FlashTick(dt);
            Sync();
            Contact();
        }
    }

    // ------------------------------------------------------------------ Nhện
    public class Spider : Enemy
    {
        float restY, anchorY, cycle;
        Transform silk;
        Sprite[] fr;
        const float Drop = 3.6f;
        const float Total = 4.3f;

        public override void Init()
        {
            base.Init();
            hw = 0.38f; hh = 0.65f; hp = 2; contactDmg = 1; score = 100;
            restY = pos.y;
            anchorY = world.lv.CeilingBottom(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y) + 1);
            fr = Gfx.Seq("spider", 2);
            sr = AddSR(fr[0], 5);
            GameObject g = new GameObject("Silk");
            g.transform.SetParent(transform.parent, false);
            SpriteRenderer ssr = g.AddComponent<SpriteRenderer>();
            ssr.sprite = Gfx.PixelTop(); ssr.sortingOrder = 4; ssr.color = new Color(0.85f, 0.85f, 0.9f, 0.9f);
            silk = g.transform;
            cycle = (pos.x * 0.37f) % Total;
        }

        void OnDestroy() { if (silk != null) Destroy(silk.gameObject); }

        public override void Tick(float dt)
        {
            if (!Active()) return;
            cycle += dt; animT += dt;
            float t = cycle % Total, d;
            if (t < 1.6f) d = 0f;
            else if (t < 2.3f) { float k = (t - 1.6f) / 0.7f; d = k * k * Drop; }
            else if (t < 3.1f) d = Drop;
            else d = (1f - (t - 3.1f) / 1.2f) * Drop;
            pos.y = restY - d;
            sr.sprite = fr[((int)(animT * 5f)) % 2];
            float len = Mathf.Max(0.05f, anchorY - (pos.y + hh));
            silk.position = new Vector3(pos.x, anchorY, 0f);
            silk.localScale = new Vector3(0.06f, len, 1f);
            FlashTick(dt);
            Sync();
            Contact();
        }
    }

    // ------------------------------------------------------------------ Hiệp sĩ xương (khiên phía trước)
    public class Skeleton : Enemy
    {
        Sprite[] fr;
        float turnCd;

        public override void Init()
        {
            base.Init();
            hw = 0.4f; hh = 0.95f; hp = 3; contactDmg = 2; score = 300;
            stompable = false; bounceOnly = true;
            fr = Gfx.Seq("skel", 2);
            sr = AddSR(fr[0], 5);
            dir = Random.value < 0.5f ? -1 : 1;
        }

        public override void OnSwordHit(Player p, int dmg)
        {
            bool fromFront = (p.pos.x - pos.x) * dir > 0f;
            if (fromFront)
            {
                Sfx.Play("clank");
                Fx.Burst(world, pos + new Vector2(dir * 0.5f, 0.6f), new Color(0.8f, 0.9f, 1f), 5, 3f);
                vel.x = -dir * 3f;
                flash = 0.05f;
            }
            else Hurt(dmg);
        }

        public override void OnStomp(Player p) { }

        public override void Tick(float dt)
        {
            if (!Active()) return;
            animT += dt; turnCd -= dt;
            Player p = world.player;
            float dx = p.pos.x - pos.x, dy = p.pos.y - pos.y;
            bool see = !p.dying && Mathf.Abs(dx) < 7.5f && Mathf.Abs(dy) < 1.8f;
            float speed = 1.2f;
            if (see)
            {
                int nd = dx > 0f ? 1 : -1;
                if (nd != dir && turnCd <= 0f) { dir = nd; turnCd = 0.4f; }
                speed = 2.7f;
            }
            vel.x = Mathf.MoveTowards(vel.x, dir * speed, 20f * dt);
            Move(dt);
            if (onGround && LedgeAhead())
            {
                if (see) vel.x = 0f; else { dir = -dir; vel.x = 0f; }
            }
            else if (hitL || hitR) { if (!see) dir = -dir; }
            sr.sprite = fr[((int)(animT * (Mathf.Abs(vel.x) > 0.1f ? 4f : 1f))) % 2];
            sr.flipX = dir < 0;
            FlashTick(dt);
            Sync();
            Contact();
        }
    }

    // ------------------------------------------------------------------ Pháp sư bóng tối
    public class Mage : Enemy
    {
        Sprite[] fr;
        float cd = 1.2f, cast;

        public override void Init()
        {
            base.Init();
            hw = 0.38f; hh = 0.95f; hp = 3; contactDmg = 1; score = 300;
            fr = Gfx.Seq("mage", 2);
            sr = AddSR(fr[0], 5);
        }

        public override void Tick(float dt)
        {
            if (!Active()) return;
            animT += dt;
            Player p = world.player;
            float dx = p.pos.x - pos.x, dy = p.pos.y - pos.y;
            dir = dx > 0f ? 1 : -1;
            vel.x = 0f;
            Move(dt);
            if (cast > 0f)
            {
                cast -= dt;
                if (cast <= 0f) Fire();
            }
            else
            {
                cd -= dt;
                if (cd <= 0f && !p.dying && Mathf.Abs(dx) < 13f && Mathf.Abs(dy) < 6f) { cast = 0.5f; cd = 2.4f; Sfx.Play("pop", 0.6f); }
            }
            sr.sprite = cast > 0f ? fr[1] : fr[((int)(animT * 2f)) % 2];
            sr.flipX = dir < 0;
            FlashTick(dt);
            Sync();
            Contact();
        }

        void Fire()
        {
            Player p = world.player;
            Vector2 from = pos + new Vector2(dir * 0.5f, 1.0f);
            Vector2 to = p.pos + new Vector2(0f, 0.5f);
            Vector2 v = (to - from).normalized * 6.5f;
            world.Add<Projectile>(from, pr => { pr.vel = v; pr.spriteName = "orb"; });
            Sfx.Play("shoot", 0.6f);
        }
    }

    // ------------------------------------------------------------------ Đạn phép thuật / cầu lửa
    public class Projectile : Entity
    {
        public Vector2 pos, vel;
        public int dmg = 1;
        public string spriteName = "orb";
        public bool destroyable = true;
        public float life = 6f;
        Sprite[] fr;
        SpriteRenderer sr;
        float t;

        public override void Init()
        {
            pos = transform.position;
            fr = Gfx.Seq(spriteName, 2);
            sr = AddSR(fr[0], 8);
            world.projectiles.Add(this);
        }

        public void Pop()
        {
            Fx.Burst(world, pos, new Color(0.8f, 0.5f, 1f), 6, 3f);
            Kill();
        }

        public override void Tick(float dt)
        {
            t += dt; life -= dt;
            pos += vel * dt;
            transform.position = new Vector3(pos.x, pos.y, 0f);
            sr.sprite = fr[((int)(t * 12f)) % 2];
            if (life <= 0f || world.lv.Solid(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y))) { Pop(); return; }
            Player p = world.player;
            if (p != null && !p.dying && Hit(new Rect(pos.x - 0.2f, pos.y - 0.2f, 0.4f, 0.4f), p.HurtBox))
            {
                p.Hurt(dmg, pos.x);
                Pop();
            }
        }
    }

    // ------------------------------------------------------------------ BOSS: Chúa Tể Bóng Tối
    public class Boss : Enemy
    {
        enum S { Intro, Idle, Tele, Charge, Exposed, Summon, Shoot }
        S st = S.Intro;
        float stT, shootT;
        int cycle, chargeDir = 1, shotsLeft;
        Sprite[] idleS;
        Sprite sHurt, sTele;
        public int maxHp = 30;

        public bool Exposed { get { return st == S.Exposed; } }
        int Phase { get { return hp > 20 ? 1 : (hp > 10 ? 2 : 3); } }

        public override void Init()
        {
            base.Init();
            hw = 0.8f; hh = 1.9f; hp = 30; maxHp = 30; contactDmg = 2; score = 2000;
            stompable = false; bounceOnly = true;
            idleS = new Sprite[] { Gfx.Spr("boss_idle0"), Gfx.Spr("boss_idle1") };
            sHurt = Gfx.Spr("boss_hurt"); sTele = Gfx.Spr("boss_tele");
            sr = AddSR(idleS[0], 6);
            world.boss = this;
        }

        public override void OnSwordHit(Player p, int dmg)
        {
            if (st == S.Exposed) Hurt(dmg);
            else { Sfx.Play("clank"); Fx.Burst(world, pos + new Vector2(0f, 1f), new Color(0.8f, 0.8f, 1f), 4, 3f); }
        }

        public override void OnStomp(Player p) { if (st == S.Exposed) Hurt(1); }

        protected override void Die()
        {
            if (dead) return;
            Sfx.Play("kill");
            Sfx.Play("boss", 0.8f);
            Fx.Burst(world, pos + new Vector2(0f, 1f), new Color(1f, 0.9f, 0.4f), 30, 8f);
            Fx.Burst(world, pos + new Vector2(0f, 1f), new Color(0.7f, 0.3f, 1f), 24, 6f);
            world.AddScore(score);
            world.killCount++;
            world.Shake(0.8f);
            world.OnBossDefeated();
            Kill();
        }

        void NextAction()
        {
            cycle++;
            int ph = Phase;
            if (ph == 2 && cycle % 2 == 0) { st = S.Summon; stT = 0.9f; Sfx.Play("boss", 0.6f); }
            else if (ph == 3 && cycle % 2 == 0) { st = S.Shoot; stT = 0.6f; shotsLeft = 3; shootT = 0.6f; }
            else { st = S.Tele; stT = ph == 3 ? 0.55f : 0.75f; Sfx.Play("pop"); }
        }

        public override void Tick(float dt)
        {
            Player p = world.player;
            if (p == null) return;
            animT += dt; stT -= dt;
            vel.x = 0f;
            switch (st)
            {
                case S.Intro:
                    if (Mathf.Abs(p.pos.x - pos.x) < 17f)
                    {
                        st = S.Idle; stT = 1.4f;
                        Sfx.Play("boss"); world.Shake(0.5f);
                        world.Msg("Chúa Tể Bóng Tối xuất hiện! Chém khi hắn lộ sơ hở.");
                    }
                    break;
                case S.Idle:
                    if (stT <= 0f) NextAction();
                    break;
                case S.Tele:
                    if (stT <= 0f) { st = S.Charge; chargeDir = p.pos.x > pos.x ? 1 : -1; Sfx.Play("boss", 0.5f); }
                    break;
                case S.Charge:
                    vel.x = chargeDir * (Phase == 3 ? 13f : 11f);
                    if (hitL || hitR)
                    {
                        st = S.Exposed; stT = Phase == 1 ? 3.2f : 2.8f;
                        world.Shake(0.5f); Sfx.Play("hit");
                        Fx.Burst(world, pos + new Vector2(chargeDir * 0.8f, 1f), new Color(0.8f, 0.8f, 0.9f), 12, 5f);
                    }
                    break;
                case S.Exposed:
                    if (stT <= 0f) { st = S.Idle; stT = 0.7f; }
                    break;
                case S.Summon:
                    if (stT <= 0f)
                    {
                        float L = world.lv.W;
                        for (int i = 0; i < 2; i++)
                        {
                            float sx = Mathf.Clamp(pos.x + (i == 0 ? -3.5f : 3.5f), 2f, L - 2f);
                            if (i == 0) world.Add<Slime>(new Vector2(sx, pos.y), null);
                            else world.Add<Bat>(new Vector2(sx, pos.y + 2.5f), null);
                        }
                        Fx.Burst(world, pos + new Vector2(0f, 1f), new Color(0.7f, 0.3f, 1f), 14, 5f);
                        st = S.Exposed; stT = 2.4f;
                    }
                    break;
                case S.Shoot:
                    shootT -= dt;
                    if (shootT <= 0f && shotsLeft > 0)
                    {
                        shotsLeft--; shootT = 0.5f;
                        Vector2 from = pos + new Vector2(0f, 1.3f);
                        Vector2 to = p.pos + new Vector2(0f, 0.5f);
                        Vector2 baseDir = (to - from).normalized;
                        for (int i = -1; i <= 1; i++)
                        {
                            float ang = i * 16f * Mathf.Deg2Rad;
                            Vector2 v = new Vector2(baseDir.x * Mathf.Cos(ang) - baseDir.y * Mathf.Sin(ang),
                                                    baseDir.x * Mathf.Sin(ang) + baseDir.y * Mathf.Cos(ang)) * 7f;
                            world.Add<Projectile>(from, pr => { pr.vel = v; pr.spriteName = "fireb"; pr.dmg = 1; });
                        }
                        Sfx.Play("shoot", 0.7f);
                        if (shotsLeft == 0) { st = S.Exposed; stT = 2.6f; }
                    }
                    break;
            }
            Move(dt);

            // Hình ảnh
            if (st == S.Exposed) sr.sprite = sHurt;
            else if (st == S.Tele || st == S.Summon || (st == S.Shoot)) sr.sprite = sTele;
            else sr.sprite = idleS[((int)(animT * 2f)) % 2];
            float shake = st == S.Tele ? Mathf.Sin(animT * 60f) * 0.05f : 0f;
            sr.transform.localPosition = new Vector3(shake, 0f, 0f);
            flash -= dt;
            sr.color = flash > 0f ? new Color(1f, 0.5f, 0.5f) : (st == S.Exposed ? new Color(1f, 1f, 0.8f) : Color.white);
            Sync();
            Contact();
        }
    }
}
