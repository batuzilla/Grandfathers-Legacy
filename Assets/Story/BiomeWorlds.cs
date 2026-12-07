using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// 2. ve 3. dünya içerikleri (DesertWorld / VolcanoWorld sahnelerine kendiliğinden eklenir):
//  - Düşman sürüleri (çöl: kum yılanı + çöl örümceği; volkan: ateş ruhu + semender), sandıklar
//  - Tehlike: çölde güneş (açıkta can yavaşça erir, vaha suyunda serinlersin); volkanda lav (üstünde yanarsın)
//  - Hava: çölde toz, volkanda yükselen kıvılcımlar
//  - Boss: Kum Devi (çöl, "north") / Alev Lordu (volkan, "east"): 5 yetenek + yarı canda 2. evre
// Bölgeler SnowWorldBuilder'ın sırasıyla gelir (Zones altında): 0 kapı, 1 kamp, 2 vadi, 3 göl, 4 orman, 5 göl2, 6 köy, 7 mağara, 8 tepe, 9 arena
// Metinler yapay zekayla yazıldı (oyun sonundaki listeye girecek).
public class BiomeWorld : MonoBehaviour
{
    public enum Kind { Desert, Volcano }

    public class Config
    {
        public Kind kind;
        public string worldId, bossName, bossKey;
        public string[] mobs;            // SkillAssets "mob/..." sheet anahtarları
        public string[] mobNames;
        public Color shardColor;
        public string[] lines;
        public string[] skillNames;      // 5 yetenek adı
    }

    public static readonly Config Desert = new Config
    {
        kind = Kind.Desert, worldId = "north", bossName = "Kum Devi", bossKey = "desertboss",
        mobs = new[] { "mob/snake", "mob/spider" }, mobNames = new[] { "Kum Yılanı", "Çöl Örümceği" },
        shardColor = new Color(0.95f, 0.8f, 0.45f),
        skillNames = new[] { "KUM MIZRAKLARI!", "KUM FIRTINASI!", "KUMA GÖMÜLDÜ!", "ÖRÜMCEKLER!", "KUM ÇUKURLARI!" },
        lines = new[]
        {
            "K:Kumlarımda iz bırakan kim? Ayak seslerin çukurumu titretiyor.",
            "B:Bu yuvadan çıkan ayılar dedemin evine saldırıyor. Kapını kapatacağım!",
            "K:Kum her şeyi yutar, ufaklık. Kaleleri de, dedeleri de.",
            "B:Beni yutmaya çalış o zaman!",
        },
    };

    public static readonly Config Volcano = new Config
    {
        kind = Kind.Volcano, worldId = "east", bossName = "Alev Lordu", bossKey = "fireboss",
        mobs = new[] { "mob/flam", "mob/flam2", "mob/lizard" }, mobNames = new[] { "Ateş Ruhu", "Kor Ruhu", "Semender" },
        shardColor = new Color(1f, 0.55f, 0.15f),
        skillNames = new[] { "ATEŞ TOPLARI!", "ALEV NEFESİ!", "LAV YAĞMURU!", "ATEŞ ÇEMBERİ!", "ATEŞ RUHLARI!" },
        lines = new[]
        {
            "K:Sonunda... Soğuk dünyandan bir kıvılcım daha geldi.",
            "B:Son yuva bu. Kapatırsam ayılar bir daha gelmeyecek!",
            "K:Ayıları yollayan benim! Toprağın altındaki ateş hepsini besliyor.",
            "B:O zaman ateşini söndüreceğim!",
            "K:Yan o halde, ateşimde kül ol!",
        },
    };

    public static Config ForScene(string s) { return s == "DesertWorld" ? Desert : s == "VolcanoWorld" ? Volcano : null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        var cfg = ForScene(s.name);
        if (cfg == null || FindFirstObjectByType<BiomeWorld>() != null) return;
        var go = new GameObject("BiomeWorld");
        go.AddComponent<BiomeWorld>().cfg = cfg;
    }

    Config cfg;
    Transform player;
    Health playerHp;
    readonly List<Vector2> zones = new List<Vector2>();
    readonly HashSet<Vector3Int> hazardCells = new HashSet<Vector3Int>();
    Tilemap ground;
    float hazardTick, heat;
    Text heatLabel;

