using System.Collections.Generic;
using UnityEngine;

public enum SoldierRole { Archer, Guard }

// Kiralık asker. Okçu: kendi noktasına yürür, menzildeki ayılara ok atar.
// Muhafız: kendi noktasını korur, yaklaşan ayıya koşup kılıçla vurur, uzaklaşınca noktasına döner.
[RequireComponent(typeof(Health))]
[RequireComponent(typeof(Rigidbody2D))]
public class Soldier : MonoBehaviour
{
    // Ayılar hedef seçerken bu listeye bakar.
    public static readonly List<Soldier> All = new List<Soldier>();

    public SoldierRole role = SoldierRole.Archer;
    public float moveSpeed = 2.6f;

    [Header("Okçu")]
    public Arrow arrowPrefab;
    public float range = 7f;
    public float fireInterval = 1.3f;
    public float arrowDamage = 15f;

    [Header("Muhafız")]
    public float meleeRange = 0.95f;
    public float meleeDamage = 12f;
    public float meleeInterval = 0.8f;
    public float chaseRange = 5f;     // bu mesafedeki ayıyı fark eder
    public float leash = 7f;          // noktasından bu kadar uzaklaşınca geri döner

    public Vector2 Post { get; private set; }
    public bool IsAlive { get { return health != null && !health.IsDead; } }

    Health health;
    Rigidbody2D rb;
    DirectionalSheetAnimator anim;
    float nextAction;
    float nextRepath;
    Vector2 pathGoal;
    List<Vector2> path;
    int pathIndex;
    float stuckTime;
    Vector2 lastPos;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { All.Clear(); }

    void Awake()
    {
        health = GetComponent<Health>();
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<DirectionalSheetAnimator>();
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

    public void SetPost(Vector2 post)
    {
        Post = post;
        nextRepath = 0f;
    }

    void FixedUpdate()
    {
        if (health.IsDead) return;

        if (role == SoldierRole.Archer) ArcherTick();
        else GuardTick();
    }

    // ---------------- Okçu ----------------

    void ArcherTick()
    {
        if (Vector2.Distance(rb.position, Post) > 0.15f)
        {
            MoveTo(Post);
            return;
        }
        rb.linearVelocity = Vector2.zero;

        Enemy target = NearestEnemy(rb.position, range);
        if (target == null || Time.time < nextAction) return;

        nextAction = Time.time + fireInterval;
        Vector2 dir = ((Vector2)target.transform.position - rb.position).normalized;
        var arrow = Instantiate(arrowPrefab, rb.position + dir * 0.45f, Quaternion.identity);
        arrow.damage = arrowDamage;
        arrow.Launch(dir);
        if (anim != null) anim.PlayAttack(dir, 0.35f);
        GameAudio.Shoot();
    }

    // ---------------- Muhafız ----------------

    void GuardTick()
    {
        Enemy target = NearestEnemy(rb.position, chaseRange);
        if (target != null && Vector2.Distance(target.transform.position, Post) > leash) target = null;

        if (target == null)
        {
            if (Vector2.Distance(rb.position, Post) > 0.2f) MoveTo(Post);
            else rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 to = (Vector2)target.transform.position - rb.position;
        if (to.magnitude > meleeRange)
        {
            MoveTo(target.transform.position);
            return;
        }

        rb.linearVelocity = Vector2.zero;
        if (Time.time < nextAction) return;
        nextAction = Time.time + meleeInterval;

        var h = target.GetComponent<Health>();
        if (h != null) h.TakeDamage(meleeDamage);
        target.Knockback(to.normalized * 2.5f);
        GameFx.HitSpark((Vector2)target.transform.position, 0.4f);
        if (anim != null) anim.PlayAttack(to, 0.3f);
    }

    // ---------------- Ortak ----------------

    // Duvarları engel sayan yol bulma ile hedefe yürür.
    void MoveTo(Vector2 goal)
    {
        if (Time.time >= nextRepath || Vector2.Distance(goal, pathGoal) > 1f)
        {
            nextRepath = Time.time + 0.6f;
            pathGoal = goal;
            path = Pathfinder.Instance != null ? Pathfinder.Instance.FindPath(rb.position, goal, true) : null;
            pathIndex = (path != null && path.Count > 1) ? 1 : 0;
        }

        Vector2 dir;
        if (path == null || pathIndex >= path.Count) dir = (goal - rb.position).normalized;
        else
        {
            Vector2 toPoint = path[pathIndex] - rb.position;
            while (toPoint.magnitude < 0.2f && pathIndex < path.Count - 1)
            {
                pathIndex++;
                toPoint = path[pathIndex] - rb.position;
            }
            dir = toPoint.normalized;
        }
        rb.linearVelocity = dir * moveSpeed;

        // Duvara takılıp ilerleyemiyorsa (2 sn) duman içinde nöbet noktasına geçer
        if ((rb.position - lastPos).sqrMagnitude < 0.0004f) stuckTime += Time.fixedDeltaTime;
        else stuckTime = 0f;
        lastPos = rb.position;
        if (stuckTime > 2f)
        {
            stuckTime = 0f;
            GameFx.Smoke(rb.position, 0.6f);
            rb.position = Post;
            transform.position = Post;
            GameFx.Smoke(Post, 0.6f);
        }
    }

    static Enemy NearestEnemy(Vector2 from, float maxDist)
    {
        Enemy best = null;
        float bestD = maxDist;
        foreach (var e in Enemy.All)
        {
            if (e == null || e.IsDead) continue;
            float d = Vector2.Distance(from, e.transform.position);
            if (d <= bestD) { bestD = d; best = e; }
        }
        return best;
    }

    void Die()
    {
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;
        foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        if (SoldierManager.Instance != null) SoldierManager.Instance.OnSoldierDied(this);
        Destroy(gameObject, 0.4f);
    }
}
