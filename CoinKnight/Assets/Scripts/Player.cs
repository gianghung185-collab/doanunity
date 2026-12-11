using System.Collections.Generic;
using UnityEngine;

namespace CoinKnight
{
    public enum ItemKind { Copper, Silver, BigGold, Potion, GoldHeart, Shield, Boots, Magnet, Key }

    /// <summary>Hiệp sĩ Kai - nhân vật người chơi.</summary>
    public class Player : Actor
    {
        public int hearts = 3, maxHearts = 3, facing = 1;
        public float invuln, stun, atkT, atkCd, coyote, jumpBuf, shield, boots, magnet;
        public bool hasKey, hasDouble, doubleAvail, dying, permMagnet;
        public int swordDmg = 1;

        float deadT, animT;
        bool deadSent;
        SpriteRenderer sr, bubble;
        Sprite[] idle, run;
        Sprite sJump, sFall, sAtk;
        readonly List<Entity> hitSet = new List<Entity>();

        public override void Init()
        {
            base.Init();
            hw = 0.32f; hh = 0.92f;
            idle = Gfx.Seq("k_idle", 2);
            run = Gfx.Seq("k_run", 4);
            sJump = Gfx.Spr("k_jump"); sFall = Gfx.Spr("k_fall"); sAtk = Gfx.Spr("k_attack");
            sr = AddSR(idle[0], 10);

            GameObject b = new GameObject("Shield");
            b.transform.SetParent(transform, false);
            b.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            bubble = b.AddComponent<SpriteRenderer>();
            bubble.sprite = Gfx.Bubble(); bubble.sortingOrder = 11;
            bubble.enabled = false;

            ApplyUpgrades();
            hearts = maxHearts;
        }

        public void ApplyUpgrades()
        {
            SaveData s = Session.save;
            maxHearts = 3 + s.extraHearts;
            swordDmg = 1 + s.sword;
            hasDouble = s.doubleJump || world.lv.index >= 3;   // Màn 4 trở đi mở khóa nhảy đôi
            permMagnet = s.magnet;
        }

        public Rect HurtBox { get { return new Rect(pos.x - hw * 0.9f, pos.y + 0.05f, hw * 1.8f, hh - 0.1f); } }

        public override void Tick(float dt)
        {
            if (dying) { DyingTick(dt); return; }

            invuln -= dt; stun -= dt; atkT -= dt; atkCd -= dt; coyote -= dt; jumpBuf -= dt;
            shield -= dt; boots -= dt; magnet -= dt;

            // ---- Di chuyển ngang
            float dir = stun > 0f ? 0f : GameInput.Horizontal;
            float spd = (GameInput.RunHeld ? Cfg.Run : Cfg.Walk) * (boots > 0f ? 1.3f : 1f);
            float acc = Cfg.Accel, dec = Cfg.Decel;
            if (onGround && onIce) { acc = Cfg.IceAccel; dec = Cfg.IceDecel; }
            if (!onGround) { acc *= 0.9f; if (!onIce) dec *= 0.4f; }
            if (stun <= 0f)
            {
                if (Mathf.Abs(dir) > 0.1f)
                {
                    float rate = acc;
                    if (Mathf.Abs(vel.x) > 0.1f && Mathf.Sign(vel.x) != Mathf.Sign(dir)) rate = acc + dec;
                    vel.x = Mathf.MoveTowards(vel.x, dir * spd, rate * dt);
                    facing = dir > 0f ? 1 : -1;
                }
                else vel.x = Mathf.MoveTowards(vel.x, 0f, dec * dt);
            }

            // ---- Nhảy (coyote time + jump buffer + nhảy đôi + nhảy biến thiên độ cao)
            bool edge = GameInput.JumpDown;
            if (edge) jumpBuf = Cfg.JumpBuffer;
            if (onGround) { coyote = Cfg.Coyote; doubleAvail = true; }
            if (stun <= 0f)
            {
                if (jumpBuf > 0f && coyote > 0f)
                {
                    vel.y = Cfg.JumpV; jumpBuf = 0f; coyote = 0f; onGround = false;
                    Sfx.Play("jump", 0.7f);
                    Fx.Burst(world, pos, new Color(0.9f, 0.9f, 0.9f), 4, 2f);
                }
                else if (edge && !onGround && hasDouble && doubleAvail && coyote <= 0f)
                {
                    vel.y = Cfg.DoubleJumpV; doubleAvail = false;
                    Sfx.Play("djump", 0.7f);
                    Fx.Burst(world, pos, new Color(0.6f, 0.9f, 1f), 6, 3f);
                }
            }
            float gs = (vel.y > 0f && !GameInput.JumpHeld) ? 2.6f : 1f;
            Move(dt, true, gs);

            if (pos.y < -3f) { Kill(); return; }

            // ---- Tấn công
            if (GameInput.AttackDown && atkCd <= 0f && stun <= 0f)
            {
                atkT = 0.24f; atkCd = 0.34f; hitSet.Clear();
                Sfx.Play("slash", 0.8f);
                world.Add<SlashFx>(pos, f => { f.owner = this; });
            }
            if (atkT > 0f && atkT < 0.2f) SwordHits();

            Animate(dt);
            Sync();
        }

