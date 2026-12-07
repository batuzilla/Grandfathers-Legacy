using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Kar Kralı: kar dünyasının kuzeyindeki tahtta bekleyen boss (5 yetenek + yarı canda 2. evre).
//  1) Buz Mızrakları   2) Donduran Nefes (ısıyı düşürür)   3) Buz Sütunları   4) Kar Fırtınası   5) Kurt Çağırma
//  2. evre: Buz Zırhı (kısa süre %60 az hasar), bekleme süreleri kısalır.
// Yenilince: GameState.ClearedWorlds'e "west" (yuvanın kalkanı düşer), yetenek puanı (BossAnimator), taht sandığı.
// Metinler yapay zekayla yazıldı (oyun sonundaki listeye girecek).
public class SnowKingArena : MonoBehaviour
{
    public const string WorldId = "west";
    public const string BossName = "Kar Kralı";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name != SnowWorldLife.Scene || FindFirstObjectByType<SnowKingArena>() != null) return;
        new GameObject("SnowKingArena").AddComponent<SnowKingArena>();
    }

    Vector2 center;
    Transform player;
    bool started;
    Enemy boss;

    static readonly string[] Lines =
    {
        "K:Sıcak kanlı bir yaratık... Tahtıma kadar gelmeye nasıl cüret edersin?",
        "B:Ayıları senin diyarın besliyor. Dedemin topraklarına saldırıyorlar!",
        "K:Bu yuva benim kapım. Kış bir gün senin dünyanı da saracak.",
        "B:O gün gelmeyecek. Kapını kapatmaya geldim!",
        "K:O halde buzun içinde sonsuza dek uyu!",
    };

    void Start()
    {
        var z = GameObject.Find("Zone_Kar Kralının Tahtı");
        center = z != null ? (Vector2)z.transform.position : new Vector2(0.5f, 154.5f);
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        if (GameState.ClearedWorlds.Contains(WorldId))
        {
            if (!GameState.QuestsDone.Contains("chest_snow_throne")) SpawnChest();
            enabled = false;
        }
    }

    void Update()
    {
        if (started) return;
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) player = p.transform; return; }
        if (Vector2.Distance(player.position, center) < 11f && !DialogueUI.Showing && Time.timeScale > 0f)
        {
            started = true;
            StartCoroutine(Begin());
        }
    }

    IEnumerator Begin()
    {
        var controller = player.GetComponent<PlayerController>();
        var body = player.GetComponent<Rigidbody2D>();
        /* diyalogda oyuncu yürüyebilir */
        if (body != null) body.linearVelocity = Vector2.zero;

        Sfx.Play("alert");
        AudioManager.Instance.PlayMusic(Sfx.Clip("music_bloodmoon"));
        GameFx.Shake(0.3f);

        var dialogue = FindFirstObjectByType<DialogueUI>();
        if (dialogue == null) dialogue = new GameObject("DialogueUI").AddComponent<DialogueUI>();
        var face = SkillAssets.Get<Sprite>("snowking/face");
        foreach (var l in Lines)
        {
            bool me = l.StartsWith("B:");
            yield return dialogue.ShowLine(me ? DialogueUI.PlayerSpeaker : BossName, me ? null : face, l.Substring(2));
        }
        dialogue.Hide();
        if (controller != null) controller.enabled = true;
        SpawnBoss();
    }

    void SpawnBoss()
    {
        var go = SkillAssets.Get<GameObject>("prefab/boss");
        var prefab = go != null ? go.GetComponent<Enemy>() : null;
        if (prefab == null) return;
        boss = Instantiate(prefab, center + Vector2.up * 2f, Quaternion.identity);
        boss.name = BossName;
        boss.castleTarget = null;
        boss.wanderRadius = 0f;
        boss.detectRange = 40f;
        boss.moveSpeed *= 0.7f;
        var anim = boss.GetComponent<BossAnimator>();
        if (anim != null)
        {
            var idle = SkillAssets.Get<Texture2D>("snowking/idle");
            anim.Configure(idle, idle, SkillAssets.Get<Texture2D>("snowking/hit"), 50, 7f);
        }
        boss.transform.localScale = Vector3.one * 1.9f;
        var sr = boss.GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = new Color(0.78f, 0.9f, 1f);
        var v = boss.gameObject.AddComponent<EnemyVariant>();
        v.hpMul = Difficulty.Pick(3f, 4f, 5.5f);
        v.tint = new Color(0.78f, 0.9f, 1f);
        boss.gameObject.AddComponent<SnowKingBrain>();

        var glow = new GameObject("KingGlow");
        glow.transform.SetParent(boss.transform, false);
        var t = glow.AddComponent<TorchLight>();
        t.radius = 5f; t.intensity = 1.2f; t.color = new Color(0.55f, 0.85f, 1f); t.dayFactor = 0.6f; t.showFlame = false;

        var smallBar = boss.GetComponent<HealthBar>();
        if (smallBar != null) smallBar.enabled = false;   // üstteki büyük çubuk yeter (Start'ta kurulmasın)
        boss.GetComponent<Health>().OnDied += OnBossDied;
        BossBar.Show(boss.GetComponent<Health>(), BossName);
        FloatingText.Spawn((Vector2)boss.transform.position + Vector2.up * 2.5f, BossName.ToUpperInvariant(), new Color(0.6f, 0.9f, 1f), 70);
    }

    void OnBossDied()
    {
        GameState.ClearedWorlds.Add(WorldId);
        Sfx.Play("success");
        AudioManager.Instance.StopMusic();
        Notice.Show("KAR KRALI YENİLDİ! Batı yuvasının kalkanı düştü. Kaleye dön ve yuvayı kapat!", 7f);
        foreach (var e in Enemy.All.ToArray())
            if (e != null && !e.IsDead && e.name == "Kar Kurdu") e.GetComponent<Health>().TakeDamage(9999f);
        SpawnChest();
        SaveSystem.Save();
    }

    void SpawnChest()
    {
        LootChest.Create("snow_throne", center, "Kar Kralı'nın hazinesi", () =>
        {
            int g = Mathf.RoundToInt(300 * Difficulty.Loot);
            Coin.Add(g); Bag.Add("iron", 8); Bag.Add("potion", 3);
            return "+" + g + " altın, 8 demir, 3 iksir";
        });
    }
}

