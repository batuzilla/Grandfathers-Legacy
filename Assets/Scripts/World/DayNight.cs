using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Gece-gündüz döngüsü (kale sahnesi). Her BloodMoonEvery günde bir gece Kanlı Ay doğar:
// her seferinde daha kalabalık, daha güçlü bir sürü ve yeni yetenekleri olan bir boss gelir.
// Kanlı Ay temizlenene kadar sabah olmaz.
// Boss isimleri ve bildirim metinleri yapay zekayla yazıldı (oyun sonu listesine girecek).
public class DayNight : MonoBehaviour
{
    public static DayNight Instance;
    public const int BloodMoonEvery = 5;
    public float dayLength = 300f;          // bir tam gün (sn)
    public UnityEngine.Rendering.Universal.Light2D globalLight;
    public WaveSpawner spawner;

    public static bool BloodMoonActive { get; private set; }
    public static bool IsNight => GameClock.IsNight;

    Text clock;
    UnityEngine.Rendering.Universal.Light2D playerLight;
    Image redVeil;
    float baseIntensity = 1f;
    Color baseColor = Color.white;
    readonly List<Enemy> horde = new List<Enemy>();
    Enemy boss;
    int bloodIndex;

    void Awake() { Instance = this; }

    void Start()
    {
        if (globalLight == null) globalLight = FindFirstObjectByType<UnityEngine.Rendering.Universal.Light2D>();
        if (spawner == null) spawner = FindFirstObjectByType<WaveSpawner>();
        if (globalLight != null) { baseIntensity = globalLight.intensity; baseColor = globalLight.color; }
        var pl = GameObject.FindGameObjectWithTag("Player");
        if (pl != null)
        {
            var lg = new GameObject("NightLight");
            lg.transform.SetParent(pl.transform, false);
            playerLight = lg.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            playerLight.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            playerLight.pointLightOuterRadius = 6f;
            playerLight.pointLightInnerRadius = 1.5f;
            playerLight.color = new Color(1f, 0.85f, 0.65f);
            playerLight.intensity = 0f;
        }
        BloodMoonActive = false;

        var canvas = UIBuild.GetCanvas();   // saat artık GameClock'ta (her sahnede)

        redVeil = UIBuild.Image("BloodVeil", canvas.transform, new Color(0.6f, 0f, 0f, 0f));
        redVeil.raycastTarget = false;
        UIBuild.Stretch(redVeil.rectTransform, Vector2.zero, Vector2.zero);
        redVeil.transform.SetAsFirstSibling();
    }

    void OnDestroy() { if (Instance == this) Instance = null; BloodMoonActive = false; }

    bool Ticking => GameState.IntroDone && spawner != null && spawner.Started && !spawner.HoldWaves && !DialogueUI.Showing;
    bool hordeDone;

    void Update()
    {
        // Saat GameClock'ta işler. Kanlı Ay gecesi (her 5. gün) 20:00'de, oyuncu kaledeyse doğar.
        if (Ticking && !BloodMoonActive && GameClock.IsNight && GameClock.BloodTonight && !GameClock.Sleeping) StartCoroutine(BloodMoon());
        if (BloodMoonActive) CheckBloodMoon();
        ApplyLight();
    }

    static int DaysToBlood()
    {
        int r = GameState.Day % BloodMoonEvery;
        return r == 0 ? 0 : BloodMoonEvery - r;
    }

    void OnNightfall()
    {
        if (GameState.Day % BloodMoonEvery == 0) StartCoroutine(BloodMoon());
        else Notice.Show("Gece çöktü. Ayılar karanlıkta daha cesur olur.");
    }

    // ---------------- Işık ----------------
    // Karanlık (0 gündüz, 1 gece). Işığı Atmosphere uygular (Kanlı Ay'da kızıl).
    public static float Darkness { get { return GameClock.Darkness; } }

