using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Coin : MonoBehaviour
{
    public static int Total { get; private set; }
    public static event Action<int> OnTotalChanged;

    public int value = 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        Total = 0;
        OnTotalChanged = null;
    }

    // Altın artık sahne değişince sıfırlanmıyor (kale <-> açık dünya); sadece yeni oyunda sıfırlanır.
    public static void ResetTotal()
    {
        Total = 0;
        OnTotalChanged?.Invoke(Total);
    }

    public static float GoldMul = 1f;

    public static void Add(int amount)
    {
        Total += amount;
        OnTotalChanged?.Invoke(Total);
    }

    public static bool Spend(int amount)
    {
        if (amount <= 0) return true;
        if (Total < amount) return false;
        Total -= amount;
        OnTotalChanged?.Invoke(Total);
        return true;
    }

    // ---------- Görsel davranış: zıplayarak düşme, havada süzülme, oyuncuya çekilme ----------

    [Header("Görsel")]
    public float hopTime = 0.35f;
    public float hopHeight = 0.6f;
    public float bobAmount = 0.06f;
    public float magnetRange = 2.2f;
    public float magnetSpeed = 10f;

    Vector2 from;
    Vector2 land;
    float born;
    float phase;
    bool magnetized;
    bool collected;
    Vector3 baseScale;
    Transform player;

    void Awake()
    {
        from = land = transform.position;
        born = Time.time;
        phase = UnityEngine.Random.value * 10f;
        baseScale = transform.localScale;
    }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    // CoinDrop çağırır: altın düşmanın üstünden çıkıp bu noktaya sekerek düşer.
    public void LandAt(Vector2 point)
    {
        from = transform.position;
        land = point;
        born = Time.time;
    }

    void Update()
    {
        float age = Time.time - born;

        if (age < hopTime)
        {
            float k = age / hopTime;
            Vector2 p = Vector2.Lerp(from, land, k);
            p.y += Mathf.Sin(k * Mathf.PI) * hopHeight;
            transform.position = p;
            transform.localScale = baseScale * Mathf.Lerp(0.4f, 1f, k);
            return;
        }
        transform.localScale = baseScale;

        if (player != null && age > hopTime + 0.15f)
        {
            float d = Vector2.Distance(transform.position, player.position);
            if (magnetized || d < magnetRange)
            {
                magnetized = true;   // bir kere çekilmeye başlayınca bırakmaz
                float speed = magnetSpeed * Mathf.Lerp(1.6f, 0.6f, Mathf.Clamp01(d / magnetRange));
                transform.position = Vector2.MoveTowards(transform.position, player.position, speed * Time.deltaTime);
                return;
            }
        }

        transform.position = land + Vector2.up * Mathf.Sin((Time.time + phase) * 4f) * bobAmount;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;
        collected = true;
        Total += Mathf.Max(1, Mathf.RoundToInt(value * Difficulty.Loot * GoldMul));   // zorluk + Ödül Avcısı
        OnTotalChanged?.Invoke(Total);
        GameFx.HitSpark(transform.position, 0.3f);
        Destroy(gameObject);
    }
}