    class Pack { public Vector2 center; public bool alpha; public readonly List<Enemy> members = new List<Enemy>(); public bool alerted; public float respawnAt; }
    readonly List<Pack> packs = new List<Pack>();

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { player = p.transform; playerHp = p.GetComponent<Health>(); }
        var zr = GameObject.Find("Zones");
        if (zr != null) foreach (Transform z in zr.transform) zones.Add(z.position);
        while (zones.Count < 10) zones.Add(Vector2.zero);

        // Göl karoları: çölde vaha (serinletir), volkanda lav (yakar)
        foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
            if (tm.name == "Ground") ground = tm;
        if (ground != null)
            foreach (var c in ground.cellBounds.allPositionsWithin)
            {
                var t = ground.GetTile(c);
                if (t != null && (t.name.StartsWith("F_21_") || t.name.StartsWith("F_22_") || t.name.StartsWith("F_23_"))) hazardCells.Add(c);
            }
        if (cfg.kind == Kind.Volcano) LavaGlows();

        // Sürüler: kapı hariç her bölgede, derinlere doğru alfa
        for (int i = 1; i <= 8; i++) packs.Add(new Pack { center = zones[i] + new Vector2(4f, -4f), alpha = i >= 3 });

        // Sandıklar
        string w = cfg.kind == Kind.Desert ? "desert" : "volcano";
        Chest(w + "_camp", zones[1], 60, 0, 6, "potion", 1);
        Chest(w + "_village", zones[6], 90, 5, 0, "bomb", 3);
        Chest(w + "_cave", zones[7], 130, 6, 0, "potion", 2);
        Chest(w + "_lookout", zones[8], 110, 3, 4, "tonic", 1);

        if (cfg.kind == Kind.Desert) BuildHeatUi();
        StartCoroutine(Weather());