    void ApplyLight()
    {
        float t = GameState.DayTime;
        float d;
        if (t < 0.66f) d = 0f;
        else if (t < 0.8f) d = Mathf.SmoothStep(0f, 1f, (t - 0.66f) / 0.14f);
        else if (t < 0.94f) d = 1f;
        else d = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.94f) / 0.06f);
        if (playerLight != null) playerLight.intensity = Atmosphere.Night * 0.6f;
        if (redVeil != null)
        {
            float a = BloodMoonActive ? 0.08f + 0.05f * Mathf.Sin(Time.time * 2f) : 0f;
            redVeil.color = new Color(0.6f, 0f, 0f, Mathf.MoveTowards(redVeil.color.a, a, Time.deltaTime * 0.2f));
        }
    }

    void UpdateClock()
    {
        if (clock == null) return;
        clock.enabled = Ticking || BloodMoonActive;
        float t = GameState.DayTime;
        string phase = t < 0.66f ? "Gündüz" : t < 0.76f ? "Akşam" : t < 0.94f ? "Gece" : "Şafak";
        int d = DaysToBlood();
        string blood = BloodMoonActive ? "<color=#ff6060>KANLI AY! Sürüyü ve lideri yok et</color>"
            : d == 0 ? "<color=#ff8080>Bu gece Kanlı Ay!</color>"
            : "<size=18>Kanlı Ay'a " + d + " gün</size>";
        clock.text = "Gün " + GameState.Day + " · " + phase + "\n" + blood;
    }

    // ---------------- Kanlı Ay ----------------
    static readonly string[] BossNames = { "Kızıl Pençe", "Kan Ana", "Kara Diş", "Kanlı Ay Kralı" };
    public static string BossName(int index) { return BossNames[Mathf.Clamp(index - 1, 0, BossNames.Length - 1)] + (index > BossNames.Length ? " " + index : ""); }

    IEnumerator BloodMoon()
    {
        BloodMoonActive = true;
        hordeDone = false;
        bloodIndex = GameState.BloodMoons + 1;
        if (spawner != null) spawner.HoldWaves = true;
        GameFx.Shake(0.25f);
        Sfx.Play("alert", 1f);
        AudioManager.Instance.PlayMusic(Sfx.Clip("music_bloodmoon"));
        Notice.Show("KANLI AY DOĞDU! (" + bloodIndex + ". kez) " + BossName(bloodIndex) + " sürüsüyle geliyor!", 5f);
        yield return new WaitForSeconds(4f);

        horde.Clear();
        int count = Mathf.RoundToInt((10 + 6 * bloodIndex) * Difficulty.EnemyCount);
        float hpMul = 1f + 0.2f * bloodIndex;
        var pts = spawner.spawnPoints;
        for (int i = 0; i < count; i++)
        {
            var e = SpawnBlood(spawner.enemyPrefab, pts[Random.Range(0, pts.Length)].position, hpMul, 1f + 0.05f * bloodIndex, 1f);
            if (i == count / 2 && spawner.bossPrefab != null)
            {
                boss = SpawnBlood(spawner.bossPrefab, pts[Random.Range(0, pts.Length)].position, 1f + 0.6f * (bloodIndex - 1), 1f, 1.25f);
                BloodBossLook.Apply(boss, bloodIndex);
                var bb = boss.gameObject.AddComponent<BloodBoss>();
                bb.index = bloodIndex;
                bb.spawner = spawner;
            }
            yield return new WaitForSeconds(Mathf.Max(0.35f, 1.1f - 0.1f * bloodIndex));
        }
        hordeDone = true;
    }

    Enemy SpawnBlood(Enemy prefab, Vector2 pos, float hpMul, float speedMul, float scale)
    {
        var e = Instantiate(prefab, pos + Random.insideUnitCircle * 1.2f, Quaternion.identity);
        e.castleTarget = spawner.target;
        e.moveSpeed *= speedMul;
        e.attackDamage *= 1f + 0.1f * bloodIndex;
        if (scale != 1f) e.transform.localScale *= scale;
        e.gameObject.AddComponent<BloodTint>().hpMul = hpMul;
        horde.Add(e);
        return e;
    }

    void CheckBloodMoon()
    {
        horde.RemoveAll(x => x == null || x.IsDead);
        if (horde.Count > 0 || (boss != null && !boss.IsDead)) return;
        if (!hordeDone) return;   // hepsi daha doğmadı
        BloodMoonActive = false;
        GameState.BloodMoons = bloodIndex;
        if (spawner != null) spawner.HoldWaves = false;
        int gold = 120 * bloodIndex;
        Coin.Add(gold);
        Bag.Add("iron", 3 * bloodIndex);
        Progression.BossDefeated("bloodmoon_" + bloodIndex);
        Sfx.Play("success");
        if (GameAudio.Instance != null) AudioManager.Instance.PlayMusic(GameAudio.Instance.peacefulMusic);
        Notice.Show("Kanlı Ay'ı atlattın! +" + gold + " altın, +" + (3 * bloodIndex) + " demir, +1 yetenek puanı. Bir sonraki daha zor olacak...", 6f);
    }
}

