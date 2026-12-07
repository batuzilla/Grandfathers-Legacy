using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Güneybatı ayı ormanındaki açıklık: Yaşlı Boz'un ini.
// Oyuncu yaklaşınca dev ayı yuvadan çıkar (yere vurma + yarı canda yavru çağırma).
// Yenilince yuva kapanır ve önünde ödül sandığı belirir. Tek seferlik (kayda dahil: QuestsDone).
public class ElderBearLair : MonoBehaviour
{
    public static readonly Vector2 DenPos = new Vector2(-39f, -21.6f);
    public static readonly Vector2 ChestPos = new Vector2(-39f, -24.4f);
    const string DeadFlag = "elder_bear_dead";
    const string ChestFlag = "elder_chest";
    public const string BossName = "Yaşlı Boz";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name != "SampleScene" || FindFirstObjectByType<ElderBearLair>() != null) return;
        new GameObject("ElderBearLair").AddComponent<ElderBearLair>();
    }

    SpriteRenderer den, eyes;
    Transform player;
    Enemy boss;
    bool spawned;
    GameObject chest;
    Text prompt;
    Camera cam;

    void Start()
    {
        transform.position = DenPos;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;

        den = new GameObject("Den").AddComponent<SpriteRenderer>();
        den.transform.SetParent(transform, false);
        den.sprite = SkillAssets.Get<Sprite>(Dead ? "den/closed" : "den/open");
        den.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 2;
        BuildingParts.Obstacle(den.gameObject);
        var col = den.gameObject.AddComponent<BoxCollider2D>();
        col.size = new Vector2(3f, 1.1f);
        col.offset = new Vector2(0f, -0.55f);

        if (!Dead)
        {
            eyes = new GameObject("Eyes").AddComponent<SpriteRenderer>();
            eyes.transform.SetParent(transform, false);
            eyes.transform.localPosition = new Vector3(0f, -0.55f, 0f);
            eyes.sprite = SkillAssets.Get<Sprite>("den/eyes");
            eyes.sortingOrder = 30;
            eyes.sharedMaterial = Mats.Unlit;
        }

        var canvas = UIBuild.GetCanvas();
        prompt = UIBuild.BodyText("ChestPrompt", canvas.transform, 22, Color.white, TextAnchor.MiddleCenter);
        prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
        prompt.gameObject.AddComponent<Outline>().effectColor = Color.black;
        prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = Vector2.zero;
        prompt.rectTransform.sizeDelta = new Vector2(400f, 36f);
        prompt.text = "[E] Sandığı aç";
        prompt.enabled = false;

        if (Dead && !GameState.QuestsDone.Contains(ChestFlag)) SpawnChest();
        Pathfinder.Rebuild();
    }

    static bool Dead => GameState.QuestsDone.Contains(DeadFlag);

    void Update()
    {
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) player = p.transform; return; }

        // gözler kırpışsın
        if (eyes != null) eyes.color = new Color(1f, 1f, 1f, Mathf.PingPong(Time.time * 0.8f, 1f) > 0.08f ? 1f : 0f);

        if (!Dead && !spawned && GameState.IntroDone && !DialogueUI.Showing && Vector2.Distance(player.position, DenPos) < 8.5f)
            SpawnBoss();

        UpdateChest();
    }

    // ---------------- Boss ----------------
    void SpawnBoss()
    {
        var spawner = FindFirstObjectByType<WaveSpawner>();
        if (spawner == null || spawner.enemyPrefab == null) return;
        spawned = true;
        if (eyes != null) eyes.enabled = false;

        boss = Instantiate(spawner.enemyPrefab, DenPos + Vector2.down * 1.6f, Quaternion.identity);
        boss.name = BossName;
        boss.castleTarget = null;
        boss.wanderRadius = 4f;
        boss.detectRange = 11f;
        boss.transform.localScale *= 1.75f;
        boss.attackDamage *= 2.2f;
        boss.moveSpeed *= 0.95f;
        boss.knockbackResist = 0.85f;
        var v = boss.gameObject.AddComponent<EnemyVariant>();
        v.hpMul = Difficulty.Pick(6f, 8f, 10f);
        v.tint = new Color(0.62f, 0.45f, 0.36f);
        boss.gameObject.AddComponent<ElderBearBrain>();

        var hp = boss.GetComponent<Health>();
        hp.OnDied += OnBossDied;
        GameFx.Shake(0.35f);
        GameFx.Smoke(DenPos + Vector2.down, 1.4f);
        Sfx.Play("roar", 1f, 0.5f);
        Notice.Show(BossName + " uyandı! İninin önünde dikkatli ol.", 3.5f);
        FloatingText.Spawn(DenPos + Vector2.up * 0.6f, BossName.ToUpperInvariant(), new Color(1f, 0.55f, 0.35f), 70);
    }

    void OnBossDied()
    {
        GameState.QuestsDone.Add(DeadFlag);
        Progression.AddXp(160);
        den.sprite = SkillAssets.Get<Sprite>("den/closed");
        GameFx.Shake(0.4f);
        GameFx.Smoke(DenPos, 1.6f);
        Notice.Show(BossName + " yenildi! İninin önünde bir sandık var.", 4f);
        SpawnChest();
        SaveSystem.Save();
    }

    // ---------------- Sandık ----------------
    void SpawnChest()
    {
        chest = new GameObject("ElderChest");
        chest.transform.position = ChestPos;
        var sr = chest.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>("Build/Chest");
        chest.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 2;
        GameFx.HitSpark(ChestPos, 0.6f);
    }

    void UpdateChest()
    {
        if (chest == null || prompt == null) { if (prompt != null) prompt.enabled = false; return; }
        chest.transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.time * 4f));
        bool near = Vector2.Distance(player.position, ChestPos) < 1.6f && Time.timeScale > 0f && !UIBlock.Active && !DialogueUI.Showing;
        prompt.enabled = near;
        if (!near) return;
        Vector2 sp = cam.WorldToScreenPoint(ChestPos + Vector2.up * 0.9f);
        float scale = prompt.canvas != null ? prompt.canvas.scaleFactor : 1f;
        prompt.rectTransform.anchoredPosition = sp / scale;
        if (!Input.GetKeyDown(Keybinds.Interact)) return;

        int gold = Mathf.RoundToInt(120 * Difficulty.Loot);
        Coin.Add(gold);
        Bag.Add("iron", 4);
        Bag.Add("hide", 6);
        Bag.Add("potion", 2);
        GameState.QuestsDone.Add(ChestFlag);
        FloatingText.Spawn(ChestPos + Vector2.up, "+" + gold + " altın, 4 demir, 6 deri, 2 iksir", new Color(1f, 0.9f, 0.5f), 50);
        GameFx.HitSpark(ChestPos, 0.8f);
        Sfx.Play("chest");
        Destroy(chest);
        chest = null;
        prompt.enabled = false;
        SaveSystem.Save();
    }

    void OnDestroy() { if (prompt != null) Destroy(prompt.gameObject); }
}

