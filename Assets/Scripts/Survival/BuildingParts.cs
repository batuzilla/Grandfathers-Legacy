using System.Collections.Generic;
using UnityEngine;

// Savunma yapılarının kurulumu: duvar/çit/kapı, diken tuzağı, kuleler, mancınık, çadır, pazar.
public static class BuildingParts
{
    static Sprite S(string name) { return Resources.Load<Sprite>("Build/" + name); }

    // Ayıların yol bulma ızgarası 'Trees' katmanındaki engelleri görür: kuleler, çadırlar etrafından dolaşılır
    public static void Obstacle(GameObject go)
    {
        int l = LayerMask.NameToLayer("Trees");
        if (l >= 0) go.layer = l;
    }

    static void Sorting(GameObject go)
    {
        Obstacle(go);
        var group = go.AddComponent<UnityEngine.Rendering.SortingGroup>();
        group.sortingOrder = 2;   // oyuncuyla aynı katman
    }

    // ---------- Çit, taş duvar, kapı: WallSegment ile (ayılar kırar, çatlar, moloz olur, pazardan tamir edilir) ----------
    public static GameObject Wall(Buildables.Def def, Vector2 pos)
    {
        var prefab = Resources.Load<WallSegment>("Build/WallSegment");
        WallSegment seg;
        if (prefab != null) seg = Object.Instantiate(prefab, pos, Quaternion.identity);
        else
        {
            var g = new GameObject("Wall");
            g.transform.position = pos;
            g.AddComponent<SpriteRenderer>();
            g.AddComponent<BoxCollider2D>().size = Vector2.one;
            seg = g.AddComponent<WallSegment>();
        }
        seg.name = "Build_" + def.id;
        var sr = seg.GetComponent<SpriteRenderer>();
        sr.sprite = S(def.sprite);
        var h = seg.GetComponent<Health>();
        h.SetMax(def.hp);

        if (def.id == "gate")
        {
            // Oyuncu kapıdan geçebilsin
            var p = GameObject.FindGameObjectWithTag("Player");
            var col = seg.GetComponent<Collider2D>();
            if (p != null && col != null)
                foreach (var pc in p.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(pc, col, true);
            seg.gameObject.AddComponent<GateIgnore>();
        }
        return seg.gameObject;
    }

    // ---------- Diken tuzağı ----------
    public static GameObject Spikes(Buildables.Def def, Vector2 pos)
    {
        var go = new GameObject("Build_spikes");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = S(def.sprite);
        sr.sortingOrder = 1;
        go.AddComponent<SpikeTrap>();
        return go;
    }

    // ---------- Kule ve mancınık ----------
    public static GameObject Tower(Buildables.Def def, Vector2 pos, Turret.Kind kind, float range, float interval, float damage)
    {
        var go = new GameObject("Build_" + def.id);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = S(def.sprite);
        Sorting(go);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.4f, 0.9f);
        col.offset = new Vector2(0f, -0.45f);
        var h = go.AddComponent<Health>();
        go.AddComponent<WallSegment>();   // ayılar yol üstündeyse saldırır, pazardan tamir edilir
        h.SetMax(def.hp);
        go.AddComponent<HealthBar>();
        var t = go.AddComponent<Turret>();
        t.kind = kind; t.range = range; t.interval = interval; t.damage = damage;
        return go;
    }

    // ---------- Asker çadırı ----------
    public static GameObject Tent(Buildables.Def def, Vector2 pos)
    {
        var go = new GameObject("Build_tent");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = S(def.sprite);
        Sorting(go);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(2f, 1f);
        col.offset = new Vector2(0f, -0.6f);
        go.AddComponent<GuardTent>();
        return go;
    }

    // ---------- Pazar: sahnedeki gizli tüccarı buraya taşı ----------
    public static GameObject Market(Vector2 pos)
    {
        foreach (var shop in Object.FindObjectsByType<ShopStation>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            shop.transform.position = pos;
            shop.gameObject.SetActive(true);
            return shop.gameObject;
        }
        return null;
    }
}

// Kapı: sahne yüklenince oyuncu henüz bulunamamış olabilir, bir kez daha dene
public class GateIgnore : MonoBehaviour
{
    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        var col = GetComponent<Collider2D>();
        if (p != null && col != null)
            foreach (var pc in p.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(pc, col, true);
    }
}

// Diken tuzağı: üstündeki ayılara yarım saniyede bir hasar, yavaşlatma
public class SpikeTrap : MonoBehaviour
{
    public float radius = 0.6f, damage = 5f;
    float tick;

    void Update()
    {
        tick -= Time.deltaTime;
        if (tick > 0f) return;
        tick = 0.5f;
        foreach (var e in Enemy.All)
        {
            if (e == null || e.IsDead) continue;
            if (Vector2.Distance(e.transform.position, transform.position) > radius) continue;
            var h = e.GetComponent<Health>();
            if (h != null) h.TakeDamage(damage);
            EnemySlow.Apply(e, 0.5f, 1f, new Color(1f, 0.7f, 0.6f));
        }
    }
}