// Kanlı Ay düşmanı: kızıl renk, can çarpanı (Enemy kendi Start'ını yaptıktan sonra uygulanır)
public class BloodTint : MonoBehaviour
{
    public float hpMul = 1f;
    IEnumerator Start()
    {
        yield return null;
        var h = GetComponent<Health>();
        if (h != null && hpMul != 1f) { h.SetMax(h.maxHealth * hpMul); h.Heal(h.maxHealth); }
    }
    SpriteRenderer[] srs;
    void LateUpdate()
    {
        if (srs == null) srs = GetComponentsInChildren<SpriteRenderer>();
        foreach (var sr in srs)
            if (sr != null)
            if (sr.color == Color.white) sr.color = new Color(1f, 0.55f, 0.55f);
    }
}

// Kanlı Ay lideri: her Kanlı Ay'da bir yetenek daha açılır.
// 1: Kükreme  2: + Yavru çağırma  3: + Hücum  4+: + Kan iyileşmesi, daha kısa bekleme
public class BloodBoss : MonoBehaviour
{
    public int index = 1;
    public WaveSpawner spawner;

    Enemy enemy;
    Health health;
    Transform player;
    float roarAt, summonAt, chargeAt, chargeEnd;
    bool healed;
    Vector2 chargeDir;

    float Cd(float baseCd) { return Mathf.Max(baseCd * 0.5f, baseCd - 0.6f * (index - 1)); }

    void Start()
    {
        enemy = GetComponent<Enemy>();
        health = GetComponent<Health>();
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        enemy.knockbackResist = Mathf.Max(enemy.knockbackResist, 0.85f);
        roarAt = Time.time + 5f;
        summonAt = Time.time + 8f;
        chargeAt = Time.time + 6f;
        FloatingText.Spawn((Vector2)transform.position + Vector2.up * 2f, DayNight.BossName(index).ToUpperInvariant(), new Color(1f, 0.3f, 0.3f), 60);
        Sfx.Play("roar", 1f, 0.5f);
    }

    void Update()
    {
        if (enemy == null || enemy.IsDead || player == null) return;
        Vector2 me = transform.position;
        float dist = Vector2.Distance(me, player.position);

        if (Time.time >= roarAt && dist < 9f) Roar(me, dist);
        if (index >= 2 && Time.time >= summonAt) Summon(me);
        if (index >= 3 && Time.time >= chargeAt && dist < 8f && dist > 1.5f)
        {
            chargeAt = Time.time + Cd(8f);
            chargeDir = ((Vector2)player.position - me).normalized;
            chargeEnd = Time.time + 0.55f;
            FloatingText.Spawn(me + Vector2.up * 1.6f, "HÜCUM!", new Color(1f, 0.4f, 0.3f), 48);
            enemy.Knockback(chargeDir * 15f, 0.55f);
        }
        if (Time.time < chargeEnd)
        {
            if (Time.frameCount % 3 == 0) GameFx.Smoke(me, 0.5f);
            if (dist < 1.3f)
            {
                chargeEnd = 0f;
                var ph = player.GetComponent<Health>();
                if (ph != null) ph.TakeDamage(18f + 6f * index);
                var rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.position += chargeDir * 1.2f;
                GameFx.Shake(0.2f);
            }
        }
        if (index >= 4 && !healed && health.Current < health.maxHealth * 0.5f)
        {
            healed = true;
            health.Heal(health.maxHealth * 0.25f);
            FloatingText.Spawn(me + Vector2.up * 1.6f, "KAN İYİLEŞMESİ", new Color(1f, 0.2f, 0.3f), 48);
            GameFx.Explosion(me, 1.2f);
        }
    }

