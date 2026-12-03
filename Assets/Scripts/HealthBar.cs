using UnityEngine;

// Karakterin üstünde duran can barı. Piksel tarzında çizilir:
// koyu çerçeve + koyu kırmızı boş kısım + can oranına göre yeşil/sarı/kırmızı dolu kısım + üstte parlak çizgi.
[RequireComponent(typeof(Health))]
public class HealthBar : MonoBehaviour
{
    public Vector2 offset = new Vector2(0f, 0.8f);
    public float width = 1f;
    public float height = 0.12f;
    public bool hideWhenFull = false;

    static readonly Color Green = new Color(0.45f, 0.82f, 0.3f);
    static readonly Color Yellow = new Color(0.96f, 0.76f, 0.2f);
    static readonly Color Red = new Color(0.9f, 0.26f, 0.2f);

    Health health;
    Transform root;
    Transform fill;
    Transform shine;
    SpriteRenderer fillRenderer;

    // Tüm can barları aynı 1x1 beyaz sprite'ı paylaşır (her düşman için yeni texture üretmiyoruz).
    static Sprite sharedSprite;

    static Sprite GetSprite()
    {
        if (sharedSprite != null) return sharedSprite;
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        tex.filterMode = FilterMode.Point;
        sharedSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
        return sharedSprite;
    }

    void Awake()
    {
        health = GetComponent<Health>();
        Build();
    }

    void OnEnable() { health.OnChanged += Refresh; }
    void OnDisable() { health.OnChanged -= Refresh; }

    void Start()
    {
        Refresh(health.Current, health.maxHealth);
    }

    SpriteRenderer Bar(string name, Color color, int order)
    {
        var sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(root, false);
        sr.sprite = GetSprite();
        sr.color = color;
        sr.sortingOrder = order;
        sr.sharedMaterial = Mats.Unlit;   // gece karanlığında da okunabilsin
        return sr;
    }

    void Build()
    {
        root = new GameObject("HealthBar").transform;
        root.SetParent(transform, false);
        root.localPosition = new Vector3(offset.x - width / 2f, offset.y, 0f);

        // 1 piksel (dünyada 1/16 birim), karakterin ölçeğinden bağımsız
        float px = 1f / 16f / Mathf.Max(0.01f, transform.lossyScale.x);

        var frame = Bar("Frame", new Color(0.09f, 0.06f, 0.08f, 1f), 100);
        frame.transform.localPosition = new Vector3(-px, 0f, 0f);
        frame.transform.localScale = new Vector3(width + 2f * px, height + 2f * px, 1f);

        var empty = Bar("Empty", new Color(0.38f, 0.12f, 0.12f, 1f), 101);
        empty.transform.localScale = new Vector3(width, height, 1f);

        fillRenderer = Bar("Fill", Green, 102);
        fill = fillRenderer.transform;

        shine = Bar("Shine", new Color(1f, 1f, 1f, 0.35f), 103).transform;
        shine.localPosition = new Vector3(0f, height * 0.5f - px * 0.5f, 0f);
    }

    void Refresh(float current, float max)
    {
        float ratio = Mathf.Clamp01(current / max);
        float px = 1f / 16f / Mathf.Max(0.01f, transform.lossyScale.x);
        fill.localScale = new Vector3(width * ratio, height, 1f);
        shine.localScale = new Vector3(width * ratio, Mathf.Min(height * 0.3f, px), 1f);
        fillRenderer.color = ratio > 0.6f ? Green : ratio > 0.3f ? Yellow : Red;
        root.gameObject.SetActive(!(hideWhenFull && ratio >= 1f));
    }
}
