using UnityEngine;

// Ulfric (Berserker) yetenekleri. Tanımlar SkillDefs.cs'de.
public class BerserkerSkills : ClassSkillSet
{
    static float undyingReady;
    float undyingUntil, frenzyUntil, whirlUntil, whirlTick;
    float baseDamage = 1f;
    SpriteRenderer body;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { undyingReady = 0f; }

    public BerserkerSkills(SkillRunner runner) : base(runner)
    {
        Health.AnyDied -= OnAnyDied;
        Health.AnyDied += OnAnyDied;
        if (H != null) H.filter = Filter;
        body = r.GetComponent<SpriteRenderer>();
    }

    public override void Dispose()
    {
        Health.AnyDied -= OnAnyDied;
        if (r != null && H != null && H.filter == Filter) H.filter = null;
    }

    public override void ApplyPassives()
    {
        if (W != null) W.bonusRage = Has("ber_anger") ? 0.3f : 0f;
        baseDamage = Has("ber_heavy") ? 1.15f : 1f;
        if (Has("ber_hide")) SkillBuffs.BonusMaxHealth += 40f;
        ColdClimate.DrainMul = Has("ber_wolf") ? 0.7f : 1f;
        PlayerDamage.TargetMul = Has("ber_execute") ? (System.Func<Health, float>)(h => h.Current < h.maxHealth * 0.2f ? 2f : 1f) : null;
    }

    void OnAnyDied(Health h)
    {
        if (h == null || h.GetComponent<Enemy>() == null) return;
        if (Has("ber_thirst") && H != null && !H.IsDead) H.Heal(H.maxHealth * 0.08f);
    }

    float Filter(Health h, float amount)
    {
        float now = Time.time;
        if (Has("ber_defy") && HpRatio < 0.3f) amount *= 0.75f;
        if (now < undyingUntil) return Mathf.Min(amount, Mathf.Max(0f, h.Current - 1f));
        if (Has("ber_undying") && amount >= h.Current && now >= undyingReady)
        {
            undyingReady = now + 180f;
            undyingUntil = now + 4f;
            FloatingText.Spawn((Vector2)h.transform.position + Vector2.up, "ÖLÜMSÜZ ÖFKE!", new Color(1f, 0.3f, 0.2f), 45);
            return Mathf.Max(0f, h.Current - 1f);
        }
        return amount;
    }

