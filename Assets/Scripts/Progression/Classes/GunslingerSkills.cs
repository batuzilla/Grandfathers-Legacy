using UnityEngine;

// Hank (Tetikçi) yetenekleri. Tanımlar SkillDefs.cs'de.
public class GunslingerSkills : ClassSkillSet
{
    float deadEyeEndReal = -1f;
    float stormUntil, stormTick, stormAngle;
    int hotStacks;
    float lastHit;
    const float SlowScale = 0.4f;

    public GunslingerSkills(SkillRunner runner) : base(runner)
    {
        Health.AnyDied -= OnAnyDied;
        Health.AnyDied += OnAnyDied;
    }

    public override void Dispose()
    {
        Health.AnyDied -= OnAnyDied;
        if (deadEyeEndReal > 0f && Mathf.Approximately(Time.timeScale, SlowScale)) Time.timeScale = 1f;
    }

    public override void ApplyPassives()
    {
        PlayerDamage.CritChance = Has("gun_steady") ? 0.10f : 0f;
        PlayerDamage.CritMul = Has("gun_head") ? 2.5f : 2f;
        Coin.GoldMul = Has("gun_bounty") ? 1.3f : 1f;
        if (W != null)
        {
            W.projSpeedMul = Has("gun_steady") ? 1.2f : 1f;
            W.projPierce = Has("gun_pierce") ? 1 : 0;
            W.reloadMul = Has("gun_reload") ? 0.6f : 1f;
            W.bonusMagazine = Has("gun_bigmag") ? 2 : 0;
        }
        PlayerDamage.OnHit = Has("gun_hot") ? (System.Action<Enemy, Vector2, float>)((e, p, d) => { hotStacks = Mathf.Min(8, hotStacks + 1); lastHit = Time.time; }) : null;
    }

    void OnAnyDied(Health h)
    {
        if (h == null || h.GetComponent<Enemy>() == null) return;
        if (Has("gun_legend") && W != null) W.AddAmmo(1);
    }

    public override void Tick()
    {
        // Sıcak Namlu
        if (Time.time - lastHit > 1.5f) hotStacks = 0;
        if (W != null) W.bonusSpeedMul = 1f + hotStacks * 0.05f;

        // Ölü Göz bitişi (gerçek zamanla)
        if (deadEyeEndReal > 0f && Time.unscaledTime >= deadEyeEndReal)
        {
            if (Mathf.Approximately(Time.timeScale, SlowScale)) Time.timeScale = 1f;
            if (Time.timeScale != 0f) deadEyeEndReal = -1f;   // duraklatılmışsa sonra tekrar dene
        }

        // Kurşun Yağmuru
        if (W != null) W.infiniteAmmo = Time.time < stormUntil;
        if (Time.time < stormUntil && W != null)
        {
            stormTick -= Time.deltaTime;
            if (stormTick <= 0f)
            {
                stormTick = 0.07f;
                stormAngle += 37f;
                Vector2 d = Quaternion.Euler(0f, 0f, stormAngle) * Vector2.right;
                W.Fire(SkillKit.PlayerPos + d * 0.5f, d, W.BaseDamage * 0.6f);
                W.Recoil();
            }
        }
    }

    public override bool Cast(SkillDef s)
    {
        Vector2 me = SkillKit.PlayerPos;
        Vector2 aim = SkillKit.AimDir;
        switch (s.id)
        {
            case "gun_deadeye":
                Time.timeScale = SlowScale;
                deadEyeEndReal = Time.unscaledTime + 3f;
                PlayerDamage.ForceCritUntil = Time.time + 3f * SlowScale;
                if (W != null) W.FullMag();
                FloatingText.Spawn(me + Vector2.up, "ÖLÜ GÖZ", new Color(1f, 0.3f, 0.3f), 45);
                SkillKit.Sfx("sfx/Curse");
                return true;

            case "gun_last":
            {
                if (W == null) return false;
                var pr = W.Fire(me + aim * 0.6f, aim, W.BaseDamage * 5f, (e, p) =>
                {
                    if (e == null) return;
                    var h = e.GetComponent<Health>();
                    var st = EnemyStatus.Of(e);
                    if (h != null && !h.IsDead && !st.IsBoss && h.Current <= h.maxHealth * 0.35f) h.TakeDamage(h.Current + 9999f);
                }, 2.5f);
                pr.pierce = 99;
                pr.SpeedUp(1.5f);
                W.Recoil();
                GameFx.Shake(0.2f);
                SkillKit.Sfx("sfx/Gun", 1f);
                return true;
            }

            case "gun_fan":
            {
                if (W == null) return false;
                int n = Mathf.Max(3, W.Ammo);
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(-25f, 25f, n == 1 ? 0.5f : i / (float)(n - 1));
                    Vector2 d = Quaternion.Euler(0f, 0f, a) * aim;
                    W.Fire(me + d * 0.6f, d, W.BaseDamage);
                }
                W.EmptyMag();
                W.Recoil();
                GameFx.Shake(0.12f);
                SkillKit.Sfx("sfx/Gun", 1f);
                return true;
            }

            case "gun_storm":
                stormUntil = Time.time + 4f;
                return true;

            case "gun_dynamite":
            {
                Vector2 to = SkillKit.Mouse;
                if (Vector2.Distance(me, to) > 7f) to = me + aim * 7f;
                var dyn = SkillKit.Frames("fx/Dynamite", 16, 16);
                bool dirty = Has("gun_dirty");
                // Fırlat: kısa bir yay çizip düşsün, 0.6 sn sonra patlasın
                var go = new GameObject("Dynamite");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = dyn != null ? dyn[0] : null;
                sr.sortingOrder = 20;
                var th = go.AddComponent<Thrown>();
                th.from = me; th.to = to; th.time = 0.45f;
                th.onLand = () => SkillKit.After(0.5f, () => { SkillKit.Explode(to, 2f, 60f, dirty ? 2f : 0f); if (go != null) Object.Destroy(go); });
                return true;
            }

            case "gun_roll":
                SkillKit.Dash(aim, 3f, 0.2f, 0.3f);
                return true;
        }
        return false;
    }
}

// Yay çizerek atılan nesne (dinamit, balta vb.)
public class Thrown : MonoBehaviour
{
    public Vector2 from, to;
    public float time = 0.4f, height = 1.2f, spin = 540f;
    public System.Action onLand;
    float t;
    bool landed;

    void Update()
    {
        if (landed) return;
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / time);
        Vector2 p = Vector2.Lerp(from, to, k);
        p.y += Mathf.Sin(k * Mathf.PI) * height;
        transform.position = p;
        transform.Rotate(0f, 0f, spin * Time.deltaTime);
        if (k >= 1f) { landed = true; onLand?.Invoke(); }
    }
}
