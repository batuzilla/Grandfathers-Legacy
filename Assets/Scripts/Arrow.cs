using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Arrow : MonoBehaviour
{
    public float speed = 12f;
    public float damage = 20f;
    public float lifetime = 3f;
    public float spriteAngleOffset = 0f;
    public float knockback = 4f;

    // Oyuncunun okları için (askerlerin oklarında false kalır)
    [HideInInspector] public bool fromPlayer;
    [HideInInspector] public int pierce;                                     // Delici Ok
    public System.Action<Enemy, Vector2, float> onHit;                      // Patlayan Ok vb.

    Rigidbody2D rb;
    readonly System.Collections.Generic.HashSet<Collider2D> hitSet = new System.Collections.Generic.HashSet<Collider2D>();

    public void Launch(Vector2 direction)
    {
        rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = direction * speed;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle + spriteAngleOffset);
        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger || hitSet.Contains(other)) return;
        var enemy = other.GetComponent<Enemy>();
        if (enemy == null)
        {
            // Av hayvanı
            var deer = other.GetComponent<Deer>();
            if (deer != null)
            {
                var dh = other.GetComponent<Health>();
                if (dh != null && !dh.IsDead) dh.TakeDamage(fromPlayer ? PlayerDamage.Roll(dh, damage, transform.position) : damage);
                GameFx.HitSpark(other.ClosestPoint(transform.position));
                Destroy(gameObject);
                return;
            }
            // Ayı yuvasına saplanan ok yuvaya hasar verir
            var den = other.GetComponent<BearDen>();
            if (den != null && !den.Closed)
            {
                den.Hit(damage, other.ClosestPoint(transform.position));
                Destroy(gameObject);
            }
            return;
        }
        if (enemy.IsDead) return;
        hitSet.Add(other);

        var health = other.GetComponent<Health>();
        Vector2 point = other.ClosestPoint(transform.position);
        float dmg = fromPlayer ? PlayerDamage.Roll(health, damage, point) : damage;
        if (health != null) health.TakeDamage(dmg);

        // Vuruş efekti: çarpma noktasında kıvılcım + düşmanı okun yönünde it
        Vector2 dir = rb != null ? rb.linearVelocity.normalized : (Vector2)transform.right;
        GameFx.HitSpark(point);
        enemy.Knockback(dir * knockback);

        if (fromPlayer) PlayerDamage.OnHit?.Invoke(enemy, point, dmg);
        onHit?.Invoke(enemy, point, dmg);

        if (pierce > 0) { pierce--; return; }
        Destroy(gameObject);
    }
}
