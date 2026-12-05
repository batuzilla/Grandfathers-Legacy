using UnityEngine;

// Düşman üzerindeki geçici durumlar: zehir, lanet, korku, ölüm hükmü.
public class EnemyStatus : MonoBehaviour
{
    Enemy enemy;
    Health health;
    SpriteRenderer sr;

    float dotDps, dotUntil, dotTick;
    float curseUntil, curseMul = 1.25f;
    public bool fearOnCurse;
    public bool contagious;
    float fearRoll;
    float doomUntil = -1f, doomBossDamage;
    GameObject doomMark;

    public bool Cursed => Time.time < curseUntil;

    float stunUntil, frozenUntil;
    float burnDps, burnUntil, burnTick;
    public bool burnSpreads;
    public bool Frozen => Time.time < frozenUntil;
    public bool Stunned => Time.time < stunUntil;
    public bool Burning => Time.time < burnUntil;

    public static bool IsStunned(Enemy e)
    {
        var s = e != null ? e.GetComponent<EnemyStatus>() : null;
        return s != null && s.Stunned;
    }

    // Sersemlet (freeze = buzla dondur: mavi, Kırılgan bonusu)
    public void Stun(float seconds, bool freeze = false)
    {
        if (IsBoss) seconds *= 0.4f;
        stunUntil = Mathf.Max(stunUntil, Time.time + seconds);
        if (freeze) frozenUntil = Mathf.Max(frozenUntil, Time.time + seconds);
        enemy.Knockback(Vector2.zero, seconds);
        EnemySlow.Apply(enemy, 1f, seconds, freeze ? new Color(0.5f, 0.85f, 1f) : new Color(1f, 1f, 0.6f));
    }

    public void Burn(float dps, float seconds, bool spreads)
    {
        burnDps = Mathf.Max(burnDps, dps);
        burnUntil = Mathf.Max(burnUntil, Time.time + seconds);
        burnSpreads |= spreads;
    }
    public bool IsBoss => GetComponent<BossAnimator>() != null;

    public static EnemyStatus Of(Enemy e)
    {
        if (e == null) return null;
        var s = e.GetComponent<EnemyStatus>();
        if (s == null)
        {
            s = e.gameObject.AddComponent<EnemyStatus>();
            s.enemy = e;
            s.health = e.GetComponent<Health>();
            s.sr = e.GetComponent<SpriteRenderer>();
            if (s.health != null) s.health.OnDied += s.OnDied;
        }
        return s;
    }

    public void Poison(float dps, float seconds)
    {
        dotDps = Mathf.Max(dotDps, dps);
        dotUntil = Mathf.Max(dotUntil, Time.time + seconds);
    }

    public void Curse(float seconds, float damageMul, float slow, bool fear, bool spreads)
    {
        curseUntil = Mathf.Max(curseUntil, Time.time + seconds);
        curseMul = damageMul;
        fearOnCurse |= fear;
        contagious |= spreads;
        if (slow > 0f) EnemySlow.Apply(enemy, slow, seconds, new Color(0.78f, 0.55f, 1f));
        GameFx.Play(SkillAssets.Get<Texture2D>("fx/CurseHit"), 32, 5, 14f, transform.position, 0.6f);
    }

    public void Doom(float seconds, float bossDamage)
    {
        doomUntil = Time.time + seconds;
        doomBossDamage = bossDamage;
        if (doomMark == null)
        {
            doomMark = new GameObject("DoomMark");
            doomMark.transform.SetParent(transform, false);
            doomMark.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            var m = doomMark.AddComponent<SpriteRenderer>();
            m.sprite = SkillAssets.Icon("Death");
            m.sortingOrder = 30;
            doomMark.transform.localScale = Vector3.one * 0.6f;
        }
    }

    void Update()
    {
        if (health == null || health.IsDead) return;
        float now = Time.time;

        // Zehir: saniyede 4 tik
        if (now < dotUntil)
        {
            dotTick += Time.deltaTime;
            if (dotTick >= 0.25f)
            {
                dotTick = 0f;
                health.TakeDamage(dotDps * 0.25f);
                if (health.IsDead) return;
            }
        }
        else dotDps = 0f;

        // Yanma
        if (now < burnUntil)
        {
            burnTick += Time.deltaTime;
            if (burnTick >= 0.25f)
            {
                burnTick = 0f;
                health.TakeDamage(burnDps * 0.25f);
                if (Random.value < 0.5f) GameFx.Play(SkillAssets.Get<Texture2D>("fx/Fire"), 12, 8, 12f, (Vector2)transform.position + Random.insideUnitCircle * 0.3f, 0.5f);
                if (health.IsDead) return;
            }
        }
        else burnDps = 0f;

        // Lanet
        bool cursed = now < curseUntil;
        health.incomingMul = cursed ? curseMul : 1f;
        if (cursed && fearOnCurse && !IsBoss)
        {
            fearRoll -= Time.deltaTime;
            if (fearRoll <= 0f)
            {
                fearRoll = 1f;
                if (Random.value < 0.2f)
                {
                    var p = GameObject.FindGameObjectWithTag("Player");
                    if (p != null)
                    {
                        Vector2 away = ((Vector2)transform.position - (Vector2)p.transform.position).normalized;
                        enemy.Knockback(away * 3.2f, 1.5f);
                        FloatingText.Spawn(transform.position + Vector3.up * 0.8f, "!", new Color(0.8f, 0.6f, 1f), 40);
                    }
                }
            }
        }

        // Ölüm Hükmü
        if (doomUntil > 0f)
        {
            if (!IsBoss && health.Current <= health.maxHealth * 0.3f)
            {
                doomUntil = -1f;
                if (doomMark != null) Destroy(doomMark);
                GameFx.Explosion(transform.position, 1.2f);
                health.TakeDamage(health.Current + 9999f);
                return;
            }
            if (now >= doomUntil)
            {
                doomUntil = -1f;
                if (doomMark != null) Destroy(doomMark);
                if (IsBoss)
                {
                    GameFx.Explosion(transform.position, 1.6f);
                    GameFx.Shake(0.15f);
                    health.TakeDamage(doomBossDamage);
                }
            }
        }
    }

    void OnDied()
    {
        if (health != null) health.incomingMul = 1f;
        // Alev Yayılımı
        if (Burning && burnSpreads)
        {
            foreach (var e in Enemy.All)
            {
                if (e == null || e.IsDead || e == enemy) continue;
                if (Vector2.Distance(e.transform.position, transform.position) > 2.5f) continue;
                Of(e).Burn(burnDps, 3f, true);
            }
        }
        if (!(Cursed && contagious)) return;
        // Bulaşıcı Lanet: yakındakilere geç
        float left = curseUntil - Time.time;
        foreach (var e in Enemy.All)
        {
            if (e == null || e.IsDead || e == enemy) continue;
            if (Vector2.Distance(e.transform.position, transform.position) > 3f) continue;
            Of(e).Curse(Mathf.Max(3f, left), curseMul, 0.3f, fearOnCurse, true);
        }
    }
}