    void Roar(Vector2 me, float dist)
    {
        roarAt = Time.time + Cd(9f);
        FloatingText.Spawn(me + Vector2.up * 1.6f, "KÜKREME!", new Color(1f, 0.3f, 0.3f), 52);
        Sfx.PlayAt("roar", me, 16f, 1f, 0.55f);
        GameFx.Shake(0.15f);
        GameFx.Explosion(me, 0.9f);
        if (dist < 4f)
        {
            var ph = player.GetComponent<Health>();
            if (ph != null) ph.TakeDamage(8f + 4f * index);
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.position += ((Vector2)player.position - me).normalized * 1.5f;
        }
        foreach (var e in Enemy.All)
            if (e != null && e != enemy && !e.IsDead && Vector2.Distance(e.transform.position, me) < 6f)
                e.Knockback(((Vector2)player.position - (Vector2)e.transform.position).normalized * 4f, 0.25f);
    }

    void Summon(Vector2 me)
    {
        summonAt = Time.time + Cd(12f);
        if (spawner == null || spawner.enemyPrefab == null) return;
        int n = 2 + index / 2;
        FloatingText.Spawn(me + Vector2.up * 1.6f, "YAVRULAR!", new Color(1f, 0.5f, 0.4f), 48);
        Sfx.PlayAt("roar", me, 16f, 0.8f, 0.75f);
        for (int i = 0; i < n; i++)
        {
            var cub = Instantiate(spawner.enemyPrefab, me + Random.insideUnitCircle * 1.5f, Quaternion.identity);
            cub.castleTarget = spawner.target;
            cub.transform.localScale *= 0.7f;
            cub.moveSpeed *= 1.3f;
            cub.attackDamage *= 0.6f;
            cub.gameObject.AddComponent<BloodTint>().hpMul = 0.45f;
            GameFx.Smoke(cub.transform.position, 0.6f);
        }
    }
}

// Her Kanlı Ay boss'una kendi görünümü (Ninja Adventure boss sheet'leri, SkillAssets: bloodboss/N/...)
public static class BloodBossLook
{
    // index: cell, fps, ölçek, renk (beyaz değilse kızıl boyama yerine bu kullanılır)
    static readonly int[] Cells = { 60, 40, 50, 82 };
    static readonly float[] Fps = { 8f, 8f, 8f, 9f };
    static readonly float[] Scales = { 1.05f, 1.5f, 1.3f, 0.95f };
    static readonly Color[] Tints = { new Color(1f, 0.6f, 0.55f), new Color(1f, 0.55f, 0.6f), new Color(0.5f, 0.42f, 0.5f), Color.white };

    public static void Apply(Enemy boss, int index)
    {
        if (boss == null) return;
        int i = Mathf.Clamp(index - 1, 0, Cells.Length - 1);
        string k = "bloodboss/" + (i + 1) + "/";
        var walk = SkillAssets.Get<Texture2D>(k + "walk");
        if (walk == null) return;
        var anim = boss.GetComponent<BossAnimator>();
        if (anim == null) return;
        anim.Configure(walk, SkillAssets.Get<Texture2D>(k + "idle"), SkillAssets.Get<Texture2D>(k + "hit"), Cells[i], Fps[i]);
        boss.transform.localScale = Vector3.one * Scales[i] * (1f + 0.05f * Mathf.Max(0, index - 4));
        var sr = boss.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = Tints[i];   // beyaz değilse BloodTint üzerine boyamaz
        boss.name = DayNight.BossName(index);
    }

    public static Sprite Face(int index)
    {
        int i = Mathf.Clamp(index - 1, 0, Cells.Length - 1);
        return SkillAssets.Get<Sprite>("bloodboss/" + (i + 1) + "/face");
    }
}
