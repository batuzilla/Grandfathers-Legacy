using UnityEngine;

// Hasar alındığında görsel geri bildirim: kırmızı flaş, ezilme (squash), hasar sayısı, sarsıntı.
// Ölünce: küçülüp solma + duman (boss için patlama).
[RequireComponent(typeof(Health))]
public class HitFeedback : MonoBehaviour
{
    [Header("Vuruş")]
    public Color flashColor = new Color(1f, 0.3f, 0.3f);
    public float flashTime = 0.12f;
    public float squash = 0.25f;           // 0 = ezilme yok (boss ve oyuncuda kapalı)
    public float hitShake = 0f;
    public bool showDamage = true;
    public Color damageColor = Color.white;

    [Header("Ölüm")]
    public bool deathAnimation = true;     // oyuncuda kapalı (onu GameOver ekranı yönetir)
    public float deathTime = 0.3f;
    public float deathShake = 0.1f;
    public bool explodeOnDeath = false;    // boss: büyük patlama
    public float fxScale = 1f;

    Health health;
    SpriteRenderer sr;
    float last;
    float flashUntil;
    float squashUntil;
    float dyingSince = -1f;
    Vector3 baseScale;

    void Awake()
    {
        health = GetComponent<Health>();
        sr = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    void OnEnable()
    {
        health.OnChanged += OnChanged;
        health.OnDied += OnDied;
    }

    void OnDisable()
    {
        health.OnChanged -= OnChanged;
        health.OnDied -= OnDied;
    }

    void Start()
    {
        last = health.Current;
    }

    void OnChanged(float current, float max)
    {
        float dmg = last - current;
        last = current;
        if (dmg <= 0f) return;   // iyileşme: efekt yok

        flashUntil = Time.time + flashTime;
        squashUntil = Time.time + 0.12f;
        if (showDamage) GameFx.DamageNumber(transform.position, dmg, damageColor);
        if (hitShake > 0f) GameFx.Shake(hitShake);
    }

    void OnDied()
    {
        if (!deathAnimation) return;
        dyingSince = Time.time;

        var bar = transform.Find("HealthBar");
        if (bar != null) bar.gameObject.SetActive(false);
        var shadow = transform.Find("Shadow");
        if (shadow != null) shadow.gameObject.SetActive(false);

        if (explodeOnDeath) GameFx.Explosion(transform.position, 2.5f * fxScale);
        else GameFx.Smoke(transform.position, 0.9f * fxScale);
        if (deathShake > 0f) GameFx.Shake(deathShake);
    }

    // LateUpdate: animasyon scriptleri sprite'ı değiştirdikten sonra rengi/ölçeği biz ayarlayalım.
    void LateUpdate()
    {
        if (sr == null) return;

        if (dyingSince >= 0f)
        {
            float k = Mathf.Clamp01((Time.time - dyingSince) / deathTime);
            sr.color = new Color(1f, 1f, 1f, 1f - k);
            float s = Mathf.Lerp(1f, 0.4f, k);
            transform.localScale = new Vector3(baseScale.x * (1f + 0.3f * k), baseScale.y * s, baseScale.z);
            return;
        }

        sr.color = Time.time < flashUntil ? flashColor : Color.white;

        if (squash > 0f)
        {
            float k = Time.time < squashUntil ? squash : 0f;
            transform.localScale = new Vector3(baseScale.x * (1f + k), baseScale.y * (1f - k), baseScale.z);
        }
    }
}
