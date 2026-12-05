using System.Collections.Generic;
using UnityEngine;

// Oyuncunun yanında savaşan çağrılmış yaratık (Necromancer iskeletleri, Kemik Dev).
// Düşmanlar oyuncu uzaktayken bunlara da saldırır (Enemy.ChooseTarget).
public class Minion : MonoBehaviour
{
    public static readonly List<Minion> All = new List<Minion>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetAll() { All.Clear(); }

    public bool IsAlive => health != null && !health.IsDead;
    public string tag2;   // "skeleton", "giant" (yetenek sayımı için)

    float damage, attackCooldown = 0.8f, attackRange = 0.75f, speed = 3.2f, life, aggroRange = 7f, aoeRadius;
    bool archer;
    float buffMul = 1f, buffUntil;
    float Dmg => damage * (Time.time < buffUntil ? buffMul : 1f);
    public void BuffDamage(float mul, float seconds) { buffMul = mul; buffUntil = Time.time + seconds; }

    // Oyuncu yerine bir noktayı korur (asker çadırı)
    bool hasHome; Vector2 home; float homeRadius;
    public void SetHome(Vector2 pos, float radius) { hasHome = true; home = pos; homeRadius = radius; followOffset = Vector2.zero; }
    Health health;
    SpriteRenderer sr;
    Sprite[] walk;   // [satır*4 + sütun]
    Transform player;
    Enemy target;
    float nextAttack, anim, retarget, attackPose;
    int dir;
    Vector2 followOffset;
    Sprite[] arrowFrames;

    public static Minion Spawn(Vector2 pos, Texture2D sheet, string kind, float hp, float dmg, float life, float scale = 1f, bool archer = false, float aoeRadius = 0f)
    {
        var go = new GameObject("Minion_" + kind);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
        var m = go.AddComponent<Minion>();
        m.tag2 = kind;
        m.sr = go.AddComponent<SpriteRenderer>();
        m.sr.sortingOrder = 2;
        m.health = go.AddComponent<Health>();
        m.health.SetMax(hp);
        m.health.OnDied += m.Die;
        m.damage = dmg;
        m.life = life;
        m.archer = archer;
        m.aoeRadius = aoeRadius;
        if (archer) { m.attackRange = 4.5f; m.attackCooldown = 1.1f; }
        if (aoeRadius > 0f) { m.attackRange = 1.1f; m.attackCooldown = 1.0f; m.speed = 2.6f; }
        m.walk = sheet != null ? SheetUtil.Slice(sheet, 16, 16, 16f) : null;
        m.sr.sprite = m.walk != null ? m.walk[0] : null;
        m.followOffset = Random.insideUnitCircle.normalized * Random.Range(1f, 1.8f);
        var arrow = SkillAssets.Get<Texture2D>("fx/Arrow");
        m.arrowFrames = arrow != null ? SheetUtil.Slice(arrow, arrow.width, arrow.height, 16f) : null;
        GameFx.Smoke(pos, 0.8f * scale);
        return m;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Die()
    {
        GameFx.Smoke(transform.position, 0.7f * transform.localScale.x);
        Destroy(gameObject);
    }

    void Update()
    {
        if (!IsAlive) return;
        life -= Time.deltaTime;
        if (life <= 0f) { Die(); return; }

        retarget -= Time.deltaTime;
        if (retarget <= 0f || target == null || target.IsDead) { retarget = 0.3f; target = FindTarget(); }

        Vector2 pos = transform.position;
        Vector2 goal;
        float stopDist;
        if (target != null)
        {
            goal = target.transform.position;
            stopDist = attackRange;
        }
        else
        {
            goal = hasHome ? home : (player != null ? (Vector2)player.position + followOffset : pos);
            stopDist = 0.25f;
        }

        Vector2 to = goal - pos;
        float d = to.magnitude;
        bool moving = d > stopDist;
        if (moving)
        {
            float sp = speed * (target == null && d > 5f ? 1.8f : 1f);   // geride kalırsa koşar
            transform.position = pos + to / d * Mathf.Min(d - stopDist, sp * Time.deltaTime);
            dir = Mathf.Abs(to.x) > Mathf.Abs(to.y) ? (to.x < 0f ? 2 : 3) : (to.y > 0f ? 1 : 0);
        }
        else if (target != null && Time.time >= nextAttack)
        {
            Attack(to);
        }

        // Animasyon
        if (walk == null) return;
        attackPose -= Time.deltaTime;
        int row;
        if (attackPose > 0f) row = 4;
        else if (moving) { anim += Time.deltaTime * 8f; row = (int)anim % 4; }
        else row = 0;
        int idx = row * 4 + dir;
        if (idx < walk.Length) sr.sprite = walk[idx];
    }

    Enemy FindTarget()
    {
        Enemy best = null;
        float bd = hasHome ? homeRadius + 3f : aggroRange;
        Vector2 me = transform.position;
        foreach (var e in Enemy.All)
        {
            if (e == null || e.IsDead) continue;
            if (hasHome && Vector2.Distance(home, e.transform.position) > homeRadius) continue;
            float d = Vector2.Distance(me, e.transform.position);
            if (d < bd) { bd = d; best = e; }
        }
        return best;
    }

    void Attack(Vector2 to)
    {
        nextAttack = Time.time + attackCooldown;
        attackPose = 0.2f;
        dir = Mathf.Abs(to.x) > Mathf.Abs(to.y) ? (to.x < 0f ? 2 : 3) : (to.y > 0f ? 1 : 0);
        Vector2 dirN = to.sqrMagnitude > 0.0001f ? to.normalized : Vector2.right;

        if (archer)
        {
            ClassProjectile.SpawnRaw((Vector2)transform.position + dirN * 0.4f, dirN, arrowFrames, null, Color.white, 11f, 1f, 1.2f, Dmg, 2f, null).fromPlayer = false;
            return;
        }

        if (aoeRadius > 0f)
        {
            // Kemik Dev: etrafındaki herkese vurur
            foreach (var e in Enemy.All.ToArray())
            {
                if (e == null || e.IsDead) continue;
                Vector2 v = (Vector2)e.transform.position - (Vector2)transform.position;
                if (v.magnitude > aoeRadius) continue;
                Hurt(e, v.sqrMagnitude > 0.001f ? v.normalized : dirN, 5f);
            }
            GameFx.Shake(0.1f);
            GameFx.Smoke(transform.position, 1.2f);
            return;
        }

        if (target != null) Hurt(target, dirN, 2.5f);
    }

    void Hurt(Enemy e, Vector2 dir, float knock)
    {
        var h = e.GetComponent<Health>();
        if (h == null || h.IsDead) return;
        h.TakeDamage(Dmg);
        GameFx.HitSpark(e.transform.position);
        e.Knockback(dir * knock);
    }
}
