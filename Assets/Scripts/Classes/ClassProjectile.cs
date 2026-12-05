using UnityEngine;

// Büyü topu, ruh, mermi... Oyuncunun ok dışındaki tüm mermileri.
public class ClassProjectile : MonoBehaviour
{
    Sprite[] frames;
    Sprite[] impact;
    float fps = 12f, t, damage, knockback, life;
    Vector2 dir;
    Rigidbody2D rb;
    SpriteRenderer sr;
    Color tint;
    System.Action<Enemy, Vector2> onHit;
    bool done;
    public bool fromPlayer = true;
    public int pierce;                 // kaç düşmanın içinden geçer
    readonly System.Collections.Generic.HashSet<Collider2D> hitSet = new System.Collections.Generic.HashSet<Collider2D>();

    public static ClassProjectile Spawn(Vector2 pos, Vector2 dir, ClassInfo c, Sprite[] frames, Sprite[] impact, float damage, System.Action<Enemy, Vector2> onHit)
    {
        return SpawnRaw(pos, dir, frames, impact, c.projectileTint, c.projectileSpeed, c.projectileScale, c.projectileLife, damage, c.knockback, onHit);
    }

    // Sınıf verisinden bağımsız mermi (iskelet okçu vb.)
    public static ClassProjectile SpawnRaw(Vector2 pos, Vector2 dir, Sprite[] frames, Sprite[] impact, Color tint, float speed, float scale, float life, float damage, float knockback, System.Action<Enemy, Vector2> onHit)
    {
        var go = new GameObject("PlayerProjectile");
        go.transform.position = pos;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        go.transform.localScale = Vector3.one * scale;

        var p = go.AddComponent<ClassProjectile>();
        p.frames = frames;
        p.impact = impact;
        p.damage = damage;
        p.knockback = knockback;
        p.life = life;
        p.dir = dir;
        p.tint = tint;
        p.onHit = onHit;

        p.sr = go.AddComponent<SpriteRenderer>();
        p.sr.sprite = frames != null && frames.Length > 0 ? frames[0] : null;
        p.sr.color = tint;
        p.sr.sortingOrder = 6;

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.18f / Mathf.Max(0.01f, scale);

        p.rb = go.AddComponent<Rigidbody2D>();
        p.rb.gravityScale = 0f;
        p.rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        p.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        p.rb.linearVelocity = dir * speed;
        return p;
    }

    public void SpeedUp(float k) { if (rb != null) rb.linearVelocity *= k; }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) { Destroy(gameObject); return; }
        if (frames != null && frames.Length > 1)
        {
            t += Time.deltaTime * fps;
            sr.sprite = frames[(int)t % frames.Length];
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (done || hitSet.Contains(other)) return;
        Vector2 p = other.ClosestPoint(transform.position);
        if (!Combat.Hit(other, damage, dir, p, knockback, out var enemy, fromPlayer)) return;   // okta olduğu gibi diğer şeylerin içinden geçer
        hitSet.Add(other);
        onHit?.Invoke(enemy, p);
        if (impact != null) Combat.PlayFx(impact, p, 0f, 1f, 18f, Color.white);
        if (pierce > 0 && enemy != null) { pierce--; return; }
        done = true;
        Destroy(gameObject);
    }
}

// Buz büyüsü gibi etkiler için geçici yavaşlatma.
public class EnemySlow : MonoBehaviour
{
    Enemy enemy;
    float baseSpeed, until;
    SpriteRenderer sr;
    Color baseColor;
    Color tint = new Color(0.55f, 0.8f, 1f);

    public static void Apply(Enemy e, float amount, float seconds) { Apply(e, amount, seconds, new Color(0.55f, 0.8f, 1f)); }

    public static void Apply(Enemy e, float amount, float seconds, Color tint)
    {
        if (e == null || amount <= 0f) return;
        var s = e.GetComponent<EnemySlow>();
        if (s == null)
        {
            s = e.gameObject.AddComponent<EnemySlow>();
            s.enemy = e;
            s.baseSpeed = e.moveSpeed;
            s.sr = e.GetComponentInChildren<SpriteRenderer>();
            if (s.sr != null) s.baseColor = s.sr.color;
        }
        s.tint = tint;
        e.moveSpeed = s.baseSpeed * (1f - Mathf.Clamp01(amount));
        s.until = Time.time + seconds;
    }

    void LateUpdate()
    {
        if (enemy == null) { Destroy(this); return; }
        if (sr != null) sr.color = Color.Lerp(baseColor, new Color(tint.r, tint.g, tint.b, baseColor.a), 0.55f);
        if (Time.time >= until)
        {
            enemy.moveSpeed = baseSpeed;
            if (sr != null) sr.color = baseColor;
            Destroy(this);
        }
    }
}
