using UnityEngine;
using UnityEngine.Rendering.Universal;

// Sahnenin genel ışık havası (2D global ışık).
// Kale: mola sırasında altın renkli akşam üstü, dalga gelince mavi-karanlık gece (meşaleler parlar).
// Orman: sürekli loş, gizemli alacakaranlık.
public class Atmosphere : MonoBehaviour
{
    public enum Mode { CastleWaves, ForestDusk, Cycle }

    public Mode mode = Mode.CastleWaves;
    public Light2D globalLight;
    public WaveSpawner spawner;

    [Header("Gündüz / akşam üstü")]
    public Color dayColor = new Color(1f, 0.93f, 0.82f);
    public float dayIntensity = 0.95f;

    [Header("Gece (dalga sırasında)")]
    public Color nightColor = new Color(0.45f, 0.52f, 0.92f);
    public float nightIntensity = 0.38f;

    [Header("Orman")]
    [Range(0f, 1f)] public float forestNight = 0.6f;

    public float blendTime = 3f;

    [Header("Döngü (ana menü)")]
    public float cycleSeconds = 60f;

    // 0 = gündüz, 1 = gece. Meşaleler, ateş böcekleri, güneş huzmesi buna bakar.
    public static float Night { get; private set; }

    float night, blood;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Night = 0f; }

    void Start()
    {
        if (globalLight == null)
            foreach (var l in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                if (l.lightType == Light2D.LightType.Global) { globalLight = l; break; }
        if (spawner == null) spawner = FindFirstObjectByType<WaveSpawner>();
        night = Target();
        Apply();
    }

    float Target()
    {
        // Orman/dünyalar: gündüz hafif loş, gece saate göre kararır
        if (mode == Mode.ForestDusk) return GameState.IntroDone ? Mathf.Lerp(forestNight * 0.55f, 1f, GameClock.Darkness) : forestNight;
        if (mode == Mode.Cycle)
        {
            // akşamüstü -> gece -> akşamüstü; uçlarda biraz bekler
            float c = 0.5f - 0.5f * Mathf.Cos(Time.time / cycleSeconds * Mathf.PI * 2f);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.9f, c)) * 0.9f + 0.1f;
        }
        bool wave = spawner != null && spawner.WaveActive;
        if (DayNight.Instance != null) return Mathf.Max(DayNight.Darkness, wave ? 0.45f : 0f);   // gece-gündüz döngüsü
        return wave ? 1f : 0f;
    }

    void Update()
    {
        night = Mathf.MoveTowards(night, Target(), Time.deltaTime / Mathf.Max(0.01f, blendTime));
        Apply();
    }

    void Apply()
    {
        Night = night;
        if (globalLight == null) return;
        float k = Mathf.SmoothStep(0f, 1f, night);
        blood = Mathf.MoveTowards(blood, DayNight.BloodMoonActive ? 1f : 0f, Time.deltaTime * 0.4f);
        Color nc = Color.Lerp(nightColor, new Color(1f, 0.35f, 0.35f), blood);
        globalLight.color = Color.Lerp(dayColor, nc, k);
        globalLight.intensity = Mathf.Lerp(dayIntensity, nightIntensity, k);
    }
}
