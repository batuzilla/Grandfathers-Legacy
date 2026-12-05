using System.Collections.Generic;
using UnityEngine;

// Ölen düşmanın yerde kalan cesedi. Ceset Patlatma gibi yetenekler kullanır.
public class Corpse : MonoBehaviour
{
    public static readonly List<Corpse> All = new List<Corpse>();
    public static float Lifetime = 25f;
    public float maxHealth;   // patlama hasarı için

    float age;
    SpriteRenderer sr;
    Color baseColor;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetAll() { All.Clear(); }

    public static Corpse Spawn(Enemy e, SpriteRenderer src)
    {
        if (e == null || src == null || src.sprite == null) return null;
        var go = new GameObject("Corpse");
        go.transform.position = e.transform.position;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Random.value < 0.5f ? 90f : -90f);   // yan yatmış
        go.transform.localScale = e.transform.lossyScale;
        var c = go.AddComponent<Corpse>();
        c.sr = go.AddComponent<SpriteRenderer>();
        c.sr.sprite = src.sprite;
        c.sr.flipX = src.flipX;
        c.sr.sortingLayerID = src.sortingLayerID;
        c.sr.sortingOrder = src.sortingOrder - 1;
        c.baseColor = new Color(0.55f, 0.5f, 0.5f, 0.9f);
        c.sr.color = c.baseColor;
        var h = e.GetComponent<Health>();
        c.maxHealth = h != null ? h.maxHealth : 50f;
        return c;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        age += Time.deltaTime;
        float left = Lifetime - age;
        if (left <= 0f) { Destroy(gameObject); return; }
        if (left < 3f) { var col = baseColor; col.a *= left / 3f; sr.color = col; }
    }

    public static Corpse Nearest(Vector2 pos, float maxDist)
    {
        Corpse best = null;
        float bd = maxDist;
        foreach (var c in All)
        {
            if (c == null) continue;
            float d = Vector2.Distance(pos, c.transform.position);
            if (d < bd) { bd = d; best = c; }
        }
        return best;
    }

    public void Consume() { Destroy(gameObject); }
}