// Kar Kralı'nın yetenek döngüsü
public class SnowKingBrain : MonoBehaviour
{
    Enemy me;
    Health hp;
    Transform player;
    float nextSkill;
    int lastSkill = -1;
    bool phase2;
    float armorUntil;
    Image blizzard;

    void Start()
    {
        me = GetComponent<Enemy>();
        hp = GetComponent<Health>();
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        nextSkill = Time.time + 3f;
        me.knockbackResist = 0.95f;
    }

    float Cd(float baseCd) { return baseCd * (phase2 ? 0.65f : 1f) * Difficulty.Pick(1.25f, 1f, 0.85f); }

    void Update()
    {
        if (me == null || me.IsDead || player == null) return;

        if (!phase2 && hp.Current < hp.maxHealth * 0.5f)
        {
            phase2 = true;
            FloatingText.Spawn((Vector2)transform.position + Vector2.up * 2.5f, "BUZ ZIRHI!", new Color(0.6f, 0.9f, 1f), 60);
            Sfx.Play("roar", 1f, 0.6f);
            Armor(5f);
        }
        if (armorUntil > 0f && Time.time > armorUntil) { armorUntil = 0f; hp.incomingMul = 1f; }

        if (Time.time < nextSkill) return;
        int pick;
        do pick = Random.Range(0, 5); while (pick == lastSkill);
        lastSkill = pick;
        switch (pick)
        {
            case 0: StartCoroutine(Shards()); nextSkill = Time.time + Cd(5f); break;
            case 1: StartCoroutine(Breath()); nextSkill = Time.time + Cd(6f); break;
            case 2: StartCoroutine(Pillars()); nextSkill = Time.time + Cd(6.5f); break;
            case 3: StartCoroutine(Blizzard()); nextSkill = Time.time + Cd(9f); break;
            case 4: Wolves(); nextSkill = Time.time + Cd(10f); break;
        }
        if (phase2 && Random.value < 0.25f) Armor(4f);
    }

    void Armor(float seconds)
    {
        armorUntil = Time.time + seconds;
        hp.incomingMul = 0.4f;
        GameFx.HitSpark(transform.position, 1.2f);
    }

    void Say(string s) { FloatingText.Spawn((Vector2)transform.position + Vector2.up * 2.4f, s, new Color(0.65f, 0.9f, 1f), 55); }