    public override void Tick()
    {
        float now = Time.time;
        bool frenzy = now < frenzyUntil;
        if (W != null)
        {
            W.bonusDamageMul = baseDamage * (frenzy ? 1.5f : 1f);
            W.bonusSpeedMul = frenzy ? 2f : 1f;
        }
        float sp = Has("ber_wolf") ? 1.1f : 1f;
        if (now < whirlUntil) sp *= 1.2f;
        SkillBuffs.Speed = sp;
        if (Has("ber_regen")) Regen(4f, 4f);
        if (body != null && (frenzy || now < undyingUntil)) body.color = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.4f), 0.5f + 0.3f * Mathf.Sin(now * 12f));
        else if (body != null && body.color != Color.white && !(now < whirlUntil)) body.color = Color.white;

        if (now < whirlUntil)
        {
            whirlTick -= Time.deltaTime;
            if (whirlTick <= 0f)
            {
                whirlTick = 0.25f;
                Vector2 p = SkillKit.PlayerPos;
                float dmg = W != null ? W.BaseDamage * 0.5f : 15f;
                Combat.Arc(p, Vector2.right, 1.7f, 360f, dmg, 3f, null);
                Combat.PlayFx(SkillKit.Frames("fx/CircularSlash", 32, 32), p, Random.Range(0f, 360f), 1.9f, 24f, new Color(1f, 0.8f, 0.7f));
            }
        }
    }

    public override bool Cast(SkillDef s)
    {
        Vector2 me = SkillKit.PlayerPos;
        Vector2 aim = SkillKit.AimDir;
        float baseDmg = W != null ? W.BaseDamage : 30f;
        switch (s.id)
        {
            case "ber_cry":
                foreach (var e in SkillKit.InRadius(me, 3.5f))
                {
                    Vector2 away = ((Vector2)e.transform.position - me).normalized;
                    e.Knockback(away * 3.5f, 2f);
                    FloatingText.Spawn((Vector2)e.transform.position + Vector2.up * 0.8f, "!", new Color(1f, 0.5f, 0.3f), 40);
                }
                GameFx.Shake(0.12f);
                SkillKit.Fx("fx/CurseHit", 32, 5, me, 2f);
                SkillKit.Sfx("sfx/Curse");
                return true;

            case "ber_frenzy":
                frenzyUntil = Time.time + 8f;
                FloatingText.Spawn(me + Vector2.up, "ÇILGINLIK!", new Color(1f, 0.3f, 0.2f), 45);
                return true;

            case "ber_throw":
            {
                var go = new GameObject("ThrownAxe");
                go.transform.position = me;
                var sr = go.AddComponent<SpriteRenderer>();
                var c = PlayerClass.Current;
                sr.sprite = c != null ? c.weaponIcon : null;
                sr.sortingOrder = 20;
                if (sr.sprite != null) go.transform.localScale = Vector3.one * (sr.sprite.pixelsPerUnit / 16f) * 1.2f;
                var b = go.AddComponent<Boomerang>();
                b.dir = aim; b.distance = 5.5f; b.speed = 11f; b.damage = baseDmg * 1.1f;
                SkillKit.Sfx("sfx/Slash");
                return true;
            }

            case "ber_slam":
                SkillKit.Fx("fx/Smoke", 32, 6, me, 3f);
                SkillKit.Pulse(me, 2.5f, 35f, 5f, 1.2f);
                GameFx.Shake(0.2f);
                SkillKit.Sfx("sfx/Impact", 1f);
                return true;

            case "ber_whirl":
                whirlUntil = Time.time + 5f;
                whirlTick = 0f;
                return true;

            case "ber_leap":
            {
                Vector2 to = SkillKit.Mouse;
                float dist = Mathf.Clamp(Vector2.Distance(me, to), 1.5f, 5f);
                SkillKit.Dash(aim, dist, 0.3f, 0.35f);
                SkillKit.After(0.3f, () =>
                {
                    Vector2 p = SkillKit.PlayerPos;
                    SkillKit.Pulse(p, 1.8f, 30f, 5f);
                    GameFx.Smoke(p, 1.5f);
                    GameFx.Shake(0.18f);
                    SkillKit.Sfx("sfx/Impact", 1f);
                });
                return true;
            }
        }
        return false;
    }
}

// Gidip geri dönen balta: her yönde her düşmana bir kez vurur
public class Boomerang : MonoBehaviour
{
    public Vector2 dir;
    public float distance = 5f, speed = 10f, damage = 30f;
    float traveled;
    bool returning;
    readonly System.Collections.Generic.HashSet<Enemy> hitOut = new System.Collections.Generic.HashSet<Enemy>();
    readonly System.Collections.Generic.HashSet<Enemy> hitBack = new System.Collections.Generic.HashSet<Enemy>();

    void Update()
    {
        transform.Rotate(0f, 0f, 900f * Time.deltaTime);
        Vector2 pos = transform.position;
        if (!returning)
        {
            Vector2 step = dir * speed * Time.deltaTime;
            transform.position = pos + step;
            traveled += step.magnitude;
            if (traveled >= distance) returning = true;
        }
        else
        {
            Vector2 target = SkillKit.PlayerPos;
            Vector2 v = target - pos;
            if (v.magnitude < 0.4f) { Destroy(gameObject); return; }
            transform.position = pos + v.normalized * speed * 1.2f * Time.deltaTime;
        }

        var set = returning ? hitBack : hitOut;
        foreach (var e in SkillKit.InRadius(transform.position, 0.7f))
        {
            if (!set.Add(e)) continue;
            SkillKit.Damage(e, damage, returning ? -dir : dir, 3f);
        }
    }
}
