using Unity.Cinemachine;
using UnityEngine;

// Oyun hissi (game feel) yardımcısı: efekt animasyonu oynatma, ekran sarsıntısı ve uçan hasar sayıları.
// Sahnede tek bir GameFx objesi olur; diğer scriptler GameFx.Shake(...) gibi statik çağrılarla kullanır.
public class GameFx : MonoBehaviour
{
    public static GameFx Instance;

    [Header("Efekt sprite sheet'leri (Ninja Adventure FX)")]
    public Texture2D hitSparkSheet;   // FX/Magic/Circle/SpriteSheetSpark  (32px, 6 kare)
    public Texture2D smokeSheet;      // FX/Smoke/Smoke/SpriteSheet         (32px, 6 kare)
    public Texture2D explosionSheet;  // FX/Elemental/Explosion/SpriteSheet (40px, 9 kare)

    [Header("Ayarlar")]
    public bool screenShake = true;
    public bool damageNumbers = true;
    public int fxSortingOrder = 20;

    CinemachineImpulseSource impulse;

    void Reset()
    {
#if UNITY_EDITOR
        const string fx = "Assets/Sprites/Ninja Adventure - Asset Pack/FX/";
        hitSparkSheet = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(fx + "Magic/Circle/SpriteSheetSpark.png");
        smokeSheet = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(fx + "Smoke/Smoke/SpriteSheet.png");
        explosionSheet = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(fx + "Elemental/Explosion/SpriteSheet.png");
#endif
    }

    void Awake()
    {
        Instance = this;

        // Cinemachine Impulse: kaynak burada titreşim üretir, kameradaki Listener bunu sarsıntıya çevirir.
        impulse = gameObject.AddComponent<CinemachineImpulseSource>();
        impulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
        impulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
        impulse.ImpulseDefinition.ImpulseDuration = 0.18f;

        var cam = FindFirstObjectByType<CinemachineCamera>();
        if (cam != null && cam.GetComponent<CinemachineImpulseListener>() == null)
            cam.gameObject.AddComponent<CinemachineImpulseListener>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- Ekran sarsıntısı ----------

    public static void Shake(float strength)
    {
        if (Instance == null || !Instance.screenShake || Time.timeScale == 0f) return;
        Vector2 dir = Random.insideUnitCircle.normalized * strength;
        Instance.impulse.GenerateImpulseWithVelocity(dir);
    }

    // ---------- Sprite sheet efektleri ----------

    public static void HitSpark(Vector2 pos, float scale = 0.45f)
    {
        if (Instance != null) Play(Instance.hitSparkSheet, 32, 6, 22f, pos, scale);
    }

    public static void Smoke(Vector2 pos, float scale = 0.9f)
    {
        if (Instance != null) Play(Instance.smokeSheet, 32, 6, 14f, pos, scale);
    }

    public static void Explosion(Vector2 pos, float scale = 2f)
    {
        if (Instance != null) Play(Instance.explosionSheet, 40, 9, 16f, pos, scale);
    }

    // Bir sprite sheet'i bir kere oynatıp kendini yok eden küçük obje oluşturur.
    public static void Play(Texture2D sheet, int cell, int frames, float fps, Vector2 pos, float scale)
    {
        if (sheet == null || Instance == null) return;
        var go = new GameObject("Fx_" + sheet.name);
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * scale;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = Instance.fxSortingOrder;

        var a = go.AddComponent<SheetAnimator>();
        a.sheet = sheet;
        a.cellWidth = cell;
        a.cellHeight = cell;
        a.frames = frames;
        a.fps = fps;
        a.loop = false;
        a.destroyAtEnd = true;
    }

    // ---------- Piksel parçacıkları (vuruş kıvılcımı, ölüm parçalanması) ----------

    public static void Burst(Vector2 pos, Color color, int count, float speed = 4f, float life = 0.45f)
    {
        if (Instance == null) return;
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Bit");
            go.transform.position = pos + Random.insideUnitCircle * 0.15f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldPolish.Pixel;
            sr.sortingOrder = Instance.fxSortingOrder + 1;
            float size = Random.Range(1f, 2.2f);
            go.transform.localScale = new Vector3(size, size, 1f);
            Color c = Color.Lerp(color, Color.white, Random.Range(0f, 0.25f));
            sr.color = c;
            var b = go.AddComponent<PixelBit>();
            b.velocity = Random.insideUnitCircle.normalized * speed * Random.Range(0.4f, 1f) + Vector2.up * speed * 0.3f;
            b.life = life * Random.Range(0.7f, 1.2f);
        }
    }

    // ---------- Vuruş duraklaması (hit-stop) ----------

    static float stopUntil;
    public static void HitStop(float seconds)
    {
        if (Instance == null || Time.timeScale != 1f) return;   // duraklatılmışken / zaten yavaşken dokunma
        stopUntil = Time.unscaledTime + seconds;
        Time.timeScale = 0.05f;
        Instance.StartCoroutine(Instance.EndStop());
    }

    System.Collections.IEnumerator EndStop()
    {
        while (Time.unscaledTime < stopUntil) yield return null;
        if (Mathf.Approximately(Time.timeScale, 0.05f)) Time.timeScale = 1f;
    }

    void OnDisable() { if (Mathf.Approximately(Time.timeScale, 0.05f)) Time.timeScale = 1f; }

    // ---------- Uçan hasar sayısı ----------

    public static void DamageNumber(Vector2 pos, float amount, Color color)
    {
        if (Instance == null || !Instance.damageNumbers || amount < 0.5f) return;
        FloatingText.Spawn(pos, Mathf.RoundToInt(amount).ToString(), color, Instance.fxSortingOrder + 5);
    }
}

// Tek piksellik parçacık: savrulur, yavaşlar, solar
public class PixelBit : MonoBehaviour
{
    public Vector2 velocity;
    public float life = 0.45f;
    float age;
    SpriteRenderer sr;
    Color start;

    void Start() { sr = GetComponent<SpriteRenderer>(); start = sr.color; }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= life) { Destroy(gameObject); return; }
        transform.position += (Vector3)(velocity * Time.deltaTime);
        velocity *= Mathf.Pow(0.02f, Time.deltaTime);   // hızla yavaşla
        velocity += Vector2.down * 6f * Time.deltaTime;  // hafif düşüş (yere saçılma hissi)
        float k = age / life;
        sr.color = new Color(start.r, start.g, start.b, 1f - k * k);
    }
}