    // 1) Buz Mızrakları: her yöne buz parçası
    IEnumerator Shards()
    {
        Say("BUZ MIZRAKLARI!");
        int waves = phase2 ? 2 : 1;
        for (int w = 0; w < waves; w++)
        {
            int n = phase2 ? 14 : 10;
            float off = Random.value * 360f;
            for (int i = 0; i < n; i++)
            {
                float a = (off + i * 360f / n) * Mathf.Deg2Rad;
                IceShard.Fire(transform.position, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 6.5f, 14f);
            }
            Sfx.Play("craft", 0.6f, 1.4f);
            yield return new WaitForSeconds(0.6f);
        }
    }

    // 2) Donduran Nefes: oyuncuya doğru koni, ısıyı düşürür
    IEnumerator Breath()
    {
        Say("DONDURAN NEFES!");
        Vector2 dir = ((Vector2)player.position - (Vector2)transform.position).normalized;
        yield return new WaitForSeconds(0.5f);
        for (int i = 0; i < 16; i++)
        {
            float spread = Random.Range(-25f, 25f) * Mathf.Deg2Rad;
            Vector2 d = new Vector2(dir.x * Mathf.Cos(spread) - dir.y * Mathf.Sin(spread), dir.x * Mathf.Sin(spread) + dir.y * Mathf.Cos(spread));
            IceShard.Fire(transform.position, d, Random.Range(5f, 8f), 6f, true);
            yield return new WaitForSeconds(0.05f);
        }
    }

    // 3) Buz Sütunları: oyuncunun çevresinde işaretli alanlar patlar
    IEnumerator Pillars()
    {
        Say("BUZ SÜTUNLARI!");
        int n = phase2 ? 5 : 3;
        var spots = new List<Vector2>();
        for (int i = 0; i < n; i++) spots.Add((Vector2)player.position + (i == 0 ? Vector2.zero : Random.insideUnitCircle * 3f));
        var marks = new List<GameObject>();
        foreach (var s in spots)
        {
            var m = new GameObject("PillarWarn");
            m.transform.position = s;
            var sr = m.AddComponent<SpriteRenderer>();
            sr.sprite = WorldPolish.Pixel;
            sr.color = new Color(0.5f, 0.85f, 1f, 0.35f);
            sr.sortingOrder = -1;
            m.transform.localScale = new Vector3(22f, 22f, 1f);
            m.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            marks.Add(m);
        }
        yield return new WaitForSeconds(1.1f);
        foreach (var m in marks) Destroy(m);
        foreach (var s in spots)
        {
            GameFx.Burst(s, new Color(0.7f, 0.92f, 1f), 12, 6f, 0.5f);
            GameFx.Smoke(s, 0.8f);
            if (player != null && Vector2.Distance(player.position, s) < 1.1f)
            {
                var ph = player.GetComponent<Health>();
                if (ph != null) ph.TakeDamage(20f);
            }
        }
        GameFx.Shake(0.25f);
        Sfx.Play("slam", 0.8f, 1.2f);
    }

    // 4) Kar Fırtınası: ekran beyazlar, soğuk hızla düşer
    IEnumerator Blizzard()
    {
        Say("KAR FIRTINASI!");
        if (blizzard == null)
        {
            blizzard = UIBuild.Image("Blizzard", UIBuild.GetCanvas().transform, new Color(0.92f, 0.96f, 1f, 0f));
            UIBuild.Stretch(blizzard.rectTransform, Vector2.zero, Vector2.zero);
        }
        float t = 0f, dur = 6f;
        while (t < dur && me != null && !me.IsDead)
        {
            t += Time.deltaTime;
            float a = Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI) * 0.45f;
            blizzard.color = new Color(0.92f, 0.96f, 1f, a);
            ColdClimate.Warmth = Mathf.Max(0f, ColdClimate.Warmth - 4f * Time.deltaTime * Difficulty.ColdDrain);
            if (Random.value < 0.1f && player != null)
                IceShard.Fire((Vector2)player.position + new Vector2(Random.Range(-7f, 7f), 6f), Vector2.down, 7f, 6f);
            yield return null;
        }
        if (blizzard != null) blizzard.color = new Color(1f, 1f, 1f, 0f);
    }

    // 5) Kurt Çağırma
    void Wolves()
    {
        Say("KURTLARIM, GELİN!");
        Sfx.Play("howl", 1f, 0.5f);
        var go = SkillAssets.Get<GameObject>("prefab/enemy");
        var prefab = go != null ? go.GetComponent<Enemy>() : null;
        if (prefab == null) return;
        int n = Difficulty.Pick(1, 2, 3) + (phase2 ? 1 : 0);
        for (int i = 0; i < n; i++)
        {
            var e = Instantiate(prefab, (Vector2)transform.position + Random.insideUnitCircle.normalized * 2.5f, Quaternion.identity);
            e.name = "Kar Kurdu";
            e.castleTarget = null;
            e.detectRange = 30f;
            e.moveSpeed *= 1.55f;
            e.attackDamage *= 0.65f;
            e.transform.localScale *= 0.85f;
            var anim = e.GetComponent<DirectionalSheetAnimator>();
            if (anim != null) anim.sheet = SkillAssets.Get<Texture2D>("wolf/sheet");
            e.gameObject.AddComponent<EnemyVariant>().hpMul = 0.5f;
            GameFx.Smoke(e.transform.position, 0.7f);
        }
    }

    void OnDestroy() { if (blizzard != null) Destroy(blizzard.gameObject); }
}