// Yaşlı Boz'un ek yetenekleri: yere vurma (işaretli alan) ve yarı canda yavru çağırma
public class ElderBearBrain : MonoBehaviour
{
    Enemy me;
    Health hp;
    Transform player;
    float slamAt;
    bool summoned;

    void Start()
    {
        me = GetComponent<Enemy>();
        hp = GetComponent<Health>();
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        slamAt = Time.time + 5f;
    }

    void Update()
    {
        if (me == null || me.IsDead || player == null) return;
        float d = Vector2.Distance(player.position, transform.position);

        if (!summoned && hp != null && hp.Current < hp.maxHealth * 0.5f)
        {
            summoned = true;
            StartCoroutine(Summon());
        }
        if (Time.time >= slamAt && d < 6f && !EnemyStatus.IsStunned(me))
        {
            slamAt = Time.time + Difficulty.Pick(9f, 7f, 5.5f);
            StartCoroutine(Slam(player.position));
        }
    }

    IEnumerator Slam(Vector2 at)
    {
        // uyarı halkası
        var ring = new GameObject("SlamWarn");
        ring.transform.position = at;
        var sr = ring.AddComponent<SpriteRenderer>();
        sr.sprite = Circle();
        sr.color = new Color(1f, 0.25f, 0.15f, 0.25f);
        sr.sortingOrder = -1;
        const float radius = 1.8f;
        ring.transform.localScale = Vector3.one * radius * 2f;
        float t = 0f;
        while (t < 0.9f)
        {
            t += Time.deltaTime;
            sr.color = new Color(1f, 0.25f, 0.15f, 0.2f + 0.3f * Mathf.PingPong(t * 6f, 1f));
            yield return null;
        }
        Destroy(ring);
        if (me == null || me.IsDead) yield break;
        GameFx.Shake(0.35f);
        GameFx.Smoke(at, 1.4f);
        Sfx.PlayAt("slam", at, 14f, 0.9f, 0.8f);
        if (player != null && Vector2.Distance(player.position, at) < radius)
        {
            var ph = player.GetComponent<Health>();
            if (ph != null) ph.TakeDamage(22f);
        }
    }

    IEnumerator Summon()
    {
        Notice.Show(ElderBearLair.BossName + " kükredi: yavrular geliyor!", 2.5f);
        Sfx.Play("roar", 1f, 0.7f);
        GameFx.Shake(0.3f);
        var spawner = FindFirstObjectByType<WaveSpawner>();
        if (spawner == null || spawner.enemyPrefab == null) yield break;
        int n = Difficulty.Pick(1, 2, 3);
        for (int i = 0; i < n; i++)
        {
            var e = Instantiate(spawner.enemyPrefab, (Vector2)transform.position + Random.insideUnitCircle.normalized * 1.5f, Quaternion.identity);
            e.castleTarget = null;
            e.wanderRadius = 4f;
            e.detectRange = 10f;
            e.transform.localScale *= 0.7f;
            e.moveSpeed *= 1.4f;
            e.attackDamage *= 0.6f;
            var v = e.gameObject.AddComponent<EnemyVariant>();
            v.hpMul = 0.5f; v.tint = new Color(1f, 0.9f, 0.7f);
            GameFx.Smoke(e.transform.position, 0.7f);
            yield return new WaitForSeconds(0.3f);
        }
    }

    static Sprite circle;
    static Sprite Circle()
    {
        if (circle != null) return circle;
        int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = d > 1f ? 0f : d > 0.88f ? 1f : 0.45f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return circle;
    }
}
