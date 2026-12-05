using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Health))]
[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour
{
    // Askerler hedef ararken bu listeye bakar.
    public static readonly List<Enemy> All = new List<Enemy>();
    public bool IsDead { get { return health == null || health.IsDead; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetAll() { All.Clear(); }

    public float moveSpeed = 2f;
    public float detectRange = 5f;
    public static Enemy LastAttacker;   // şu an vuran düşman (Diken Zırh vb. için)
    public float attackRange = 0.8f;
    public float attackDamage = 10f;
    public float attackCooldown = 1f;
    public float wallReach = 0.6f;
    public float repathInterval = 0.5f;
    public float separationRadius = 0.9f;
    public float separationStrength = 1.5f;
    public float slotSpread = 2.5f;

    public Transform castleTarget;

    [Header("Geri tepme")]
    [Range(0f, 1f)] public float knockbackResist = 0f;   // boss: 0.8
    public float strikeShake = 0f;                        // boss vurunca ekran sarsıntısı

    float knockUntil;
    Vector2 knockVelocity;

    [Header("Açık dünya: hedef yokken dolaş")]
    public float wanderRadius = 0f;      // 0 = dolaşma yok (kale ayıları)
    public float wanderSpeedFactor = 0.4f;
    Vector2 home;
    Vector2 wanderPoint;
    float nextWanderTime;

    Transform player;
    Health health;
    Rigidbody2D rb;
    SpriteRenderer sr;
    DirectionalSheetAnimator anim;
    float nextAttackTime;
    float nextRepathTime;
    List<Vector2> path;
    int pathIndex;
    Vector2 slotOffset;
    Vector2 lastCheckPos;
    float nextStuckCheck;
    float unstuckUntil;
    Vector2 unstuckDir;
    float lastWallHitTime = -10f;
    Health playerHealth;

    // Tüm düşmanların paylaştığı sabit diziler: her fizik adımında yeni dizi (çöp) üretmemek için.
    static readonly Collider2D[] overlapBuffer = new Collider2D[32];
    static readonly RaycastHit2D[] castBuffer = new RaycastHit2D[16];
    static ContactFilter2D noFilter = new ContactFilter2D { useTriggers = true };

    void Awake()
    {
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<DirectionalSheetAnimator>();
    }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { player = p.transform; playerHealth = p.GetComponent<Health>(); }
        nextRepathTime = Time.time + Random.Range(0f, repathInterval);
        slotOffset = Random.insideUnitCircle * slotSpread;
        lastCheckPos = rb.position;
        home = rb.position;
        wanderPoint = home;
    }

    void OnEnable()
    {
        All.Add(this);
        health.OnDied += Die;
    }

    void OnDisable()
    {
        All.Remove(this);
        health.OnDied -= Die;
    }

    void FixedUpdate()
    {
        if (health.IsDead) return;

        // Okla vurulunca kısa süre geriye savrul
        if (Time.time < knockUntil)
        {
            rb.linearVelocity = knockVelocity;
            return;
        }

        Transform target = ChooseTarget();
        if (target == null)
        {
            Wander();
            return;
        }

        Vector2 toTarget = (Vector2)target.position - rb.position;

        if (toTarget.magnitude <= attackRange)
        {
            rb.linearVelocity = Vector2.zero;
            TryAttack(target);
            return;
        }

        if (Time.time >= nextRepathTime)
        {
            nextRepathTime = Time.time + repathInterval;
            Vector2 goal = target.position;
            if (target == castleTarget && toTarget.magnitude > 4f) goal += slotOffset;
            RecalculatePath(goal);
        }

        Vector2 pathDir = NextDirection(toTarget);

        if (TryHitWall(pathDir))
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 dir = (pathDir + Separation() * separationStrength).normalized;

        CheckStuck();
        if (Time.time < unstuckUntil) dir = unstuckDir;

        rb.linearVelocity = dir * moveSpeed;
        if (sr != null && Mathf.Abs(dir.x) > 0.01f) sr.flipX = dir.x < 0;
    }

    // Hedef yokken yuvasının çevresinde yavaşça dolaşır, ara ara durur.
    void Wander()
    {
        if (wanderRadius <= 0f) { rb.linearVelocity = Vector2.zero; return; }

        if (Time.time >= nextWanderTime || Vector2.Distance(rb.position, wanderPoint) < 0.3f)
        {
            nextWanderTime = Time.time + Random.Range(2.5f, 5f);
            wanderPoint = Random.value < 0.35f ? rb.position : home + Random.insideUnitCircle * wanderRadius;
        }

        Vector2 to = wanderPoint - rb.position;
        if (to.magnitude < 0.3f) { rb.linearVelocity = Vector2.zero; return; }
        Vector2 dir = (to.normalized + Separation() * separationStrength).normalized;
        rb.linearVelocity = dir * moveSpeed * wanderSpeedFactor;
    }

    bool TryHitWall(Vector2 dir)
    {
        int n = Physics2D.CircleCast(rb.position, 0.2f, dir, noFilter, castBuffer, wallReach);
        SortByDistance(castBuffer, n);
        for (int i = 0; i < n; i++)
        {
            var col = castBuffer[i].collider;
            if (col.gameObject == gameObject || col.isTrigger) continue;
            if (col.GetComponent<Enemy>() != null) continue;

            var wall = col.GetComponent<WallSegment>();
            if (wall == null) return false;
            if (wall.IsBroken) continue;

            lastWallHitTime = Time.time;
            if (Time.time >= nextAttackTime)
            {
                wall.Hit(attackDamage);
                Strike(dir);
                nextAttackTime = Time.time + attackCooldown;
            }
            return true;
        }
        return false;
    }

    static void SortByDistance(RaycastHit2D[] hits, int count)
    {
        for (int i = 1; i < count; i++)
        {
            var h = hits[i];
            int j = i - 1;
            while (j >= 0 && hits[j].distance > h.distance) { hits[j + 1] = hits[j]; j--; }
            hits[j + 1] = h;
        }
    }

    void RecalculatePath(Vector2 targetPos)
    {
        if (Pathfinder.Instance == null) return;
        path = Pathfinder.Instance.FindPath(rb.position, targetPos);
        pathIndex = (path != null && path.Count > 1) ? 1 : 0;
    }

    Vector2 NextDirection(Vector2 toTarget)
    {
        if (path == null || pathIndex >= path.Count) return toTarget.normalized;

        Vector2 toPoint = path[pathIndex] - rb.position;
        while (toPoint.magnitude < 0.25f && pathIndex < path.Count - 1)
        {
            pathIndex++;
            toPoint = path[pathIndex] - rb.position;
        }
        return toPoint.normalized;
    }

    void CheckStuck()
    {
        if (Time.time < nextStuckCheck) return;
        nextStuckCheck = Time.time + 0.7f;

        bool moved = Vector2.Distance(rb.position, lastCheckPos) > 0.25f;
        lastCheckPos = rb.position;

        if (Time.time - lastWallHitTime < 1.5f) return;

        if (!moved && Time.time >= unstuckUntil)
        {
            unstuckDir = Random.insideUnitCircle.normalized;
            unstuckUntil = Time.time + 0.5f;
            nextRepathTime = Time.time + 0.5f;
        }
    }

    Vector2 Separation()
    {
        Vector2 push = Vector2.zero;
        int n = Physics2D.OverlapCircle(rb.position, separationRadius, noFilter, overlapBuffer);
        for (int i = 0; i < n; i++)
        {
            var h = overlapBuffer[i];
            if (h.gameObject == gameObject) continue;
            if (h.GetComponent<Enemy>() == null) continue;
            Vector2 away = rb.position - (Vector2)h.transform.position;
            float d = Mathf.Max(away.magnitude, 0.05f);
            push += away / d * (1f - d / separationRadius);
        }
        return push;
    }

    Transform ChooseTarget()
    {
        if (player != null)
        {
            bool playerAlive = playerHealth != null && !playerHealth.IsDead;
            if (playerAlive && !SkillBuffs.Stealthed && Vector2.Distance(transform.position, player.position) <= detectRange)
                return player;
        }

        // Yakındaki askere saldır (oyuncu yakında değilse)
        Transform soldier = null;
        float best = detectRange;
        foreach (var s in Soldier.All)
        {
            if (s == null || !s.IsAlive) continue;
            float d = Vector2.Distance(transform.position, s.transform.position);
            if (d < best) { best = d; soldier = s.transform; }
        }
        if (soldier != null) return soldier;

        // Necromancer iskeletleri
        foreach (var m in Minion.All)
        {
            if (m == null || !m.IsAlive) continue;
            float d = Vector2.Distance(transform.position, m.transform.position);
            if (d < best) { best = d; soldier = m.transform; }
        }
        if (soldier != null) return soldier;

        return castleTarget;
    }

    void TryAttack(Transform target)
    {
        if (Time.time < nextAttackTime) return;
        if (EnemyStatus.IsStunned(this)) return;
        var h = target.GetComponent<Health>();
        if (h == null) return;
        LastAttacker = this;
        h.TakeDamage(attackDamage);
        LastAttacker = null;
        nextAttackTime = Time.time + attackCooldown;
        Strike((Vector2)target.position - rb.position);
    }

    public void Knockback(Vector2 velocity, float duration = 0.12f)
    {
        if (knockbackResist >= 1f || health.IsDead) return;
        knockVelocity = velocity * (1f - knockbackResist);
        knockUntil = Time.time + duration;
    }

    void Strike(Vector2 dir)
    {
        if (strikeShake > 0f) GameFx.Shake(strikeShake);
        if (anim != null) anim.PlayAttack(dir, attackCooldown);
        var boss = GetComponent<BossAnimator>();
        if (boss != null) boss.Punch();
    }

    void Die()
    {
        // Ölüm animasyonu (HitFeedback) oynarken çarpışma olmasın, sonra objeyi sil.
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        if (GetComponent<BossAnimator>() == null) Corpse.Spawn(this, sr);   // ceset bir süre yerde kalır
        Destroy(gameObject, 0.35f);
    }
}