using UnityEngine;

// Aldric (Savaşçı) yetenekleri. Tanımlar SkillDefs.cs'de.
public class WarriorSkills : ClassSkillSet
{
    float lastStandReady, lastStandUntil, unbreakUntil, shoutUntil, heroUntil;
    float baseDamageBonus = 1f;

    public WarriorSkills(SkillRunner runner) : base(runner)
    {
        Health.AnyDied -= OnAnyDied;
        Health.AnyDied += OnAnyDied;
        if (H != null) H.filter = Filter;
    }

    public override void Dispose()
    {
        Health.AnyDied -= OnAnyDied;
        if (r != null && H != null && H.filter == Filter) H.filter = null;
    }

    public override void ApplyPassives()
    {
        SkillBuffs.BlockDamage = Has("war_stance") ? 0.2f : -1f;
        SkillBuffs.BlockSpeed = Has("war_stance") ? 0.75f : 0.5f;
        if (Has("war_endure")) SkillBuffs.BonusMaxHealth += 30f;
        baseDamageBonus = Has("war_sharp") ? 1.15f : 1f;
        if (W != null) W.comboEvery = Has("war_combo") ? 3 : 0;
        if (Has("war_bleed")) PlayerDamage.OnHit = (e, p, d) => { if (e != null) EnemyStatus.Of(e).Poison(d * 0.2f, 3f); };
        else PlayerDamage.OnHit = null;
    }

    public override void Tick()
    {
        float now = Time.time;
        float dmg = baseDamageBonus;
        if (now < shoutUntil) dmg *= 1.25f;
        if (now < heroUntil) dmg *= 1.2f;
        if (W != null) W.bonusDamageMul = dmg;
        SkillBuffs.Speed = now < heroUntil ? 1.2f : 1f;
        SkillBuffs.DamageTaken = now < lastStandUntil ? 0.5f : 1f;
        if (Has("war_breath")) Regen(3f, 5f);
    }

    float Filter(Health h, float amount)
    {
        float now = Time.time;
        if (now < unbreakUntil) return 0f;

        // Diken Zırh: kalkanla engellenen hasarın bir kısmı geri döner
        if (Has("war_thorns") && ClassWeapon.Blocking && Enemy.LastAttacker != null)
        {
            var eh = Enemy.LastAttacker.GetComponent<Health>();
            if (eh != null && !eh.IsDead) { eh.TakeDamage(Enemy.LastAttacker.attackDamage * 0.3f); GameFx.HitSpark(Enemy.LastAttacker.transform.position); }
        }

        // Son Kale
        if (Has("war_laststand") && now >= lastStandReady && h.Current - amount < h.maxHealth * 0.25f)
        {
            lastStandReady = now + 60f;
            lastStandUntil = now + 5f;
            amount *= 0.5f;
            FloatingText.Spawn((Vector2)h.transform.position + Vector2.up, "SON KALE!", new Color(0.6f, 0.8f, 1f), 45);
        }
        return amount;
    }

    void OnAnyDied(Health h)
    {
        if (h == null || h.GetComponent<Enemy>() == null) return;
        if (Has("war_hero")) heroUntil = Time.time + 3f;
    }

    public override bool Cast(SkillDef s)
    {
        Vector2 me = SkillKit.PlayerPos;
        Vector2 aim = SkillKit.AimDir;
        float baseDmg = W != null ? W.BaseDamage : 25f;
        switch (s.id)
        {
            case "war_bash":
            {
                int n = 0;
                foreach (var e in SkillKit.InRadius(me, 1.8f))
                {
                    Vector2 v = (Vector2)e.transform.position - me;
                    if (Vector2.Angle(aim, v) > 60f) continue;
                    SkillKit.Damage(e, 15f, v.normalized, 8f);
                    EnemyStatus.Of(e).Stun(1.5f);
                    n++;
                }
                GameFx.Shake(0.1f);
                Combat.PlayFx(SkillKit.Frames("fx/SlashCurved", 32, 32), me + aim * 0.8f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg, 1.4f, 20f, new Color(0.7f, 0.85f, 1f));
                SkillKit.Sfx("sfx/Impact");
                return true;
            }
            case "war_unbreak":
            {
                unbreakUntil = Time.time + 6f;
                FollowFx.Spawn(r.transform, SkillKit.Frames("fx/ShieldCircle", 32, 32), 6f, 1.6f, new Color(1f, 0.85f, 0.4f, 0.7f), 90f);
                // Yakındaki düşmanları üstüne çek
                foreach (var e in SkillKit.InRadius(me, 9f))
                {
                    var en = e;
                    float old = en.detectRange;
                    en.detectRange = 12f;
                    SkillKit.After(6f, () => { if (en != null) en.detectRange = old; });
                }
                SkillKit.Sfx("sfx/Shield");
                return true;
            }
            case "war_lunge":
            {
                Vector2 to = SkillKit.Mouse;
                float dist = Mathf.Min(4.5f, Vector2.Distance(me, to));
                SkillKit.Dash(aim, Mathf.Max(1.5f, dist), 0.18f, 0.25f);
                var slash = SkillKit.Frames("fx/SlashCurved", 32, 32);
                SkillKit.Repeat(0.24f, 0.06f, k =>
                {
                    Vector2 p = SkillKit.PlayerPos;
                    Combat.Arc(p, aim, 1.2f, 360f, baseDmg * 1.2f, 4f, null);
                }, () => Combat.PlayFx(slash, SkillKit.PlayerPos, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg, 1.6f, 20f, Color.white));
                SkillKit.Sfx("sfx/Slash");
                return true;
            }
            case "war_storm":
            {
                var slash = SkillKit.Frames("fx/CircularSlash", 32, 32);
                SkillKit.Repeat(4f, 0.25f, k =>
                {
                    Vector2 p = SkillKit.PlayerPos;
                    Combat.Arc(p, Vector2.right, 1.7f, 360f, baseDmg * 0.5f, 2f, null);
                    Combat.PlayFx(slash, p, Random.Range(0f, 360f), 1.8f, 24f, new Color(0.9f, 0.95f, 1f));
                });
                SkillKit.Sfx("sfx/Slash");
                return true;
            }
            case "war_shout":
                shoutUntil = Time.time + 8f;
                foreach (var m in Minion.All) if (m != null) m.BuffDamage(1.25f, 8f);
                FloatingText.Spawn(me + Vector2.up, "SAVAŞ NARASI!", new Color(1f, 0.6f, 0.3f), 45);
                SkillKit.Fx("fx/CurseHit", 32, 5, me, 1.4f);
                SkillKit.Sfx("sfx/Curse");
                return true;
            case "war_guard":
            {
                foreach (var m in Minion.All.ToArray()) if (m != null && m.tag2 == "guard") Object.Destroy(m.gameObject);
                var g = Minion.Spawn(me + aim * 1.2f, SkillAssets.Get<Texture2D>("sheet/Knight"), "guard", 150f, 14f * DamageMul, 20f);
                if (Time.time < shoutUntil) g.BuffDamage(1.25f, shoutUntil - Time.time);
                SkillKit.Sfx("sfx/Summon");
                return true;
            }
        }
        return false;
    }
}
