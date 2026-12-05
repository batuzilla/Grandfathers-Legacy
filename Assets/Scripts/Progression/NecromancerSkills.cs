using UnityEngine;

// Vexis (Necromancer) yetenekleri. Tanımlar ve metinler SkillDefs.cs'de.
public class NecromancerSkills : ClassSkillSet
{
    static float undyingReady;          // Ölümsüz bekleme süresi (sahneler arası)
    float invulnUntil, shieldUntil;
    SpriteRenderer shieldFx;
    Sprite[] shieldFrames;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { undyingReady = 0f; }

    public NecromancerSkills(SkillRunner runner) : base(runner)
    {
        Health.AnyDied -= OnAnyDied;
        Health.AnyDied += OnAnyDied;
        if (r.Health != null) r.Health.filter = Filter;
    }

    public override void Dispose()
    {
        Health.AnyDied -= OnAnyDied;
        if (r != null && r.Health != null && r.Health.filter == Filter) r.Health.filter = null;
    }

    float ArmorMul => Has("nec_bonearmor") ? 1.3f : 1f;

    // ---------------- Pasifler ----------------
    public override void ApplyPassives()
    {
        var w = r.Weapon;
        if (w == null) return;
        w.bonusLifesteal = Has("nec_drain") ? 0.10f : 0f;
        w.splitEvery = Has("nec_storm") ? 5 : 0;
        if (Has("nec_rot"))
            w.ExtraHit = (e, p, dmg) => { if (e != null) EnemyStatus.Of(e).Poison(dmg * 0.33f, 3f); };
        else w.ExtraHit = null;
    }

    // Ölümsüz + Ruh Kalkanı sonrası dokunulmazlık
    float Filter(Health h, float amount)
    {
        if (Time.time < invulnUntil) return 0f;
        if (Has("nec_undying") && amount >= h.Current && Time.time >= undyingReady)
        {
            undyingReady = Time.time + 180f;
            invulnUntil = Time.time + 3f;
            FloatingText.Spawn((Vector2)h.transform.position + Vector2.up, "ÖLÜMSÜZ!", new Color(0.8f, 0.6f, 1f), 40);
            GameFx.Play(SkillAssets.Get<Texture2D>("fx/CurseHit"), 32, 5, 12f, h.transform.position, 1.4f);
            return Mathf.Max(0f, h.Current - 1f);
        }
        return amount;
    }

    // Cesetten Doğuş
    void OnAnyDied(Health h)
    {
        if (h == null || h.GetComponent<Enemy>() == null || !Has("nec_rise")) return;
        if (Random.value > 0.15f) return;
        Minion.Spawn(h.transform.position, SkillAssets.Get<Texture2D>("sheet/Skeleton"), "risen", 45f * ArmorMul, 8f * ArmorMul * DamageMul, 20f);
    }

    public override void Tick()
    {
        // Ruh Kalkanı süresi ve görseli
        var h = r.Health;
        if (h == null) return;
        if (h.shield > 0f && Time.time >= shieldUntil) h.shield = 0f;
        bool on = h.shield > 0f;
        if (on && shieldFx == null)
        {
            var go = new GameObject("SoulShieldFx");
            go.transform.SetParent(r.transform, false);
            shieldFx = go.AddComponent<SpriteRenderer>();
            shieldFx.sortingOrder = 30;
            shieldFx.color = new Color(0.75f, 0.55f, 1f, 0.75f);
            shieldFrames = SheetUtil.Slice(SkillAssets.Get<Texture2D>("fx/ShieldCircle"), 32, 32, 16f);
        }
        if (shieldFx != null)
        {
            shieldFx.enabled = on;
            if (on && shieldFrames != null && shieldFrames.Length > 0) shieldFx.sprite = shieldFrames[(int)(Time.time * 10f) % shieldFrames.Length];
        }
    }

    // ---------------- Aktifler ----------------
    public override bool Cast(SkillDef s)
    {
        switch (s.id)
        {
            case "nec_skeleton": return SummonSkeletons();
            case "nec_giant": return SummonGiant();
            case "nec_curse": return CurseArea();
            case "nec_doom": return DoomTarget();
            case "nec_shield": return SoulShield();
            case "nec_explode": return ExplodeCorpse();
        }
        return false;
    }

