using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Grafik cilası (her oyun sahnesine kendiliğinden eklenir, sahne dosyalarına dokunmaz):
//  - Zemin: çimde hafif renk dalgalanması (düz, tekdüze görünmesin)
//  - Su: nehir/göl karolarında parıltılar
//  - Gece: ev pencereleri, demirhane, köy tezgâhları yanar; kalede alçak gece sisi
//  - Oyuncu hasar alınca ekran kenarında kızıl parlama
//  - Pencereler açılırken yumuşak büyüme + gölge (UiPop)
public class WorldPolish : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name == "Splash") return;
        if (FindFirstObjectByType<WorldPolish>() != null) return;
        new GameObject("WorldPolish").AddComponent<WorldPolish>();
    }

    bool castle, menu;
    Camera cam;
    readonly List<Vector3> waterCells = new List<Vector3>();
    SpriteRenderer mist;
    Image vignette;
    float vignetteA;
    Health playerHealth;
    float playerLast;

    IEnumerator Start()
    {
        string scene = SceneManager.GetActiveScene().name;
        castle = scene == "SampleScene";
        menu = scene == "MainMenu";
        cam = Camera.main;
        yield return null;   // sahne nesneleri kurulsun

        TintGround();
        CollectWater();
        if (!menu)
        {
            if (castle) BuildMist();
            BuildVignette();
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) { playerHealth = p.GetComponent<Health>(); playerLast = playerHealth != null ? playerHealth.Current : 0f; if (playerHealth != null) playerHealth.OnChanged += OnPlayerChanged; }
        }
        StartCoroutine(Sparkles());
        StartCoroutine(Scan());
    }

    void OnDestroy() { if (playerHealth != null) playerHealth.OnChanged -= OnPlayerChanged; }

    // ---------------- Zemin rengi ----------------
    void TintGround()
    {
        foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            string n = tm.name.ToLowerInvariant();
            if (!n.Contains("ground") && !n.Contains("snow")) continue;
            if (tm.GetComponent<TilemapCollider2D>() != null) continue;   // engel katmanı değil, sadece zemin
            var b = tm.cellBounds;
            float seed = tm.GetInstanceID() * 0.013f;
            foreach (var p in b.allPositionsWithin)
            {
                var t = tm.GetTile(p);
                if (t == null) continue;
                string tn = t.name;
                // sadece çim/kar zeminleri (yol, su ve kenar karoları olduğu gibi kalsın)
                bool grass = tn.StartsWith("tile_0000") || tn.StartsWith("tile_0001") || tn.StartsWith("tile_0002") || n.Contains("snow");
                if (!grass) continue;
                float big = Mathf.PerlinNoise(p.x * 0.07f + seed, p.y * 0.07f - seed);
                float small = Mathf.PerlinNoise(p.x * 0.31f - seed, p.y * 0.31f + seed);
                float v = 0.93f + 0.09f * big + 0.03f * small;
                float warm = (big - 0.5f) * 0.05f;
                tm.SetTileFlags(p, TileFlags.None);
                tm.SetColor(p, new Color(Mathf.Clamp01(v + warm), Mathf.Clamp01(v + 0.01f), Mathf.Clamp01(v - warm * 1.5f), 1f));
            }
        }
    }

    // ---------------- Su parıltısı ----------------
    void CollectWater()
    {
        foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            var b = tm.cellBounds;
            foreach (var p in b.allPositionsWithin)
            {
                var t = tm.GetTile(p);
                if (t == null) continue;
                string tn = t.name.ToLowerInvariant();
                if (tn.StartsWith("water") || tn.Contains("ice") && tn.Contains("lake")) waterCells.Add(tm.GetCellCenterWorld(p));
            }
        }
    }

    static Sprite pixel;
    public static Sprite Pixel
    {
        get
        {
            if (pixel != null) return pixel;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white); tex.Apply();
            tex.filterMode = FilterMode.Point;
            pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 16f);
            return pixel;
        }
    }

    IEnumerator Sparkles()
    {
        if (waterCells.Count == 0) yield break;
        var wait = new WaitForSeconds(0.08f);
        while (true)
        {
            yield return wait;
            if (cam == null) { cam = Camera.main; continue; }
            // kameranın gördüğü su karolarından rastgele birine parıltı
            Vector2 c = cam.transform.position;
            float h = cam.orthographicSize + 1f, w = h * cam.aspect + 1f;
            for (int tries = 0; tries < 12; tries++)
            {
                var cell = waterCells[Random.Range(0, waterCells.Count)];
                if (Mathf.Abs(cell.x - c.x) > w || Mathf.Abs(cell.y - c.y) > h) continue;
                StartCoroutine(Twinkle(cell + new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(-0.45f, 0.45f), 0f)));
                break;
            }
        }
    }

    IEnumerator Twinkle(Vector3 pos)
    {
        var go = new GameObject("Sparkle");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Pixel;
        sr.sharedMaterial = Mats.Unlit;
        sr.sortingOrder = -5;
        float life = Random.Range(0.5f, 0.9f), t = 0f;
        float len = Random.Range(1f, 3f);
        while (t < life)
        {
            t += Time.deltaTime;
            float k = Mathf.Sin(t / life * Mathf.PI);
            go.transform.localScale = new Vector3(len * k, 1f, 1f);
            sr.color = new Color(1f, 1f, 1f, 0.75f * k * (0.6f + 0.4f * Atmosphere.Night));
            yield return null;
        }
        Destroy(go);
    }

    // ---------------- Gece sisi (kale) ----------------
    void BuildMist()
    {
        if (cam == null) return;
        int n = 96;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (float)x / n * Mathf.PI * 2f, v = (float)y / n * Mathf.PI * 2f;
                // döşenebilir gürültü: sinüslerin toplamı
                float a = 0.5f + 0.25f * Mathf.Sin(u * 2f + Mathf.Cos(v * 3f)) + 0.25f * Mathf.Cos(v * 2f + Mathf.Sin(u * 3f));
                a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.95f, a));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        var go = new GameObject("NightMist");
        mist = go.AddComponent<SpriteRenderer>();
        mist.sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / 20f, 0, SpriteMeshType.FullRect);
        mist.drawMode = SpriteDrawMode.Tiled;
        mist.size = new Vector2(80f, 60f);
        mist.sharedMaterial = Mats.Unlit;
        mist.sortingOrder = 55;
        mist.color = new Color(0.75f, 0.82f, 1f, 0f);
    }

    // ---------------- Hasar kenar parlaması ----------------
    void BuildVignette()
    {
        var canvas = UIBuild.GetCanvas();
        int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 0.8f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.78f, 1.3f, d))));
            }
        tex.Apply();
        vignette = UIBuild.Image("HurtVignette", canvas.transform, new Color(0.6f, 0f, 0f, 0f));
        vignette.sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        UIBuild.Stretch(vignette.rectTransform, Vector2.zero, Vector2.zero);
        vignette.transform.SetAsLastSibling();
    }

    void OnPlayerChanged(float current, float max)
    {
        if (current < playerLast - 0.5f)
        {
            float hit = (playerLast - current) / Mathf.Max(1f, max);
            vignetteA = Mathf.Clamp(vignetteA + 0.2f + hit * 1.5f, 0f, 0.5f);
        }
        playerLast = current;
    }

    void LateUpdate()
    {
        if (cam == null) cam = Camera.main;
        if (mist != null && cam != null)
        {
            Vector2 c = cam.transform.position;
            float t = Time.time * 0.25f;
            // dünyaya sabit desen, kamerayla birlikte döşeme kaydırılır
            float ox = Mathf.Repeat(t - c.x, 20f), oy = Mathf.Repeat(t * 0.3f - c.y, 20f);
            mist.transform.position = new Vector3(c.x + ox - 10f, c.y + oy - 10f, 0f);
            float a = 0.13f * Atmosphere.Night;
            mist.color = DayNight.BloodMoonActive ? new Color(1f, 0.45f, 0.45f, a * 1.3f) : new Color(0.75f, 0.82f, 1f, a);
        }
        if (vignette != null)
        {
            float low = 0f;
            if (playerHealth != null && !playerHealth.IsDead && playerHealth.Current < playerHealth.maxHealth * 0.3f)
                low = 0.14f + 0.06f * Mathf.Sin(Time.time * 5f);   // can azken nabız gibi
            vignetteA = Mathf.MoveTowards(vignetteA, 0f, Time.unscaledDeltaTime * 1.2f);
            vignette.color = new Color(0.6f, 0f, 0f, Mathf.Max(vignetteA, low));
        }
    }

    // ---------------- Periyodik tarama: gece ışıkları, pencere animasyonu ----------------
    IEnumerator Scan()
    {
        var wait = new WaitForSecondsRealtime(1f);
        while (true)
        {
            if (castle) NightLights();
            AttachUiPop();
            yield return wait;
        }
    }

    void NightLights()
    {
        // Ev pencereleri: CastleExtras'ın kapı noktasına göre (ev görseli CastleTarget'ta değil)
        if (GameObject.Find("WindowGlowL") == null)
        {
            var ce = FindFirstObjectByType<CastleExtras>();
            var prop = ce != null ? typeof(CastleExtras).GetProperty("Door", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance) : null;
            if (prop != null)
            {
                var door = (Vector2)prop.GetValue(ce);
                if (door != Vector2.zero)
                {
                    var root = new GameObject("HouseGlows").transform;
                    AddGlow(root, "WindowGlowL", door + new Vector2(-0.95f, 0.15f), 2.6f, 1f, new Color(1f, 0.75f, 0.4f));
                    AddGlow(root, "WindowGlowR", door + new Vector2(1.0f, 0.15f), 2.6f, 1f, new Color(1f, 0.75f, 0.4f));
                }
            }
        }
        var forge = GameObject.Find("Demirhane");
        if (forge != null && forge.transform.Find("ForgeGlow") == null)
            AddGlow(forge.transform, "ForgeGlow", new Vector2(0f, -0.6f), 5f, 1.4f, new Color(1f, 0.5f, 0.2f));
        foreach (var id in new[] { "farmer", "hunter", "healer" })
        {
            var npc = GameObject.Find("Npc_" + id);
            if (npc != null && npc.transform.Find("StallGlow") == null)
                AddGlow(npc.transform, "StallGlow", new Vector2(0f, -0.4f), 3.5f, 1f, id == "healer" ? new Color(0.75f, 0.9f, 1f) : new Color(1f, 0.72f, 0.4f));
        }
    }

    static void AddGlow(Transform parent, string name, Vector2 offset, float radius, float intensity, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = offset;
        // ölçekli ebeveynlerde ışık yarıçapı bozulmasın
        var ls = parent.lossyScale;
        go.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, ls.x), 1f / Mathf.Max(0.01f, ls.y), 1f);
        var t = go.AddComponent<TorchLight>();
        t.radius = radius; t.intensity = intensity; t.color = color; t.dayFactor = 0.05f; t.showFlame = false; t.flicker = 0.12f;
    }

    static readonly string[] PopNames = { "TipPanel", "DialoguePanel", "SlotPanel", "SettingsPanel", "HelpPanel" };   // MainPanel'in saydamlığını MenuFx yönetir

    static void AttachUiPop()
    {
        foreach (var rt in FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
        {
            string n = rt.name;
            bool want = n.EndsWith("Window") || System.Array.IndexOf(PopNames, n) >= 0;
            if (!want || rt.GetComponent<UiPop>() != null) continue;
            rt.gameObject.AddComponent<UiPop>();
        }
    }
}

// Pencere açılış animasyonu: hafif büyüme + saydamlıktan gelme; arkasına yumuşak gölge
public class UiPop : MonoBehaviour
{
    CanvasGroup group;
    float t = 1f;
    const float Dur = 0.14f;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        var img = GetComponent<Image>();
        if (img != null && GetComponent<Shadow>() == null)
        {
            var sh = gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
            sh.effectDistance = new Vector2(7f, -7f);
        }
    }

    void OnEnable() { t = 0f; Apply(); }

    void Update()
    {
        if (t >= 1f) return;
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / Dur);
        Apply();
    }

    void Apply()
    {
        float k = 1f - (1f - t) * (1f - t);   // ease-out
        transform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, k);
        if (group != null) group.alpha = Mathf.Lerp(0f, 1f, k);
    }
}
