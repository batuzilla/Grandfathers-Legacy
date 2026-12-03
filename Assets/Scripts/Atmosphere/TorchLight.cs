using UnityEngine;
using UnityEngine.Rendering.Universal;

// Titreyen meşale / pencere ışığı. Gece parlar, gündüz sönükleşir (Atmosphere.Night).
// showFlame açıksa üstünde küçük animasyonlu ateş de çizilir.
public class TorchLight : MonoBehaviour
{
    public float radius = 4f;
    public float intensity = 1.2f;
    public Color color = new Color(1f, 0.62f, 0.3f);
    [Range(0f, 1f)] public float dayFactor = 0.2f;   // gündüz parlaklığı (gecenin yüzde kaçı)
    public float flicker = 0.18f;
    public bool showFlame = true;
    public Texture2D flameSheet;                      // FX/Particle/Fire.png (12x12, 8 kare)

    Light2D lamp;
    float seed;

    void Awake()
    {
        seed = Random.value * 100f;
        lamp = gameObject.AddComponent<Light2D>();
        lamp.lightType = Light2D.LightType.Point;
        lamp.pointLightOuterRadius = radius;
        lamp.pointLightInnerRadius = radius * 0.12f;
        lamp.falloffIntensity = 0.65f;
        lamp.color = color;

        if (showFlame && flameSheet != null)
        {
            var go = new GameObject("Flame");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 7;
            sr.sharedMaterial = Mats.Unlit;       // ateş karanlıkta da parlak görünsün
            var a = go.AddComponent<SheetAnimator>();
            a.sheet = flameSheet;
            a.cellWidth = 12;
            a.cellHeight = 12;
            a.frames = 8;
            a.fps = 12f;
            a.loop = true;
        }
    }

    void Update()
    {
        float f = 1f - flicker + flicker * Mathf.PerlinNoise(Time.time * 7f, seed);
        lamp.intensity = intensity * Mathf.Lerp(dayFactor, 1f, Atmosphere.Night) * f;
    }
}