        var arena = new GameObject("BiomeBossArena").AddComponent<BiomeBossArena>();
        arena.Setup(cfg, zones[9]);
    }

    void Chest(string id, Vector2 pos, int gold, int iron, int hide, string item, int itemCount)
    {
        LootChest.Create(id, pos + new Vector2(-1.5f, -1.5f), "Gizli sandık", () =>
        {
            int g = Mathf.RoundToInt(gold * Difficulty.Loot);
            Coin.Add(g);
            if (iron > 0) Bag.Add("iron", iron);
            if (hide > 0) Bag.Add("hide", hide);
            Bag.Add(item, itemCount);
            return "+" + g + " altın" + (iron > 0 ? ", " + iron + " demir" : "") + (hide > 0 ? ", " + hide + " deri" : "") + ", " + itemCount + " " + ItemDB.Name(item);
        });
    }

    void Update()
    {
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) { player = p.transform; playerHp = p.GetComponent<Health>(); } return; }
        foreach (var pk in packs) TickPack(pk);
        Hazards();
    }

    // ---------------- Sürüler ----------------
    void TickPack(Pack pk)
    {
        pk.members.RemoveAll(e => e == null || e.IsDead);
        float d = Vector2.Distance(player.position, pk.center);
        if (pk.members.Count == 0)
        {
            if (pk.alerted) { pk.alerted = false; pk.respawnAt = Time.time + 100f; }
            if (Time.time >= pk.respawnAt && d < 32f && d > 12f) SpawnPack(pk);
            return;
        }
        if (pk.alerted) return;
        foreach (var e in pk.members)
        {
            var h = e.GetComponent<Health>();
            if ((h != null && h.Current < h.maxHealth - 0.5f) || Vector2.Distance(player.position, e.transform.position) < 7f)
            {
                pk.alerted = true;
                foreach (var m in pk.members) { m.detectRange = 24f; m.wanderRadius = 0f; }
                FloatingText.Spawn((Vector2)e.transform.position + Vector2.up * 1.2f, "!", new Color(1f, 0.5f, 0.3f), 60);
                break;
            }
        }
    }

    void SpawnPack(Pack pk)
    {
        var go = SkillAssets.Get<GameObject>("prefab/enemy");
        var prefab = go != null ? go.GetComponent<Enemy>() : null;
        if (prefab == null) return;
        int n = Difficulty.Pick(2, 3, 5);
        for (int i = 0; i < n; i++)
        {
            int k = UnityEngine.Random.Range(0, cfg.mobs.Length);
            bool alpha = pk.alpha && i == 0;
            var e = Instantiate(prefab, pk.center + UnityEngine.Random.insideUnitCircle * 3f, Quaternion.identity);
            e.name = (alpha ? "Büyük " : "") + cfg.mobNames[k];
            e.castleTarget = null;
            e.wanderRadius = 5f;
            e.detectRange = 6f;
            bool fast = cfg.mobs[k] == "mob/snake" || cfg.mobs[k] == "mob/lizard";
            e.moveSpeed *= fast ? 1.45f : 1.15f;
            e.attackDamage *= alpha ? 1.2f : 0.75f;
            e.transform.localScale *= alpha ? 1.35f : 0.95f;
            var anim = e.GetComponent<DirectionalSheetAnimator>();
            if (anim != null) anim.sheet = SkillAssets.Get<Texture2D>(cfg.mobs[k]);
            var v = e.gameObject.AddComponent<EnemyVariant>();
            v.hpMul = alpha ? 2.4f : 0.75f;
            if (cfg.kind == Kind.Volcano && cfg.mobs[k] != "mob/lizard")
            {
                var glow = new GameObject("Glow");
                glow.transform.SetParent(e.transform, false);
                var t = glow.AddComponent<TorchLight>();
                t.radius = 2.2f; t.intensity = 0.8f; t.color = new Color(1f, 0.55f, 0.2f); t.dayFactor = 0.5f; t.showFlame = false;
            }
            pk.members.Add(e);
        }
    }

    // ---------------- Tehlikeler ----------------
    void Hazards()
    {
        if (playerHp == null || playerHp.IsDead || ground == null || Time.timeScale == 0f) return;
        var cell = ground.WorldToCell(player.position + Vector3.down * 0.4f);
        bool onSpecial = hazardCells.Contains(cell);
        hazardTick += Time.deltaTime;

        if (cfg.kind == Kind.Volcano)
        {
            if (!onSpecial) return;
            if (hazardTick >= 0.5f)
            {
                hazardTick = 0f;
                playerHp.TakeDamage(5f);
                GameFx.Burst(player.position, new Color(1f, 0.5f, 0.15f), 4, 3f, 0.4f);
            }
            return;
        }

        // Çöl: açıkta sıcak birikir; vahada, kamp ateşi gibi gölgeli yerlerde soğur. Dolunca can erir.
        bool cool = onSpecial || HeatSource.WarmthAt(player.position) > 0f || Atmosphere.Night > 0.5f;
        heat = Mathf.Clamp(heat + (cool ? -12f : 0.9f * Difficulty.ColdDrain) * Time.deltaTime, 0f, 100f);
        if (heat >= 100f && hazardTick >= 1f) { hazardTick = 0f; playerHp.TakeDamage(3f); }
        if (heatLabel != null)
        {
            heatLabel.enabled = heat > 5f;
            heatLabel.text = (heat >= 100f ? "<color=#ff6a4a>GÜNEŞ ÇARPTI!</color>  " : "Sıcak: ") + Mathf.RoundToInt(heat) + "  <size=16>(vahada serinle)</size>";
        }
    }

    void BuildHeatUi()
    {
        var canvas = UIBuild.GetCanvas();
        heatLabel = UIBuild.BodyText("HeatLabel", canvas.transform, 22, new Color(1f, 0.85f, 0.55f), TextAnchor.UpperCenter);
        heatLabel.supportRichText = true;
        heatLabel.gameObject.AddComponent<Outline>().effectColor = Color.black;
        var rt = heatLabel.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -116f);   // boss çubuğunun altında
        rt.sizeDelta = new Vector2(600f, 34f);
    }

    void LavaGlows()
    {
        int n = 0;
        foreach (var c in hazardCells)
        {
            if (n > 60) break;
            if ((c.x * 7 + c.y * 13) % 9 != 0) continue;
            var go = new GameObject("LavaGlow");
            go.transform.position = ground.GetCellCenterWorld(c);
            var t = go.AddComponent<TorchLight>();
            t.radius = 3.5f; t.intensity = 1f; t.color = new Color(1f, 0.45f, 0.15f); t.dayFactor = 0.6f; t.showFlame = false; t.flicker = 0.25f;
            n++;
        }
    }

    // Toz (çöl) / kıvılcım (volkan) parçacıkları kameranın çevresinde
    IEnumerator Weather()
    {
        var wait = new WaitForSeconds(cfg.kind == Kind.Desert ? 0.06f : 0.05f);
        while (true)
        {
            yield return wait;
            var cam = Camera.main;
            if (cam == null) continue;
            Vector2 c = cam.transform.position;
            float h = cam.orthographicSize, w = h * cam.aspect;
            Vector2 pos = c + new Vector2(UnityEngine.Random.Range(-w, w), UnityEngine.Random.Range(-h, h));
            var go = new GameObject("Mote");
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = WorldPolish.Pixel;
            sr.sortingOrder = 50;
            var b = go.AddComponent<PixelBit>();
            if (cfg.kind == Kind.Desert)
            {
                sr.color = new Color(1f, 0.9f, 0.65f, 0.55f);
                b.velocity = new Vector2(UnityEngine.Random.Range(2f, 4f), UnityEngine.Random.Range(-0.3f, 0.3f));
                b.life = 1.6f;
            }
            else
            {
                sr.sharedMaterial = Mats.Unlit;
                sr.color = UnityEngine.Random.value < 0.5f ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 0.85f, 0.4f);
                b.velocity = new Vector2(UnityEngine.Random.Range(-0.4f, 0.4f), UnityEngine.Random.Range(1.5f, 3f));
                b.life = 1.4f;
            }
        }
    }
}

