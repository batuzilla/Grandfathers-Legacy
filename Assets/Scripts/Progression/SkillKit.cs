using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Yeteneklerin etkilediği genel oyuncu değerleri. Her sınıfın skill seti her kare/değişimde bunları ayarlar.
public static class SkillBuffs
{
    public static float Speed = 1f;          // yürüme hızı çarpanı
    public static float DamageTaken = 1f;    // alınan hasar çarpanı
    public static float BlockSpeed = 0.5f;   // kalkanla yürürken hız
    public static float BlockDamage = -1f;   // <0: sınıfın kendi değeri
    public static float InvulnUntil;         // takla vb. sırasında hasar yok
    public static float StealthUntil;        // düşmanlar oyuncuyu görmez
    public static int HideMul = 1;           // geyik derisi çarpanı
    public static float XpMul = 1f;
    public static float CooldownMul = 1f;
    public static float BonusMaxHealth;

    public static bool Stealthed => Time.time < StealthUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        Speed = 1f; DamageTaken = 1f; BlockSpeed = 0.5f; BlockDamage = -1f;
        InvulnUntil = 0f; StealthUntil = 0f; HideMul = 1; XpMul = 1f; CooldownMul = 1f; BonusMaxHealth = 0f;
        Coin.GoldMul = 1f;
        ColdClimate.DrainMul = 1f;
    }
}

// Oyuncunun verdiği hasara uygulanan ortak kurallar: genel çarpan, kritik vuruş, hedefe göre bonus, vuruş sonrası etkiler.
public static class PlayerDamage
{
    public static float Mul = 1f;
    public static float CritChance;
    public static float CritMul = 2f;
    public static float ForceCritUntil;
    public static Func<Health, float> TargetMul;              // ör. canı az olana +%30
    public static Action<Enemy, Vector2, float> OnHit;        // ör. yakma, kanatma

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        Mul = 1f; CritChance = 0f; CritMul = 2f; ForceCritUntil = 0f; TargetMul = null; OnHit = null;
    }

    public static float Roll(Health target, float dmg, Vector2 pos)
    {
        dmg *= Mul;
        if (TargetMul != null && target != null) dmg *= TargetMul(target);
        bool crit = Time.time < ForceCritUntil || (CritChance > 0f && UnityEngine.Random.value < CritChance);
        if (crit)
        {
            dmg *= CritMul;
            FloatingText.Spawn(pos + Vector2.up * 0.6f, "KRİTİK!", new Color(1f, 0.85f, 0.3f), 45);
        }
        return dmg;
    }
}

// Yetenek yazarken sık kullanılan yardımcılar.
public static class SkillKit
{
    public static GameObject PlayerGo => SkillRunner.Instance != null ? SkillRunner.Instance.gameObject : GameObject.FindGameObjectWithTag("Player");
    public static Vector2 PlayerPos => PlayerGo != null ? (Vector2)PlayerGo.transform.position : Vector2.zero;
    public static Vector2 Mouse => SkillRunner.Instance != null ? SkillRunner.Instance.MouseWorld : PlayerPos;

    public static Vector2 AimDir
    {
        get { var d = Mouse - PlayerPos; return d.sqrMagnitude > 0.0001f ? d.normalized : Vector2.right; }
    }

    public static List<Enemy> InRadius(Vector2 c, float r)
    {
        var list = new List<Enemy>();
        foreach (var e in Enemy.All)
            if (e != null && !e.IsDead && Vector2.Distance(e.transform.position, c) <= r) list.Add(e);
        return list;
    }

    public static Enemy Nearest(Vector2 c, float maxDist, Enemy except = null)
    {
        Enemy best = null; float bd = maxDist;
        foreach (var e in Enemy.All)
        {
            if (e == null || e.IsDead || e == except) continue;
            float d = Vector2.Distance(e.transform.position, c);
            if (d < bd) { bd = d; best = e; }
        }
        return best;
    }

    // Tek düşmana yetenek hasarı (kritik ve bonuslar dahil)
    public static void Damage(Enemy e, float dmg, Vector2 dir, float knock, bool onHitEffects = true)
    {
        if (e == null || e.IsDead) return;
        var h = e.GetComponent<Health>();
        if (h == null) return;
        Vector2 p = e.transform.position;
        float d = PlayerDamage.Roll(h, dmg, p);
        h.TakeDamage(d);
        GameFx.HitSpark(p);
        if (knock > 0f) e.Knockback(dir * knock);
        if (onHitEffects) PlayerDamage.OnHit?.Invoke(e, p, d);
    }

    // Alan hasarı. Vurulan düşman sayısını döndürür.
    public static int Pulse(Vector2 c, float r, float dmg, float knock, float stun = 0f, bool freeze = false, Action<Enemy> each = null)
    {
        int n = 0;
        foreach (var e in InRadius(c, r))
        {
            Vector2 v = (Vector2)e.transform.position - c;
            Damage(e, dmg, v.sqrMagnitude > 0.001f ? v.normalized : Vector2.up, knock);
            if (stun > 0f && !e.IsDead) EnemyStatus.Of(e).Stun(stun, freeze);
            each?.Invoke(e);
            n++;
        }
        return n;
    }

    public static void Explode(Vector2 c, float r, float dmg, float stun = 0f)
    {
        GameFx.Explosion(c, r * 0.9f);
        GameFx.Shake(0.12f);
        Pulse(c, r, dmg, 6f, stun);
    }

