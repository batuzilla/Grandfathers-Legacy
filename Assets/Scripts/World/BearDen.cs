using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Final 3: Ormandaki ayı yuvası.
// Oyuncu yaklaşınca içinden ayılar çıkar. Yuvaya ok atarak onu çökertirsin; çöken yuva
// kayalarla kapanır, ayıları dağılır ve bir daha açılmaz (GameState'e kaydedilir).
// Üç yuva da kapanınca kaleye dönüş ve final sahnesi başlar.
[RequireComponent(typeof(Health))]
public class BearDen : MonoBehaviour
{
    public const int TotalDens = 3;
    public static readonly List<BearDen> All = new List<BearDen>();

    public string id = "west";
    public string displayName = "Batı yuvası";
    public Sprite openSprite;
    public Sprite closedSprite;
    public Sprite eyesSprite;
    public Enemy bearPrefab;

    [Header("Ayılar")]
    public float activeRange = 14f;      // oyuncu bu kadar yakınsa yuva uyanır
    public int maxAlive = 2;
    public float spawnEvery = 7f;
    public int enragedMaxAlive = 4;       // can yarının altına inince
    public float enragedSpawnEvery = 4.5f;
    public float bearDetectRange = 8f;

    [Header("Büyü kalkanı")]
    public bool shielded;                 // içindeki dünya temizlenene kadar hasar almaz
    public Color shieldColor = new Color(0.45f, 0.75f, 1f, 0.35f);

    [Header("Ödül")]
    public int reward = 30;

    public bool Closed { get; private set; }

    Health health;
    SpriteRenderer sr;
    SpriteRenderer eyes;
    Collider2D col;
    readonly List<Enemy> bears = new List<Enemy>();
    float nextSpawn;
    bool awake;
    float flash;
    Vector3 basePos;
    SpriteRenderer shield;
    float nextShieldNotice;

    public bool ShieldUp { get { return shielded && !GameState.ClearedWorlds.Contains(id); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { All.Clear(); }

    public static int ClosedCount { get { return GameState.ClosedDens.Count; } }

    void Awake()
    {
        All.Add(this);
        health = GetComponent<Health>();
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        basePos = transform.position;

        if (eyesSprite != null)
        {
            var go = new GameObject("Eyes");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.03f, 0.55f, 0f);
            eyes = go.AddComponent<SpriteRenderer>();
            eyes.sprite = eyesSprite;
            eyes.sortingOrder = sr.sortingOrder + 1;
            eyes.sharedMaterial = Mats.Unlit;   // karanlıkta parlasın
            eyes.enabled = false;
        }

        if (ShieldUp) BuildShield();
    }

    void BuildShield()
    {
        int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = d > 1f ? 0f : Mathf.Lerp(0.15f, 1f, Mathf.InverseLerp(0.75f, 0.98f, d));
                if (d > 0.93f && d <= 1f) a = 1f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        var go = new GameObject("Shield");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        go.transform.localScale = new Vector3(2.6f, 2.1f, 1f);
        shield = go.AddComponent<SpriteRenderer>();
        shield.sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / 2f);
        shield.sharedMaterial = Mats.Unlit;
        shield.sortingOrder = sr.sortingOrder + 2;
        shield.color = shieldColor;
    }

    void OnDestroy() { All.Remove(this); }

    void Start()
    {
        if (GameState.ClosedDens.Contains(id))
        {
            SetClosedLook();
            return;
        }
        float last = health.Current;
        health.OnChanged += (c, m) => { if (c < last) OnHit(last - c); last = c; };
        health.OnDied += Collapse;
    }