    bool SummonSkeletons()
    {
        // Eski çağrılanları kaldır, yenilerini çağır (sayı = yetenek seviyesi)
        foreach (var m in Minion.All.ToArray()) if (m != null && m.tag2 == "skeleton") Object.Destroy(m.gameObject);
        int count = Mathf.Max(1, Rank("nec_skeleton"));
        var sheet = SkillAssets.Get<Texture2D>("sheet/Skeleton");
        Vector2 me = r.transform.position;
        for (int i = 0; i < count; i++)
        {
            Vector2 pos = me + (Vector2)(Quaternion.Euler(0f, 0f, i * 120f + 30f) * Vector2.right) * 1.1f;
            bool archer = i == 0 && Has("nec_archer");
            Minion.Spawn(pos, sheet, "skeleton", 60f * ArmorMul, (archer ? 7f : 9f) * ArmorMul * DamageMul, 25f, 1f, archer);
        }
        AudioManager.Play(SkillAssets.Get<AudioClip>("sfx/Summon"), 0.8f);
        return true;
    }

    bool SummonGiant()
    {
        foreach (var m in Minion.All.ToArray()) if (m != null && m.tag2 == "giant") Object.Destroy(m.gameObject);
        Vector2 pos = (Vector2)r.transform.position + Vector2.right * 1.2f;
        Minion.Spawn(pos, SkillAssets.Get<Texture2D>("sheet/SkeletonDemon"), "giant", 300f * ArmorMul, 24f * ArmorMul * DamageMul, 15f, 2f, false, 1.8f);
        GameFx.Shake(0.15f);
        AudioManager.Play(SkillAssets.Get<AudioClip>("sfx/Summon"), 1f);
        return true;
    }

    bool CurseArea()
    {
        Vector2 c = r.MouseWorld;
        const float radius = 2.5f;
        GameFx.Play(SkillAssets.Get<Texture2D>("fx/CurseArea"), 32, 5, 12f, c, radius * 1.1f);
        foreach (var e in Enemy.All.ToArray())
        {
            if (e == null || e.IsDead) continue;
            if (Vector2.Distance(e.transform.position, c) > radius) continue;
            EnemyStatus.Of(e).Curse(6f, 1.25f, 0.3f, Has("nec_fear"), Has("nec_contagion"));
        }
        AudioManager.Play(SkillAssets.Get<AudioClip>("sfx/Curse"), 0.8f);
        return true;
    }

    bool DoomTarget()
    {
        Vector2 c = r.MouseWorld;
        Enemy best = null;
        float bd = 3f;
        foreach (var e in Enemy.All)
        {
            if (e == null || e.IsDead) continue;
            float d = Vector2.Distance(e.transform.position, c);
            if (d < bd) { bd = d; best = e; }
        }
        if (best == null) { Notice.Show("Ölüm Hükmü: imlecin yakınında düşman yok.", 2f); return false; }
        EnemyStatus.Of(best).Doom(6f, 200f * DamageMul);
        AudioManager.Play(SkillAssets.Get<AudioClip>("sfx/Curse"), 1f);
        return true;
    }

    bool SoulShield()
    {
        var h = r.Health;
        if (h == null) return false;
        h.shield = 40f;
        shieldUntil = Time.time + 8f;
        AudioManager.Play(SkillAssets.Get<AudioClip>("sfx/Shield"), 0.8f);
        return true;
    }

    bool ExplodeCorpse()
    {
        Vector2 c = r.MouseWorld;
        var corpse = Corpse.Nearest(c, 3f);
        if (corpse == null || Vector2.Distance(corpse.transform.position, r.transform.position) > 10f)
        {
            Notice.Show("Ceset Patlatma: imlecin yakınında ceset yok.", 2f);
            return false;
        }
        Vector2 p = corpse.transform.position;
        float dmg = (40f + corpse.maxHealth * 0.5f) * DamageMul;
        corpse.Consume();
        GameFx.Explosion(p, 2.2f);
        GameFx.Shake(0.15f);
        foreach (var e in Enemy.All.ToArray())
        {
            if (e == null || e.IsDead) continue;
            Vector2 v = (Vector2)e.transform.position - p;
            if (v.magnitude > 2.2f) continue;
            var h = e.GetComponent<Health>();
            if (h != null) h.TakeDamage(dmg);
            e.Knockback((v.sqrMagnitude > 0.001f ? v.normalized : Vector2.up) * 6f);
        }
        return true;
    }
}