// Boss arenası: yaklaşınca diyalog, sonra boss; yenilince yuvanın kalkanı düşer
public class BiomeBossArena : MonoBehaviour
{
    BiomeWorld.Config cfg;
    Vector2 center;
    Transform player;
    bool started;

    public void Setup(BiomeWorld.Config c, Vector2 pos)
    {
        cfg = c; center = pos;
        if (GameState.ClearedWorlds.Contains(cfg.worldId))
        {
            Reward();
            enabled = false;
        }
    }

    void Update()
    {
        if (started || cfg == null) return;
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
        var face = SkillAssets.Get<Sprite>(cfg.bossKey + "/face");
        foreach (var l in cfg.lines)
        {
            bool me = l.StartsWith("B:");
            yield return dialogue.ShowLine(me ? DialogueUI.PlayerSpeaker : cfg.bossName, me ? null : face, l.Substring(2));
        }
        dialogue.Hide();
        if (controller != null) controller.enabled = true;
        Spawn();
    }

    void Spawn()
    {
        var go = SkillAssets.Get<GameObject>("prefab/boss");
        var prefab = go != null ? go.GetComponent<Enemy>() : null;
        if (prefab == null) return;
        var boss = Instantiate(prefab, center + Vector2.up * 2f, Quaternion.identity);
        boss.name = cfg.bossName;
        boss.castleTarget = null;
        boss.wanderRadius = 0f;
        boss.detectRange = 40f;
        var anim = boss.GetComponent<BossAnimator>();
        bool desert = cfg.kind == BiomeWorld.Kind.Desert;
        if (anim != null)
        {
            var idle = SkillAssets.Get<Texture2D>(cfg.bossKey + "/idle");
            var walk = desert ? SkillAssets.Get<Texture2D>(cfg.bossKey + "/walk") : idle;
            anim.Configure(walk, idle, SkillAssets.Get<Texture2D>(cfg.bossKey + "/hit"), desert ? 60 : 50, 8f);
        }
        boss.transform.localScale = Vector3.one * (desert ? 1.6f : 1.9f);
        boss.moveSpeed *= desert ? 0.9f : 0.75f;
        var v = boss.gameObject.AddComponent<EnemyVariant>();
        v.hpMul = Difficulty.Pick(3.5f, 4.5f, 6f);
        var brain = boss.gameObject.AddComponent<ElementalBossBrain>();
        brain.cfg = cfg;
        var bar = boss.GetComponent<HealthBar>();
        if (bar != null) bar.enabled = false;   // üstteki büyük çubuk yeter
        if (!desert)
        {
            var glow = new GameObject("BossGlow");
            glow.transform.SetParent(boss.transform, false);
            var t = glow.AddComponent<TorchLight>();
            t.radius = 6f; t.intensity = 1.4f; t.color = new Color(1f, 0.5f, 0.2f); t.dayFactor = 0.7f; t.showFlame = false;
        }
        boss.GetComponent<Health>().OnDied += () =>
        {
            GameState.ClearedWorlds.Add(cfg.worldId);
            Sfx.Play("success");
            AudioManager.Instance.StopMusic();
            Notice.Show(cfg.bossName.ToUpperInvariant() + " YENİLDİ! " + (desert ? "Kuzey" : "Doğu") + " yuvasının kalkanı düştü. Ormana dön ve yuvayı kapat!", 7f);
            foreach (var e in Enemy.All.ToArray()) if (e != null && !e.IsDead && e.GetComponent<ElementalBossBrain>() == null && Vector2.Distance(e.transform.position, center) < 20f) e.GetComponent<Health>().TakeDamage(9999f);
            Reward();
            SaveSystem.Save();
        };
        BossBar.Show(boss.GetComponent<Health>(), cfg.bossName);
        FloatingText.Spawn((Vector2)boss.transform.position + Vector2.up * 2.5f, cfg.bossName.ToUpperInvariant(), cfg.shardColor, 70);
    }