    void Update()
    {
        if (flash > 0f)
        {
            flash -= Time.deltaTime;
            float k = Mathf.Clamp01(flash / 0.15f);
            sr.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.5f), k);
            transform.position = basePos + (Vector3)(Random.insideUnitCircle * 0.05f * k);
            if (flash <= 0f) { sr.color = Color.white; transform.position = basePos; }
        }

        if (shield != null)
        {
            if (!ShieldUp) { GameFx.Explosion(shield.transform.position, 2.4f); Destroy(shield.gameObject); shield = null; }
            else { var c = shieldColor; c.a *= 0.75f + 0.25f * Mathf.Sin(Time.time * 2.5f); shield.color = c; }
        }

        if (Closed) return;

        // Mağaranın içinde ara sıra parlayan gözler
        if (eyes != null)
        {
            float blink = Mathf.Repeat(Time.time + id.Length * 1.7f, 5f);
            eyes.enabled = blink > 0.6f && blink < 3.4f && !(blink > 2f && blink < 2.15f);
        }

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;
        bool near = Vector2.Distance(player.transform.position, transform.position) < activeRange;
        bears.RemoveAll(b => b == null || b.IsDead);

        if (near && !awake)
        {
            awake = true;
            Notice.Show(ShieldUp ? displayName + " büyülü bir kalkanla korunuyor. Mağaranın ağzından içeri girebilirsin." : displayName + "! Yuvaya ok atarak onu çökert.", 3.5f);
            Spawn();
            nextSpawn = Time.time + spawnEvery;
        }
        if (!near) { awake = false; return; }

        bool enraged = health.Current < health.maxHealth * 0.5f;
        int cap = enraged ? enragedMaxAlive : maxAlive;
        if (bears.Count < cap && Time.time >= nextSpawn)
        {
            Spawn();
            nextSpawn = Time.time + (enraged ? enragedSpawnEvery : spawnEvery);
        }
    }

    void Spawn()
    {
        if (bearPrefab == null) return;
        Vector2 mouth = (Vector2)transform.position + new Vector2(Random.Range(-0.6f, 0.6f), -0.45f);
        var e = Instantiate(bearPrefab, mouth, Quaternion.identity);
        e.castleTarget = null;
        e.wanderRadius = 4f;
        e.detectRange = bearDetectRange;
        e.Knockback(Vector2.down * 3f, 0.25f);   // mağaradan dışarı fırlar
        bears.Add(e);
        GameFx.Smoke(mouth, 0.7f);

        var hp = e.GetComponent<Health>();
        float last = hp.Current;
        hp.OnChanged += (c, m) => { if (c < last) GameAudio.EnemyHit(); last = c; };
        hp.OnDied += () => GameAudio.EnemyDie();
    }

    // Ok çarptı
    public void Hit(float damage, Vector2 point)
    {
        if (Closed) return;
        if (ShieldUp)
        {
            GameFx.HitSpark(point, 0.6f);
            if (shield != null) shield.color = new Color(1f, 1f, 1f, 0.8f);
            if (Time.time > nextShieldNotice)
            {
                nextShieldNotice = Time.time + 4f;
                Notice.Show("Oklar büyü kalkanından sekiyor! Yuvanın içine gir, kalkanın kaynağını yok et.", 3.5f);
            }
            return;
        }
        GameFx.HitSpark(point, 0.5f);
        health.TakeDamage(damage);
    }

    void OnHit(float amount)
    {
        flash = 0.15f;
        GameAudio.EnemyHit();
        GameFx.DamageNumber((Vector2)transform.position + Vector2.up * 1.6f, amount, new Color(1f, 0.85f, 0.5f));
        // Uyandırılmamışsa hemen tepki versin
        if (!awake) nextSpawn = 0f;
    }

    void Collapse()
    {
        if (Closed) return;
        StartCoroutine(CollapseRoutine());
    }

    IEnumerator CollapseRoutine()
    {
        Closed = true;
        GameState.ClosedDens.Add(id);

        // Çökme: titreme + toz + patlama
        for (int i = 0; i < 8; i++)
        {
            transform.position = basePos + (Vector3)(Random.insideUnitCircle * 0.12f);
            GameFx.Smoke((Vector2)basePos + Random.insideUnitCircle * 1.4f + Vector2.up * 0.8f, 1f);
            GameFx.Shake(0.15f);
            yield return new WaitForSeconds(0.07f);
        }
        transform.position = basePos;
        GameFx.Explosion((Vector2)basePos + Vector2.up * 0.6f, 2.2f);
        GameFx.Shake(0.45f);
        GameAudio.EnemyDie();
        SetClosedLook();

        // Yuvanın ayıları dağılıp kaçar
        foreach (var b in bears)
            if (b != null && !b.IsDead)
            {
                GameFx.Smoke(b.transform.position, 0.8f);
                Destroy(b.gameObject);
            }
        bears.Clear();

        Coin.Add(reward);
        FloatingText.Spawn((Vector2)basePos + Vector2.up * 2.2f, "+" + reward + " altın", new Color(1f, 0.85f, 0.3f), 60);

        int n = ClosedCount;
        if (n >= TotalDens)
        {
            foreach (var e in Enemy.All.ToArray())
                if (e != null && !e.IsDead) { GameFx.Smoke(e.transform.position, 0.8f); Destroy(e.gameObject); }
        }
        if (n >= TotalDens)
            Notice.Show("Son yuva da çöktü! Ormanda ayı kalmadı. Kaleye dön, dede seni bekliyor.", 6f);
        else
            Notice.Show(displayName + " kapandı!  (" + n + "/" + TotalDens + ")", 4f);
    }

    void SetClosedLook()
    {
        Closed = true;
        if (closedSprite != null) sr.sprite = closedSprite;
        sr.color = Color.white;
        if (eyes != null) eyes.enabled = false;
        var bar = transform.Find("HealthBar");
        if (bar != null) bar.gameObject.SetActive(false);
        var hb = GetComponent<HealthBar>();
        if (hb != null) hb.enabled = false;
    }
}
