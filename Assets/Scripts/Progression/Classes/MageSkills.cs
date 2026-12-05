using UnityEngine;

// Isolde (Büyücü) yetenekleri. Tanımlar SkillDefs.cs'de.
public class MageSkills : ClassSkillSet
{
    int spellCount;
    float shockUntil, shockTick;

    public MageSkills(SkillRunner runner) : base(runner)
    {
        ClassWeapon.Attacked -= OnAttack;
        ClassWeapon.Attacked += OnAttack;
        if (H != null) H.filter = Filter;
    }

    public override void Dispose()
    {
        ClassWeapon.Attacked -= OnAttack;
        if (r != null && H != null && H.filter == Filter) H.filter = null;
    }

    public override void ApplyPassives()
    {
        if (W != null)
        {
            W.bonusSlow = Has("mag_cold") ? 0.15f : 0f;
            W.bonusSpeedMul = Has("mag_overload") ? 1.15f : 1f;
        }
        SkillBuffs.DamageTaken = Has("mag_icearmor") ? 0.85f : 1f;
        SkillBuffs.CooldownMul = Has("mag_arcane") ? 0.8f : 1f;
        PlayerDamage.TargetMul = Has("mag_brittle") ? (System.Func<Health, float>)(h =>
        {
            var st = h.GetComponent<EnemyStatus>();
            return st != null && st.Frozen ? 2f : 1f;
        }) : null;

        bool ignite = Has("mag_ignite"), spread = Has("mag_spread"), inferno = Has("mag_inferno"), stat = Has("mag_static");
        if (ignite || stat)
        {
            PlayerDamage.OnHit = (e, p, d) =>
            {
                if (e == null) return;
                if (ignite) EnemyStatus.Of(e).Burn(d * (inferno ? 0.5f : 0.25f), 3f, spread);
                if (stat && staticArmed) { staticArmed = false; Chain(e, p, d * 0.6f, 2); }
            };
        }
        else PlayerDamage.OnHit = null;
    }

    bool staticArmed;
    void OnAttack(ClassWeapon w)
    {
        spellCount++;
        if (Has("mag_static") && spellCount % 4 == 0) staticArmed = true;
    }

    void Chain(Enemy from, Vector2 p, float dmg, int jumps)
    {
        Enemy prev = from;
        Vector2 a = p;
        for (int i = 0; i < jumps; i++)
        {
            var next = SkillKit.Nearest(a, 4f, prev);
            if (next == null) break;
            Vector2 b = next.transform.position;
            SkillKit.Bolt(a, b, new Color(0.7f, 0.85f, 1f));
            SkillKit.Damage(next, dmg, (b - a).normalized, 1f, false);
            prev = next; a = b;
        }
    }

    float Filter(Health h, float amount)
    {
        if (Has("mag_icearmor") && Enemy.LastAttacker != null) EnemySlow.Apply(Enemy.LastAttacker, 0.5f, 2f);
        return amount;
    }

    public override void Tick()
    {
        if (Time.time < shockUntil)
        {
            shockTick -= Time.deltaTime;
            if (shockTick <= 0f)
            {
                shockTick = 0.5f;
                Vector2 me = SkillKit.PlayerPos;
                foreach (var e in SkillKit.InRadius(me, 1.8f))
                {
                    SkillKit.Bolt(me, e.transform.position, new Color(0.8f, 0.9f, 1f));
                    SkillKit.Damage(e, 10f, ((Vector2)e.transform.position - me).normalized, 2f, false);
                }
            }
        }
    }

    public override bool Cast(SkillDef s)
    {
        Vector2 me = SkillKit.PlayerPos;
        Vector2 aim = SkillKit.AimDir;
        switch (s.id)
        {
            case "mag_ring":
                SkillKit.Fx("fx/Ice", 32, 10, me, 3f);
                SkillKit.Pulse(me, 2.5f, 15f, 3f, 2f, true);
                SkillKit.Sfx("sfx/Ice");
                return true;

            case "mag_blizzard":
            {
                Vector2 c = SkillKit.Mouse;
                var flakes = SkillKit.Frames("fx/Snow", 8, 8);
                SkillKit.Repeat(6f, 0.1f, k =>
                {
                    Vector2 p = c + Random.insideUnitCircle * 3f;
                    var spr = flakes != null && flakes.Length > 0 ? flakes[Random.Range(0, flakes.Length)] : null;
                    SkillKit.Drop(spr, p, 0.35f, Color.white, 2f, 0f, null);
                });
                SkillKit.Repeat(6f, 0.5f, k =>
                {
                    foreach (var e in SkillKit.InRadius(c, 3f))
                    {
                        SkillKit.Damage(e, 8f, Vector2.zero, 0f, false);
                        EnemySlow.Apply(e, 0.6f, 1f);
                    }
                    SkillKit.Fx("fx/Ice", 32, 10, c + Random.insideUnitCircle * 2f, 1.2f);
                });
                SkillKit.Sfx("sfx/Ice");
                return true;
            }

            case "mag_fireball":
            {
                if (W == null) return false;
                var frames = SkillKit.Frames("fx/Fireball", 16, 16);
                var pr = ClassProjectile.SpawnRaw(me + aim * 0.5f, aim, frames, null, Color.white, 8f, 1.8f, 2f, W.BaseDamage * 1.2f, 3f,
                    (e, p) => SkillKit.Explode(p, 1.8f, 45f));
                SkillKit.Sfx("sfx/Fire");
                return pr != null;
            }

            case "mag_meteor":
            {
                Vector2 c = SkillKit.Mouse;
                SkillKit.Fx("fx/CurseHit", 32, 5, c, 3f);
                var rock = SkillKit.Frames("fx/Rock", 16, 16);
                SkillKit.Drop(rock != null ? rock[0] : null, c, 1.5f, new Color(1f, 0.55f, 0.3f), 3f, 0f, () =>
                {
                    SkillKit.Explode(c, 3f, 150f);
                    foreach (var e in SkillKit.InRadius(c, 3f)) if (Has("mag_ignite")) EnemyStatus.Of(e).Burn(10f, 4f, Has("mag_spread"));
                    GameFx.Shake(0.25f);
                });
                SkillKit.Sfx("sfx/Fire");
                return true;
            }

            case "mag_blink":
                if (!SkillKit.Teleport(SkillKit.Mouse, 6f)) return false;
                SkillKit.Sfx("sfx/Summon", 0.6f);
                return true;

            case "mag_shock":
                shockUntil = Time.time + 6f;
                shockTick = 0f;
                FollowFx.Spawn(r.transform, SkillKit.Frames("fx/ShieldCircle", 32, 32), 6f, 1.5f, new Color(0.7f, 0.85f, 1f, 0.7f), 180f);
                SkillKit.Sfx("sfx/Shield");
                return true;
        }
        return false;
    }
}