        void SwordHits()
        {
            Rect sb = new Rect(facing > 0 ? pos.x - 0.1f : pos.x - 1.55f, pos.y - 0.1f, 1.65f, hh + 0.3f);
            List<Enemy> es = world.enemies;
            for (int i = 0; i < es.Count; i++)
            {
                Enemy e = es[i];
                if (e.dead || hitSet.Contains(e)) continue;
                if (Hit(sb, e.Box)) { hitSet.Add(e); e.OnSwordHit(this, swordDmg); }
            }
            List<Projectile> ps = world.projectiles;
            for (int i = 0; i < ps.Count; i++)
            {
                Projectile p = ps[i];
                if (p.dead || !p.destroyable) continue;
                if (sb.Contains(p.pos)) { p.Pop(); Sfx.Play("clank", 0.5f); }
            }
        }

        void Animate(float dt)
        {
            sr.flipX = facing < 0;
            if (atkT > 0f) sr.sprite = sAtk;
            else if (!onGround) sr.sprite = vel.y > 0f ? sJump : sFall;
            else if (Mathf.Abs(vel.x) > 0.7f)
            {
                animT += dt * Mathf.Abs(vel.x) * 0.45f;
                sr.sprite = run[((int)animT) % 4];
            }
            else { animT += dt * 2f; sr.sprite = idle[((int)animT) % 2]; }

            bool blink = invuln > 0f && ((int)(Time.time * 20f) % 2 == 0);
            sr.enabled = !blink;
            bool showShield = shield > 0f && (shield > 3f || ((int)(Time.time * 8f) % 2 == 0));
            bubble.enabled = showShield;
        }

        // ---------------------------------------------------------------- Sát thương
        public void TouchEnemy(Enemy e)
        {
            if (dying || e.dead) return;
            bool falling = vel.y < -1f;
            bool above = pos.y >= e.pos.y + e.hh - 0.5f;
            if (falling && above && e.stompable)
            {
                e.OnStomp(this);
                Bounce();
                return;
            }
            if (falling && above && e.bounceOnly)
            {
                e.OnStomp(this);
                Bounce();
                return;
            }
            Hurt(e.contactDmg, e.pos.x);
        }

        public void Bounce()
        {
            vel.y = GameInput.JumpHeld ? Cfg.StompV + 5f : Cfg.StompV;
            doubleAvail = true;
        }

        public void Hurt(int dmg, float fromX)
        {
            if (dying || invuln > 0f) return;
            if (shield > 0f)
            {
                shield = 0f; invuln = 0.7f;
                Sfx.Play("clank");
                Fx.Burst(world, pos + new Vector2(0f, 0.5f), new Color(0.5f, 0.9f, 1f), 10, 4f);
                world.Shake(0.15f);
                return;
            }
            hearts -= dmg;
            invuln = Cfg.Invuln; stun = 0.25f; atkT = 0f;
            float s = pos.x >= fromX ? 1f : -1f;
            vel.x = s * 7f; vel.y = 11f;
            Sfx.Play("hurt");
            world.Shake(0.3f);
            Fx.Burst(world, pos + new Vector2(0f, 0.5f), new Color(1f, 0.3f, 0.3f), 8, 4f);
            if (hearts <= 0) Die();
        }

        /// <summary>Chết ngay (nham thạch, rơi vực, hết giờ).</summary>
        public void Kill()
        {
            if (dying) return;
            hearts = 0;
            Die();
        }

        void Die()
        {
            dying = true; deadT = 0f; deadSent = false;
            vel = new Vector2(0f, 14f);
            shield = 0f; bubble.enabled = false; sr.enabled = true;
            sr.sprite = sFall;
            Sfx.Play("die");
            world.OnPlayerDying();
        }

        void DyingTick(float dt)
        {
            deadT += dt;
            vel.y -= Cfg.Gravity * dt;
            pos += vel * dt;
            transform.rotation = Quaternion.Euler(0f, 0f, deadT * 360f * (facing > 0 ? -1f : 1f));
            Sync();
            if (deadT > 1.3f && !deadSent) { deadSent = true; world.OnPlayerDead(); }
        }

        public void Respawn(Vector2 at)
        {
            dying = false; deadT = 0f; deadSent = false;
            pos = at; vel = Vector2.zero;
            hearts = maxHearts; invuln = 2f; stun = 0f; atkT = 0f;
            transform.rotation = Quaternion.identity;
            sr.enabled = true;
            standing = null;
            Sync();
        }

        public void Give(ItemKind k)
        {
            switch (k)
            {
                case ItemKind.Potion: hearts = Mathf.Min(maxHearts, hearts + 1); Sfx.Play("heal"); world.Msg("+1 tim máu"); break;
                case ItemKind.GoldHeart: hearts = maxHearts; Sfx.Play("heal"); world.Msg("Hồi đầy máu!"); break;
                case ItemKind.Shield: shield = Cfg.ShieldTime; Sfx.Play("power"); world.Msg("Khiên: chặn 1 lần sát thương"); break;
                case ItemKind.Boots: boots = Cfg.BootsTime; Sfx.Play("power"); world.Msg("Giày tốc độ +30%"); break;
                case ItemKind.Magnet: magnet = Cfg.MagnetTime; Sfx.Play("power"); world.Msg("Nam châm hút xu"); break;
                case ItemKind.Key: hasKey = true; Sfx.Play("key"); world.Msg("Nhặt được chìa khóa!"); break;
            }
        }

        public float MagnetRadius()
        {
            if (magnet > 0f) return 7f;
            if (permMagnet) return 2.6f;
            return 0f;
        }
    }
}