// Buz parçası mermisi: oyuncuya değerse hasar (soğuk: ısıyı da düşürür)
public class IceShard : MonoBehaviour
{
    Vector2 dir;
    float speed, damage, life = 3.2f;
    bool chill;
    Transform player;

    public static void Fire(Vector2 from, Vector2 dir, float speed, float damage, bool chill = false)
    {
        var go = new GameObject("IceShard");
        go.transform.position = from;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        go.transform.localScale = new Vector3(6f, 2f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = WorldPolish.Pixel;
        sr.sharedMaterial = Mats.Unlit;
        sr.color = chill ? new Color(0.85f, 0.95f, 1f, 0.85f) : new Color(0.55f, 0.85f, 1f);
        sr.sortingOrder = 25;
        var s = go.AddComponent<IceShard>();
        s.dir = dir.normalized; s.speed = speed; s.damage = damage; s.chill = chill;
    }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) { Destroy(gameObject); return; }
        transform.position += (Vector3)(dir * speed * Time.deltaTime);
        if (player == null) return;
        if (Vector2.Distance(player.position, transform.position) < 0.45f)
        {
            var h = player.GetComponent<Health>();
            if (h != null) h.TakeDamage(damage);
            if (chill) ColdClimate.Warmth = Mathf.Max(0f, ColdClimate.Warmth - 6f);
            GameFx.Burst(transform.position, new Color(0.75f, 0.92f, 1f), 4, 3f, 0.3f);
            Destroy(gameObject);
        }
    }
}

// Ekranın üstünde boss can çubuğu
public class BossBar : MonoBehaviour
{
    Health target;
    Image fill;
    Text label;

    public static void Show(Health h, string name)
    {
        if (h == null) return;
        var canvas = UIBuild.GetCanvas();
        var bg = UIBuild.Image("BossBar", canvas.transform, new Color(0f, 0f, 0f, 0.7f));
        var rt = bg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -80f);
        rt.sizeDelta = new Vector2(760f, 30f);
        var b = bg.gameObject.AddComponent<BossBar>();
        b.target = h;
        b.fill = UIBuild.Image("Fill", bg.transform, new Color(0.45f, 0.8f, 1f));
        var frt = b.fill.rectTransform;
        frt.anchorMin = new Vector2(0f, 0f); frt.anchorMax = new Vector2(1f, 1f);
        frt.offsetMin = new Vector2(4f, 4f); frt.offsetMax = new Vector2(-4f, -4f);
        frt.pivot = new Vector2(0f, 0.5f);
        b.label = UIBuild.Text("Name", bg.transform, null, 22, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
        b.label.text = name.ToUpperInvariant();
        b.label.gameObject.AddComponent<Outline>().effectColor = Color.black;
        UIBuild.Stretch(b.label.rectTransform, Vector2.zero, Vector2.zero);
    }

    void Update()
    {
        if (target == null || target.IsDead) { Destroy(gameObject); return; }
        float k = Mathf.Clamp01(target.Current / Mathf.Max(1f, target.maxHealth));
        fill.rectTransform.localScale = new Vector3(k, 1f, 1f);
        fill.color = target.incomingMul < 1f ? new Color(0.85f, 0.95f, 1f) : new Color(0.45f, 0.8f, 1f);
    }
}