    void Reward()
    {
        LootChest.Create(cfg.worldId + "_throne", center, cfg.bossName + "'nin hazinesi", () =>
        {
            int g = Mathf.RoundToInt(350 * Difficulty.Loot);
            Coin.Add(g); Bag.Add("iron", 10); Bag.Add("potion", 3); Bag.Add("bomb", 4);
            return "+" + g + " altın, 10 demir, 3 iksir, 4 bomba";
        });
    }
}

// Çöl ve volkan boss'larının ortak yetenek döngüsü (5 yetenek, yarı canda zırh ve hızlanma)
public class ElementalBossBrain : MonoBehaviour
{
    public BiomeWorld.Config cfg;
    Enemy me;
    Health hp;
    Transform player;
    float nextSkill, armorUntil;
    int last = -1;
    bool phase2;
    SpriteRenderer sr;
    Image storm;

    bool Desert => cfg.kind == BiomeWorld.Kind.Desert;

    void Start()
    {
        me = GetComponent<Enemy>();
        hp = GetComponent<Health>();
        sr = GetComponent<SpriteRenderer>();
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        me.knockbackResist = 0.95f;
        nextSkill = Time.time + 3f;
    }

    float Cd(float c) { return c * (phase2 ? 0.65f : 1f) * Difficulty.Pick(1.25f, 1f, 0.85f); }
    void Say(int i) { FloatingText.Spawn((Vector2)transform.position + Vector2.up * 2.4f, cfg.skillNames[i], cfg.shardColor, 55); }

    void Update()
    {
        if (me == null || me.IsDead || player == null) return;
        if (!phase2 && hp.Current < hp.maxHealth * 0.5f)
        {
            phase2 = true;
            FloatingText.Spawn((Vector2)transform.position + Vector2.up * 2.6f, Desert ? "KUM ZIRHI!" : "ALEV ZIRHI!", cfg.shardColor, 60);
            Sfx.Play("roar", 1f, 0.6f);
            Armor(5f);
        }
        if (armorUntil > 0f && Time.time > armorUntil) { armorUntil = 0f; hp.incomingMul = 1f; }
        if (Time.time < nextSkill) return;
        int k; do k = UnityEngine.Random.Range(0, 5); while (k == last);
        last = k;
        Say(k);
        switch (k)
        {
            case 0: StartCoroutine(Radial()); nextSkill = Time.time + Cd(5f); break;
            case 1: StartCoroutine(Desert ? Storm() : Breath()); nextSkill = Time.time + Cd(Desert ? 9f : 6f); break;
            case 2: StartCoroutine(Desert ? Burrow() : Rain()); nextSkill = Time.time + Cd(7f); break;
            case 3: StartCoroutine(Desert ? Minions() : Ring()); nextSkill = Time.time + Cd(Desert ? 10f : 6f); break;
            case 4: StartCoroutine(Desert ? Rain() : Minions()); nextSkill = Time.time + Cd(Desert ? 7f : 10f); break;
        }
        if (phase2 && UnityEngine.Random.value < 0.25f) Armor(4f);
    }

    void Armor(float s) { armorUntil = Time.time + s; hp.incomingMul = 0.4f; GameFx.HitSpark(transform.position, 1.2f); }

