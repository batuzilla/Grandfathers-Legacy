using UnityEngine;

// Vesper (Okçu) yetenekleri. Tanımlar SkillDefs.cs'de.
public class ArcherSkills : ClassSkillSet
{
    float windUntil;
    Sprite[] arrowFrames;

    public ArcherSkills(SkillRunner runner) : base(runner)
    {
        arrowFrames = SkillKit.Frames("fx/Arrow", 13, 5);
    }

    public override void ApplyPassives()
    {
        PlayerDamage.CritChance = Has("arc_eye") ? 0.10f : 0f;
        PlayerDamage.TargetMul = Has("arc_weak") ? (System.Func<Health, float>)(h => h.Current < h.maxHealth * 0.5f ? 1.3f : 1f) : null;
        var bow = Bow;
        if (bow != null)
        {
            bow.pierce = Has("arc_pierce") ? 1 : 0;
            bow.multiEvery = Has("arc_multi") ? 4 : 0;
        }
        if (Has("arc_fire")) PlayerDamage.OnHit = (e, p, d) => { if (e != null) EnemyStatus.Of(e).Burn(d * 0.25f, 3f, false); };
        else PlayerDamage.OnHit = null;
        SkillBuffs.HideMul = Has("arc_reward") ? 2 : 1;
        SkillBuffs.XpMul = Has("arc_reward") ? 1.25f : 1f;
    }

    public override void Tick()
    {
        float sp = Has("arc_swift") ? 1.1f : 1f;
        if (Time.time < windUntil) sp *= 1.3f;
        SkillBuffs.Speed = sp;
    }

    public override bool Cast(SkillDef s)
    {
        var bow = Bow;
        Vector2 aim = SkillKit.AimDir;
        switch (s.id)
        {
            case "arc_snipe":
            {
                if (bow == null) return false;
                var a = bow.SpawnArrow(aim, 3f, 1.8f, 1.3f);
                a.pierce += 2;
                bow.NotifyShot();
                GameAudio.Shoot();
                return true;
            }
            case "arc_death":
            {
                if (bow == null) return false;
                var a = bow.SpawnArrow(aim, 6f, 1.6f, 2.6f);
                a.pierce = 99;
                a.knockback *= 3f;
                GameFx.Shake(0.15f);
                GameAudio.Shoot();
                return true;
            }
            case "arc_explode":
            {
                if (bow == null) return false;
                var a = bow.SpawnArrow(aim, 1f, 1f, 1.2f);
                a.pierce = 0;
                a.onHit = (e, p, d) => SkillKit.Explode(p, 1.7f, 30f);
                var sr = a.GetComponentInChildren<SpriteRenderer>();
                if (sr != null) sr.color = new Color(1f, 0.6f, 0.4f);
                GameAudio.Shoot();
                return true;
            }
            case "arc_rain": return Rain(SkillKit.Mouse, 2f, 3f, 0.12f, 8f);
            case "arc_sky": return Rain(SkillKit.Mouse, 4f, 5f, 0.04f, 10f);
            case "arc_roll":
            {
                SkillKit.Dash(aim, 3.2f, 0.2f, 0.3f);
                if (Has("arc_camo")) SkillBuffs.StealthUntil = Time.time + 2.2f;
                if (Has("arc_wind")) windUntil = Time.time + 2f;
                // Rüzgâr Gibi: bekleme süresi yarıya (çalıştırıcı tam süreyi yazar, burada geri alıyoruz)
                if (Has("arc_wind")) SkillKit.After(0f, () => SkillRunnerHalve(s));
                return true;
            }
        }
        return false;
    }

    static void SkillRunnerHalve(SkillDef s)
    {
        SkillRunner.Instance?.ScaleCooldown(s, 0.5f);
    }

    bool Rain(Vector2 c, float radius, float duration, float interval, float dmg)
    {
        SkillKit.Repeat(duration, interval, k =>
        {
            Vector2 p = c + Random.insideUnitCircle * radius;
            var spr = arrowFrames != null && arrowFrames.Length > 0 ? arrowFrames[0] : null;
            SkillKit.Drop(spr, p, 0.25f, Color.white, 1f, -60f, () =>
            {
                foreach (var e in SkillKit.InRadius(p, 0.7f)) SkillKit.Damage(e, dmg, Vector2.down, 1f);
                GameFx.HitSpark(p, 0.3f);
            });
        });
        SkillKit.Sfx("sfx/Slash", 0.5f);
        return true;
    }
}
