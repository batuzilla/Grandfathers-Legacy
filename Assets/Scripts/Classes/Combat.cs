using System.Collections.Generic;
using UnityEngine;

// Oyuncu saldırılarının ortak hasar kuralı (okla aynı davranış):
// düşman -> hasar + itme, geyik -> hasar, ayı yuvası -> yuvaya hasar.
public static class Combat
{
    // Bir şeye vurulduysa true. Vurulan düşman varsa enemy dolar.
    public static bool Hit(Collider2D other, float damage, Vector2 dir, Vector2 point, float knockback, out Enemy enemy, bool fromPlayer = true)
    {
        enemy = null;
        if (other == null || other.isTrigger) return false;

        var e = other.GetComponent<Enemy>();
        if (e != null)
        {
            if (e.IsDead) return false;
            var h = other.GetComponent<Health>();
            float d = fromPlayer ? PlayerDamage.Roll(h, damage, point) : damage;
            if (h != null) h.TakeDamage(d);
            GameFx.HitSpark(point);
            if (knockback > 0f) e.Knockback(dir * knockback);
            enemy = e;
            if (fromPlayer) PlayerDamage.OnHit?.Invoke(e, point, d);
            return true;
        }

        var deer = other.GetComponent<Deer>();
        if (deer != null)
        {
            var dh = other.GetComponent<Health>();
            if (dh == null || dh.IsDead) return false;
            dh.TakeDamage(damage);
            GameFx.HitSpark(point);
            return true;
        }

        var den = other.GetComponent<BearDen>();
        if (den != null && !den.Closed)
        {
            den.Hit(damage, point);
            return true;
        }
        return false;
    }

    // Yay şeklinde yakın dövüş vuruşu. Vurulan hedef sayısını döndürür.
    static readonly HashSet<Object> done = new HashSet<Object>();
    public static int Arc(Vector2 origin, Vector2 aim, float range, float arcDegrees, float damage, float knockback, System.Action<Enemy, Vector2> onHit)
    {
        done.Clear();
        int count = 0;
        var cols = Physics2D.OverlapCircleAll(origin, range);
        foreach (var c in cols)
        {
            if (c == null || c.isTrigger) continue;
            if (c.attachedRigidbody != null && c.attachedRigidbody.CompareTag("Player")) continue;
            Vector2 p = c.ClosestPoint(origin);
            Vector2 to = p - origin;
            if (to.sqrMagnitude > 0.0004f && Vector2.Angle(aim, to) > arcDegrees * 0.5f) continue;
            Object key = c.attachedRigidbody != null ? (Object)c.attachedRigidbody : c.gameObject;
            if (!done.Add(key)) continue;
            Vector2 dir = to.sqrMagnitude > 0.0004f ? to.normalized : aim;
            if (Hit(c, damage, dir, p, knockback, out var e))
            {
                count++;
                onHit?.Invoke(e, p);
            }
        }
        return count;
    }

    // Tek satırlık sprite sheet'ten efekt oynatır (döndürülebilir).
    public static void PlayFx(Sprite[] frames, Vector2 pos, float angle, float scale, float fps, Color tint, int order = 20, bool flipY = false)
    {
        if (frames == null || frames.Length == 0) return;
        var go = new GameObject("FX");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        go.transform.localScale = new Vector3(scale, flipY ? -scale : scale, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = order;
        sr.color = tint;
        var a = go.AddComponent<FxFrames>();
        a.frames = frames;
        a.fps = fps;
    }

    public static Sprite[] Frames(Texture2D sheet, int cellW, int cellH)
    {
        return sheet == null ? null : SheetUtil.Slice(sheet, cellW, cellH, 16f);
    }
}

public class FxFrames : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 16f;
    float t;
    SpriteRenderer sr;

    void Start() { sr = GetComponent<SpriteRenderer>(); sr.sprite = frames[0]; }

    void Update()
    {
        t += Time.deltaTime * fps;
        int i = (int)t;
        if (i >= frames.Length) { Destroy(gameObject); return; }
        sr.sprite = frames[i];
    }
}