    void Shot(Vector2 from, Vector2 dir, float speed, float dmg, bool burn = false)
    {
        ElementShard.Fire(from, dir, speed, dmg, cfg.shardColor, burn);
    }

    IEnumerator Radial()
    {
        int waves = phase2 ? 2 : 1;
        for (int w = 0; w < waves; w++)
        {
            int n = phase2 ? 14 : 10;
            float off = UnityEngine.Random.value * 360f;
            for (int i = 0; i < n; i++)
            {
                float a = (off + i * 360f / n) * Mathf.Deg2Rad;
                Shot(transform.position, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), Desert ? 7f : 6f, 14f, !Desert);
            }
            Sfx.Play(Desert ? "slam" : "explosion", 0.5f, 1.4f);
            yield return new WaitForSeconds(0.6f);
        }
    }

    // Volkan: alev nefesi (koni, yakar)
    IEnumerator Breath()
    {
        Vector2 dir = ((Vector2)player.position - (Vector2)transform.position).normalized;
        yield return new WaitForSeconds(0.5f);
        for (int i = 0; i < 18; i++)
        {
            float s = UnityEngine.Random.Range(-25f, 25f) * Mathf.Deg2Rad;
            Vector2 d = new Vector2(dir.x * Mathf.Cos(s) - dir.y * Mathf.Sin(s), dir.x * Mathf.Sin(s) + dir.y * Mathf.Cos(s));
            Shot(transform.position, d, UnityEngine.Random.Range(5f, 8f), 6f, true);
            yield return new WaitForSeconds(0.05f);
        }
    }

    // Çöl: kum fırtınası (ekran sararır, rastgele kum mermileri)
    IEnumerator Storm()
    {
        if (storm == null)
        {
            storm = UIBuild.Image("SandStorm", UIBuild.GetCanvas().transform, new Color(0.95f, 0.8f, 0.5f, 0f));
            UIBuild.Stretch(storm.rectTransform, Vector2.zero, Vector2.zero);
        }
        float t = 0f, dur = 6f;
        while (t < dur && me != null && !me.IsDead)
        {
            t += Time.deltaTime;
            storm.color = new Color(0.95f, 0.8f, 0.5f, Mathf.Sin(Mathf.Clamp01(t / dur) * Mathf.PI) * 0.5f);
            if (UnityEngine.Random.value < 0.12f && player != null)
                Shot((Vector2)player.position + new Vector2(-8f, UnityEngine.Random.Range(-5f, 5f)), Vector2.right, 8f, 6f);
            yield return null;
        }
        if (storm != null) storm.color = new Color(1f, 1f, 1f, 0f);
    }

    // Çöl: kuma gömülür, oyuncunun altından çıkar
    IEnumerator Burrow()
    {
        hp.incomingMul = 0f;
        if (sr != null) sr.enabled = false;
        GameFx.Smoke(transform.position, 1.5f);
        me.enabled = false;
        yield return new WaitForSeconds(0.6f);
        Vector2 at = player != null ? (Vector2)player.position : (Vector2)transform.position;
        var warn = Warn(at, 3.2f);
        yield return new WaitForSeconds(1f);
        Destroy(warn);
        transform.position = at;
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.position = at;
        if (sr != null) sr.enabled = true;
        me.enabled = true;
        hp.incomingMul = armorUntil > Time.time ? 0.4f : 1f;
        GameFx.Burst(at, cfg.shardColor, 20, 7f, 0.6f);
        GameFx.Shake(0.35f);
        Sfx.Play("slam");
        if (player != null && Vector2.Distance(player.position, at) < 1.6f) player.GetComponent<Health>().TakeDamage(25f);
    }

    // Çukur / lav yağmuru: işaretli alanlar patlar
    IEnumerator Rain()
    {
        int n = phase2 ? 6 : 4;
        var spots = new List<Vector2>();
        var marks = new List<GameObject>();
        for (int i = 0; i < n; i++)
        {
            var s = (Vector2)player.position + (i == 0 ? Vector2.zero : UnityEngine.Random.insideUnitCircle * 3.2f);
            spots.Add(s); marks.Add(Warn(s, 2.2f));
        }
        yield return new WaitForSeconds(1.1f);
        foreach (var m in marks) Destroy(m);
        foreach (var s in spots)
        {
            GameFx.Burst(s, cfg.shardColor, 12, 6f, 0.5f);
            if (Desert) GameFx.Smoke(s, 0.9f); else GameFx.Explosion(s, 1f);
            if (player != null && Vector2.Distance(player.position, s) < 1.1f) player.GetComponent<Health>().TakeDamage(20f);
        }
        GameFx.Shake(0.25f);
        Sfx.Play(Desert ? "slam" : "explosion", 0.8f);
    }

    // Volkan: genişleyen ateş çemberi (iki halka)
    IEnumerator Ring()
    {
        for (int w = 0; w < 2; w++)
        {
            int n = 24;
            for (int i = 0; i < n; i++)
            {
                float a = (i * 360f / n + w * 7.5f) * Mathf.Deg2Rad;
                Shot(transform.position, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 4.5f, 10f, true);
            }
            yield return new WaitForSeconds(0.9f);
        }
    }

    IEnumerator Minions()
    {
        var go = SkillAssets.Get<GameObject>("prefab/enemy");
        var prefab = go != null ? go.GetComponent<Enemy>() : null;
        if (prefab == null) yield break;
        Sfx.Play("roar", 1f, 0.7f);
        int n = Difficulty.Pick(1, 2, 3) + (phase2 ? 1 : 0);
        for (int i = 0; i < n; i++)
        {
            int k = UnityEngine.Random.Range(0, cfg.mobs.Length);
            var e = Instantiate(prefab, (Vector2)transform.position + UnityEngine.Random.insideUnitCircle.normalized * 2.5f, Quaternion.identity);
            e.name = cfg.mobNames[k];
            e.castleTarget = null;
            e.detectRange = 30f;
            e.moveSpeed *= 1.3f;
            e.attackDamage *= 0.7f;
            var anim = e.GetComponent<DirectionalSheetAnimator>();
            if (anim != null) anim.sheet = SkillAssets.Get<Texture2D>(cfg.mobs[k]);
            e.gameObject.AddComponent<EnemyVariant>().hpMul = 0.55f;
            GameFx.Smoke(e.transform.position, 0.7f);
            yield return new WaitForSeconds(0.25f);
        }
    }

    GameObject Warn(Vector2 at, float size)
    {
        var m = new GameObject("BossWarn");
        m.transform.position = at;
        var s = m.AddComponent<SpriteRenderer>();
        s.sprite = WorldPolish.Pixel;
        s.color = new Color(cfg.shardColor.r, cfg.shardColor.g * 0.6f, cfg.shardColor.b * 0.5f, 0.35f);
        s.sortingOrder = -1;
        m.transform.localScale = new Vector3(size * 11f, size * 11f, 1f);
        m.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        return m;
    }

    void OnDestroy() { if (storm != null) Destroy(storm.gameObject); }
}