// Otomatik savunma kulesi
public class Turret : MonoBehaviour
{
    public enum Kind { Arrow, Fire, Crystal, Catapult }
    public Kind kind;
    public float range = 7f, interval = 1f, damage = 12f;

    float next;
    WallSegment seg;
    Sprite[] arrow, fireball, rock;
    Vector2 Top => (Vector2)transform.position + new Vector2(0f, kind == Kind.Catapult ? 0.3f : 0.7f);

    void Start()
    {
        seg = GetComponent<WallSegment>();
        arrow = SkillKit.Frames("fx/Arrow", 13, 5);
        fireball = SkillKit.Frames("fx/Fireball", 16, 16);
        rock = SkillKit.Frames("fx/Rock", 16, 16);
        next = Time.time + Random.Range(0f, interval);
    }

    void Update()
    {
        if (seg != null && seg.IsBroken) return;
        if (Time.time < next) return;
        Enemy target = null;
        float best = range;
        foreach (var e in Enemy.All)
        {
            if (e == null || e.IsDead) continue;
            float d = Vector2.Distance(Top, e.transform.position);
            if (d < best) { best = d; target = e; }
        }
        if (target == null) return;
        next = Time.time + interval;
        Vector2 tp = target.transform.position;
        Vector2 dir = (tp - Top).normalized;

        switch (kind)
        {
            case Kind.Arrow:
                ClassProjectile.SpawnRaw(Top, dir, arrow, null, Color.white, 13f, 1f, range / 13f + 0.3f, damage, 2f, null).fromPlayer = false;
                break;
            case Kind.Fire:
                ClassProjectile.SpawnRaw(Top, dir, fireball, null, Color.white, 9f, 1.2f, range / 9f + 0.3f, damage, 2f, (e, p) =>
                {
                    foreach (var o in SkillKit.InRadius(p, 1.3f))
                    {
                        if (o != e) { var oh = o.GetComponent<Health>(); if (oh != null) oh.TakeDamage(damage * 0.5f); }
                        EnemyStatus.Of(o).Burn(5f, 3f, false);
                    }
                    GameFx.Explosion(p, 0.9f);
                }).fromPlayer = false;
                break;
            case Kind.Crystal:
            {
                Vector2 a = Top;
                Enemy prev = null, cur = target;
                for (int i = 0; i < 3 && cur != null; i++)
                {
                    Vector2 b = cur.transform.position;
                    SkillKit.Bolt(a, b, new Color(0.6f, 1f, 0.8f));
                    var h = cur.GetComponent<Health>();
                    if (h != null) h.TakeDamage(damage * (i == 0 ? 1f : 0.6f));
                    EnemySlow.Apply(cur, 0.4f, 1.5f, new Color(0.6f, 1f, 0.8f));
                    GameFx.HitSpark(b);
                    prev = cur; a = b;
                    cur = SkillKit.Nearest(b, 3.5f, prev);
                }
                break;
            }
            case Kind.Catapult:
            {
                var go = new GameObject("Boulder");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = rock != null ? rock[0] : null;
                sr.sortingOrder = 22;
                go.transform.localScale = Vector3.one * 1.3f;
                var th = go.AddComponent<Thrown>();
                th.from = Top; th.to = tp; th.time = 0.9f; th.height = 3.5f; th.spin = 360f;
                float dmg = damage;
                th.onLand = () =>
                {
                    foreach (var o in SkillKit.InRadius(tp, 1.7f))
                    {
                        var oh = o.GetComponent<Health>();
                        if (oh != null) oh.TakeDamage(dmg);
                        Vector2 v = (Vector2)o.transform.position - tp;
                        o.Knockback((v.sqrMagnitude > 0.001f ? v.normalized : Vector2.up) * 5f);
                    }
                    GameFx.Explosion(tp, 1.3f);
                    GameFx.Shake(0.08f);
                    Object.Destroy(go);
                };
                break;
            }
        }
    }
}

// Asker çadırı: yanında nöbet tutan bir muhafız; ölürse 40 sn sonra yenisi gelir
public class GuardTent : MonoBehaviour
{
    Minion guard;
    float respawnAt;

    void Start() { respawnAt = Time.time + 1f; }

    void Update()
    {
        if (guard != null && guard.IsAlive) return;
        if (guard != null) { guard = null; respawnAt = Time.time + 40f; }
        if (Time.time < respawnAt) return;
        Vector2 p = (Vector2)transform.position + new Vector2(0f, -1.3f);
        guard = Minion.Spawn(p, SkillAssets.Get<Texture2D>("sheet/Knight"), "tent_guard", 160f, 14f, 1e9f);
        guard.SetHome(p, 6f);
    }
}
