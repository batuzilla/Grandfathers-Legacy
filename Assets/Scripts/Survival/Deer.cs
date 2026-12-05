using System.Collections.Generic;
using UnityEngine;

// Geyik: sürüyle otlar, oyuncu yaklaşınca kaçar. Okla avlanır, ölünce deri bırakır.
[RequireComponent(typeof(Health))]
public class Deer : MonoBehaviour
{
    public static readonly List<Deer> All = new List<Deer>();

    public float walkSpeed = 1.1f;
    public float runSpeed = 4.6f;
    public float fearRange = 5.5f;
    public int hides = 3;

    public Vector2 home;
    public float homeRadius = 6f;

    Rigidbody2D rb;
    SpriteRenderer sr;
    Health health;
    Transform player;
    Sprite[] side = new Sprite[2], front = new Sprite[2];

    Vector2 goal;
    float stateTimer, animT, panicUntil;
    bool moving;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { All.Clear(); }

    static Texture2D sideTex, frontTex;

    public static Deer Spawn(Vector2 pos, Vector2 home, float homeRadius)
    {
        var go = new GameObject("Deer");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 2;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var col = go.AddComponent<CapsuleCollider2D>();
        col.direction = CapsuleDirection2D.Horizontal;
        col.size = new Vector2(1f, 0.55f);
        col.offset = new Vector2(0f, 0.3f);
        var h = go.AddComponent<Health>();
        h.maxHealth = 35f;
        h.Revive(35f);   // Awake'teki varsayılan canı geyiğin canıyla değiştir
        var bar = go.AddComponent<HealthBar>();
        bar.offset = new Vector2(0f, 1.35f);
        bar.width = 0.9f;
        bar.hideWhenFull = true;
        go.AddComponent<DropShadow>();
        var d = go.AddComponent<Deer>();
        d.home = home;
        d.homeRadius = homeRadius;
        return d;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        health = GetComponent<Health>();
        if (sideTex == null) sideTex = Resources.Load<Texture2D>("Animals/DeerSide");
        if (frontTex == null) frontTex = Resources.Load<Texture2D>("Animals/DeerFront");
        if (sideTex != null)
            for (int i = 0; i < 2; i++)
                side[i] = Sprite.Create(sideTex, new Rect(i * 23, 0, 23, sideTex.height), new Vector2(0.5f, 0.08f), 16f);
        if (frontTex != null)
            for (int i = 0; i < 2; i++)
                front[i] = Sprite.Create(frontTex, new Rect(i * 16, 0, 16, frontTex.height), new Vector2(0.5f, 0.08f), 16f);
        sr.sprite = side[0];
    }

    void OnEnable() { All.Add(this); health.OnDied += Die; }
    void OnDisable() { All.Remove(this); health.OnDied -= Die; }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        float last = health.Current;
        health.OnChanged += (c, m) =>
        {
            if (c < last)
            {
                panicUntil = Time.time + 4f;     // vurulan geyik ve sürüsü kaçar
                foreach (var other in All)
                    if (other != this && Vector2.Distance(other.transform.position, transform.position) < 7f) other.panicUntil = Time.time + 3f;
                GameAudio.EnemyHit();
                StartCoroutine(Flash());
            }
            last = c;
        };
        NewGoal();
    }

    System.Collections.IEnumerator Flash()
    {
        sr.color = new Color(1f, 0.5f, 0.5f);
        yield return new WaitForSeconds(0.1f);
        sr.color = Color.white;
    }

    void NewGoal()
    {
        moving = Random.value < 0.55f;
        goal = home + Random.insideUnitCircle * homeRadius;
        stateTimer = moving ? Random.Range(2f, 4f) : Random.Range(1.5f, 4f);
    }

    void FixedUpdate()
    {
        if (health.IsDead) { rb.linearVelocity = Vector2.zero; return; }

        Vector2 pos = rb.position;
        Vector2 vel = Vector2.zero;
        bool afraid = false;

        if (player != null)
        {
            Vector2 away = pos - (Vector2)player.position;
            if (away.magnitude < fearRange || Time.time < panicUntil)
            {
                afraid = true;
                // kaçarken hafif zikzak
                Vector2 dir = away.normalized;
                dir = (Vector2)(Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 3f + GetInstanceID()) * 25f) * dir);
                vel = dir * runSpeed;
            }
        }

        if (!afraid)
        {
            stateTimer -= Time.fixedDeltaTime;
            if (stateTimer <= 0f) NewGoal();
            if (moving)
            {
                Vector2 to = goal - pos;
                if (to.magnitude < 0.3f) { moving = false; stateTimer = Random.Range(1.5f, 3f); }
                else vel = to.normalized * walkSpeed;
            }
        }

        rb.linearVelocity = vel;

        // Animasyon: yan görünüş (sola giderken aynala), dikeyde ön görünüş
        float speed = vel.magnitude;
        animT += Time.fixedDeltaTime * (speed > 0.1f ? (afraid ? 12f : 6f) : 0f);
        int f = ((int)animT) % 2;
        if (speed > 0.1f && Mathf.Abs(vel.x) < Mathf.Abs(vel.y) * 0.6f) { sr.sprite = front[f]; sr.flipX = false; }
        else
        {
            sr.sprite = side[speed > 0.1f ? f : 0];
            if (Mathf.Abs(vel.x) > 0.05f) sr.flipX = vel.x < 0f;   // sprite sağa bakıyor
        }
    }

    void Die()
    {
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        int got = hides * SkillBuffs.HideMul;
        Bag.Add("hide", got);
        Vector2 c = (Vector2)transform.position + Vector2.up * 0.6f;
        FloatingText.Spawn(c + Vector2.up * 0.5f, "+" + got + " " + ItemDB.Name("hide"), new Color(1f, 0.9f, 0.6f), 60);
        GameFx.Smoke(c, 0.8f);
        GameAudio.EnemyDie();
        Destroy(gameObject, 0.15f);
    }
}

// Geyik sürüleri: belirli otlaklarda sürü tutar, avlananların yerine bir süre sonra yenisi gelir.
public class DeerHerds : MonoBehaviour
{
    [System.Serializable]
    public class Herd
    {
        public Vector2 center;
        public float radius = 6f;
        public int size = 3;
        [HideInInspector] public List<Deer> alive = new List<Deer>();
        [HideInInspector] public float nextSpawn;
    }

    public Herd[] herds;
    public float respawnDelay = 60f;

    void Start()
    {
        foreach (var h in herds)
            for (int i = 0; i < h.size; i++) h.alive.Add(Deer.Spawn(h.center + Random.insideUnitCircle * h.radius * 0.6f, h.center, h.radius));
    }

    void Update()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        foreach (var h in herds)
        {
            h.alive.RemoveAll(d => d == null);
            if (h.alive.Count >= h.size) { h.nextSpawn = Time.time + respawnDelay; continue; }
            // oyuncunun gözü önünde doğmasın
            if (Time.time < h.nextSpawn || (player != null && Vector2.Distance(player.transform.position, h.center) < 14f)) continue;
            h.alive.Add(Deer.Spawn(h.center + Random.insideUnitCircle * h.radius * 0.6f, h.center, h.radius));
            h.nextSpawn = Time.time + respawnDelay;
        }
    }
}