// Boss mermisi (renkli; burn: değince 3 sn yakar)
public class ElementShard : MonoBehaviour
{
    Vector2 dir;
    float speed, damage, life = 3.2f;
    bool burn;
    Transform player;

    public static void Fire(Vector2 from, Vector2 dir, float speed, float damage, Color color, bool burn)
    {
        var go = new GameObject("Shard");
        go.transform.position = from;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        go.transform.localScale = new Vector3(6f, 2.5f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = WorldPolish.Pixel;
        sr.sharedMaterial = Mats.Unlit;
        sr.color = color;
        sr.sortingOrder = 25;
        var s = go.AddComponent<ElementShard>();
        s.dir = dir.normalized; s.speed = speed; s.damage = damage; s.burn = burn;
    }

    void Start() { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) player = p.transform; }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) { Destroy(gameObject); return; }
        transform.position += (Vector3)(dir * speed * Time.deltaTime);
        if (player == null || Vector2.Distance(player.position, transform.position) > 0.45f) return;
        var h = player.GetComponent<Health>();
        if (h != null)
        {
            h.TakeDamage(damage);
            if (burn) player.GetComponent<MonoBehaviour>().StartCoroutine(Burn(h));
        }
        GameFx.Burst(transform.position, GetComponent<SpriteRenderer>().color, 4, 3f, 0.3f);
        Destroy(gameObject);
    }

    static IEnumerator Burn(Health h)
    {
        for (int i = 0; i < 3; i++)
        {
            yield return new WaitForSeconds(1f);
            if (h == null || h.IsDead) yield break;
            h.TakeDamage(3f);
        }
    }
}