    // Oyuncuyu bir yöne fırlat (duvara çarpar). invuln > 0 ise o süre hasar almaz.
    public static void Dash(Vector2 dir, float distance, float time, float invuln = 0f)
    {
        var go = PlayerGo;
        if (go == null) return;
        var pc = go.GetComponent<PlayerController>();
        if (pc == null) return;
        pc.Dash(dir.normalized * (distance / time), time);
        if (invuln > 0f) SkillBuffs.InvulnUntil = Mathf.Max(SkillBuffs.InvulnUntil, Time.time + invuln);
        GameFx.Smoke(go.transform.position, 0.6f);
    }

    // İmlece ışınlan (en fazla maxDist). Duvarın içine düşmesin diye boş yer arar.
    public static bool Teleport(Vector2 target, float maxDist)
    {
        var go = PlayerGo;
        if (go == null) return false;
        Vector2 from = go.transform.position;
        Vector2 v = target - from;
        if (v.magnitude > maxDist) target = from + v.normalized * maxDist;
        for (int i = 0; i < 10; i++)
        {
            Vector2 p = Vector2.Lerp(target, from, i / 10f);
            bool blocked = false;
            foreach (var c in Physics2D.OverlapCircleAll(p, 0.3f))
                if (!c.isTrigger && c.attachedRigidbody == null) { blocked = true; break; }
            if (blocked) continue;
            GameFx.Smoke(from, 0.8f);
            var rb = go.GetComponent<Rigidbody2D>();
            if (rb != null) rb.position = p; else go.transform.position = p;
            go.transform.position = p;
            GameFx.Smoke(p, 0.8f);
            return true;
        }
        return false;
    }

    // Belirli süre boyunca aralıklarla bir şey yap
    public static Coroutine Repeat(float duration, float interval, Action<float> tick, Action done = null)
    {
        var r = SkillRunner.Instance;
        if (r == null) return null;
        return r.StartCoroutine(RepeatCo(duration, interval, tick, done));
    }

    static IEnumerator RepeatCo(float duration, float interval, Action<float> tick, Action done)
    {
        float t = 0f;
        while (t < duration)
        {
            tick(t / duration);
            yield return new WaitForSeconds(interval);
            t += interval;
        }
        done?.Invoke();
    }

    public static Coroutine After(float seconds, Action a)
    {
        var r = SkillRunner.Instance;
        if (r == null) return null;
        return r.StartCoroutine(AfterCo(seconds, a));
    }

    static IEnumerator AfterCo(float s, Action a) { yield return new WaitForSeconds(s); a(); }

    // Yukarıdan düşen görsel (ok yağmuru, meteor, kar)
    public static void Drop(Sprite sprite, Vector2 target, float time, Color tint, float scale, float angle, Action onLand)
    {
        var go = new GameObject("Drop");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = tint;
        sr.sortingOrder = 25;
        go.transform.localScale = Vector3.one * scale;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        var f = go.AddComponent<Falling>();
        f.from = target + new Vector2(-0.6f, 3.5f);
        f.to = target;
        f.time = time;
        f.onLand = onLand;
    }

    // Kısa ömürlü çizgi (şimşek zinciri)
    public static void Bolt(Vector2 a, Vector2 b, Color c)
    {
        var go = new GameObject("Bolt");
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = Mats.Unlit;
        lr.positionCount = 5;
        lr.widthMultiplier = 0.08f;
        lr.startColor = lr.endColor = c;
        lr.sortingOrder = 40;
        for (int i = 0; i < 5; i++)
        {
            Vector2 p = Vector2.Lerp(a, b, i / 4f);
            if (i > 0 && i < 4) p += UnityEngine.Random.insideUnitCircle * 0.25f;
            lr.SetPosition(i, p);
        }
        UnityEngine.Object.Destroy(go, 0.15f);
    }

    public static Sprite[] Frames(string key, int w, int h)
    {
        var t = SkillAssets.Get<Texture2D>(key);
        return t != null ? SheetUtil.Slice(t, w, h, 16f) : null;
    }

    public static void Fx(string key, int cell, int frames, Vector2 pos, float scale)
    {
        GameFx.Play(SkillAssets.Get<Texture2D>(key), cell, frames, 14f, pos, scale);
    }

    public static void Sfx(string key, float vol = 0.8f)
    {
        var c = SkillAssets.Get<AudioClip>(key);
        if (c != null) AudioManager.Play(c, vol);
    }
}

public class Falling : MonoBehaviour
{
    public Vector2 from, to;
    public float time = 0.4f;
    public Action onLand;
    float t;

    void Start() { transform.position = from; }

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / time);
        transform.position = Vector2.Lerp(from, to, k * k);
        if (k >= 1f) { onLand?.Invoke(); Destroy(gameObject); }
    }
}

// Bir süre oyuncuyu takip eden, dönen/yanıp sönen görsel (kalkan, aura)
public class FollowFx : MonoBehaviour
{
    public Transform target;
    public Sprite[] frames;
    public float fps = 10f, life = 1f, spin;
    SpriteRenderer sr;
    float t;

    public static FollowFx Spawn(Transform target, Sprite[] frames, float life, float scale, Color tint, float spin = 0f)
    {
        if (target == null || frames == null || frames.Length == 0) return null;
        var go = new GameObject("FollowFx");
        var f = go.AddComponent<FollowFx>();
        f.target = target; f.frames = frames; f.life = life; f.spin = spin;
        f.sr = go.AddComponent<SpriteRenderer>();
        f.sr.sortingOrder = 30;
        f.sr.color = tint;
        go.transform.localScale = Vector3.one * scale;
        return f;
    }

    void Update()
    {
        if (target == null) { Destroy(gameObject); return; }
        t += Time.deltaTime;
        if (t >= life) { Destroy(gameObject); return; }
        transform.position = target.position;
        if (spin != 0f) transform.Rotate(0f, 0f, spin * Time.deltaTime);
        sr.sprite = frames[(int)(t * fps) % frames.Length];
    }
}
