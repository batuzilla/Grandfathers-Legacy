using UnityEngine;

// Kameranın önünde duran yarı saydam katmanlar:
// - Sis: yumuşak, döşenebilir gürültü dokusundan iki katman, farklı hızlarda kayar (orman)
// - Güneş huzmesi: sol üstten süzülen ışık, sadece gündüz (kale molası)
public class CameraOverlay : MonoBehaviour
{
    public bool fog;
    [Range(0f, 1f)] public float fogAlpha = 0.14f;
    public Vector2 fogSpeed = new Vector2(0.35f, 0.08f);
    public Color fogColor = new Color(0.85f, 0.9f, 1f);
    public float fogTile = 24f;           // bir sis dokusunun dünya boyutu

    public Texture2D rayTexture;          // FX/Environment/Raylight.png
    [Range(0f, 1f)] public float rayAlpha = 0.22f;

    SpriteRenderer fogA, fogB, rays;
    Transform cam;

    void Start()
    {
        cam = Camera.main != null ? Camera.main.transform : transform;
        transform.SetParent(cam, false);
        transform.localPosition = new Vector3(0f, 0f, 10f);

        if (fog)
        {
            var tex = FogTexture(128, 7);
            fogA = FogLayer("FogA", tex, 60, fogAlpha);
            fogB = FogLayer("FogB", FogTexture(128, 31), 61, fogAlpha * 0.8f);
        }
        if (rayTexture != null)
        {
            rayTexture.filterMode = FilterMode.Point;
            var go = new GameObject("Rays");
            go.transform.SetParent(transform, false);
            rays = go.AddComponent<SpriteRenderer>();
            rays.sprite = Sprite.Create(rayTexture, new Rect(0, 0, rayTexture.width, rayTexture.height), new Vector2(0.5f, 0.5f), 8f);
            rays.sharedMaterial = Mats.Unlit;
            rays.sortingOrder = 62;
            go.transform.localScale = Vector3.one * 2.2f;
            go.transform.localPosition = new Vector3(-9f, 6f, 0f);
        }
    }

    // Kenarları birbirine bağlanan (döşenebilir) yumuşak gürültü
    static Texture2D FogTexture(int n, int seed)
    {
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color[n * n];
        float f = 3f / n;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (float)x / n, v = (float)y / n;
                float a = Noise(x, y, f, seed) * (1 - u) * (1 - v) + Noise(x - n, y, f, seed) * u * (1 - v)
                        + Noise(x, y - n, f, seed) * (1 - u) * v + Noise(x - n, y - n, f, seed) * u * v;
                a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.75f, a));
                px[y * n + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    static float Noise(float x, float y, float f, int seed)
    {
        return Mathf.PerlinNoise(x * f + seed * 13.1f, y * f + seed * 7.7f) * 0.7f
             + Mathf.PerlinNoise(x * f * 2.3f + seed, y * f * 2.3f - seed) * 0.3f;
    }

    SpriteRenderer FogLayer(string name, Texture2D tex, int order, float alpha)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / fogTile, 0, SpriteMeshType.FullRect);
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(fogTile * 3f, fogTile * 3f);
        sr.sharedMaterial = Mats.Unlit;
        sr.sortingOrder = order;
        sr.color = new Color(fogColor.r, fogColor.g, fogColor.b, alpha);
        return sr;
    }

    void LateUpdate()
    {
        if (fogA != null)
        {
            // Sis dünyada durur ve rüzgârla kayar; kamera ilerledikçe döşeme kaydırılır.
            float t = Time.time;
            Vector2 c = cam.position;
            fogA.transform.position = Snap(c, new Vector2(t * fogSpeed.x, t * fogSpeed.y));
            fogB.transform.position = Snap(c, new Vector2(-t * fogSpeed.x * 0.6f + 7f, t * fogSpeed.y * 0.5f + 3f));
        }
        if (rays != null)
        {
            float a = rayAlpha * (1f - Atmosphere.Night) * (0.85f + 0.15f * Mathf.Sin(Time.time * 0.7f));
            rays.color = new Color(1f, 0.95f, 0.8f, a);
        }
    }

    Vector3 Snap(Vector2 camPos, Vector2 drift)
    {
        // drift kadar kaymış sonsuz desenin, kameraya en yakın döşeme hizası
        float ox = Mathf.Repeat(drift.x - camPos.x, fogTile);
        float oy = Mathf.Repeat(drift.y - camPos.y, fogTile);
        return new Vector3(camPos.x + ox - fogTile * 0.5f, camPos.y + oy - fogTile * 0.5f, 0f);
    }
}
