using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class Arrow : MonoBehaviour
{
    public float speed = 12f;
    public float damage = 20f;
    public float lifetime = 3f;
    public float spriteAngleOffset = 0f;
    public float knockback = 4f;

    Rigidbody2D rb;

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
        if (other.isTrigger) return;
        var enemy = other.GetComponent<Enemy>();
        if (enemy == null)
        {
            // Av hayvanı
            var deer = other.GetComponent<Deer>();
            if (deer != null)
            {
                var dh = other.GetComponent<Health>();
                if (dh != null && !dh.IsDead) dh.TakeDamage(damage);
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

        var health = other.GetComponent<Health>();
        if (health != null) health.TakeDamage(damage);

        // Vuruş efekti: çarpma noktasında kıvılcım + düşmanı okun yönünde it
        Vector2 dir = rb != null ? rb.linearVelocity.normalized : (Vector2)transform.right;
        GameFx.HitSpark(other.ClosestPoint(transform.position));
        enemy.Knockback(dir * knockback);

        Destroy(gameObject);
    }
}
