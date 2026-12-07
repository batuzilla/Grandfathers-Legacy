using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Kar dünyasının canlılığı (SnowWorld sahnesine kendiliğinden eklenir):
//  - Kurt sürüleri: yaklaşınca dolaşır; biri seni görünce ya da vurulunca ulur, bütün sürü saldırır. Derin bölgelerde alfa kurt.
//  - Terk edilmiş kamp: sönmüş ateş 3 odunla yakılır (gerçek kamp ateşi: ısı + kayıt noktası), erzak sandığı
//  - Donmuş köy, gözetleme tepesi, buz mağarası: ödül sandıkları
//  - Kristal vadisi: kristaller mavi parlar
//  - Karda ayak izleri
public class SnowWorldLife : MonoBehaviour
{
    public const string Scene = "SnowWorld";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name != Scene || FindFirstObjectByType<SnowWorldLife>() != null) return;
        new GameObject("SnowWorldLife").AddComponent<SnowWorldLife>();
    }

    // ---------------- Kurt sürüleri ----------------
    class Pack
    {
        public Vector2 center;
        public float radius;
        public bool alpha;
        public readonly List<Enemy> members = new List<Enemy>();
        public bool alerted;
        public float respawnAt;
    }

    readonly List<Pack> packs = new List<Pack>();
    Transform player;

    static Vector2 Zone(string name, Vector2 fallback)
    {
        var z = GameObject.Find("Zone_" + name);
        return z != null ? (Vector2)z.transform.position : fallback;
    }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        Vector2 camp = Zone("Terk Edilmiş Kamp", new Vector2(-67.5f, 24.5f));
        Vector2 crystal = Zone("Kristal Vadisi", new Vector2(68.5f, 38.5f));
        Vector2 deadWood = Zone("Kurumuş Orman", new Vector2(40.5f, 64.5f));
        Vector2 westLake = Zone("Ayna Göl", new Vector2(-54.5f, 64.5f));
        Vector2 eastLake = Zone("Sessiz Göl", new Vector2(60.5f, 96.5f));
        Vector2 village = Zone("Donmuş Köy", new Vector2(-51.5f, 118.5f));
        Vector2 cave = Zone("Buz Mağarası", new Vector2(-83.5f, 148.5f));
        Vector2 lookout = Zone("Gözetleme Tepesi", new Vector2(86.5f, 142.5f));

        AddPack(camp + new Vector2(6f, 5f), 5f, false);
        AddPack(deadWood, 6f, false);
        AddPack(westLake + new Vector2(8f, 6f), 5f, false);
        AddPack(crystal + new Vector2(-5f, 4f), 5f, true);
        AddPack(eastLake + new Vector2(-6f, -5f), 6f, true);
        AddPack(village + new Vector2(4f, -6f), 6f, true);
        AddPack(cave + new Vector2(6f, -4f), 5f, true);
        AddPack(lookout + new Vector2(-5f, -5f), 5f, true);

        // Bölge içerikleri
        ColdFire.Create(camp + new Vector2(2.5f, -1.5f));
        Prop("Build/Tent", camp + new Vector2(-2.5f, 1f), new Color(0.7f, 0.76f, 0.9f));
        LootChest.Create("snow_camp", camp + new Vector2(-0.5f, -2.5f), "Erzak sandığı", () =>
        {
            Bag.Add("wood", 8); Bag.Add("hide", 4); Bag.Add("potion", 1);
            return "+8 odun, 4 deri, 1 iksir";
        });

        Prop("Build/Tent", village + new Vector2(-4f, 2f), new Color(0.62f, 0.75f, 1f));
        Prop("Build/Tent", village + new Vector2(3.5f, 2.5f), new Color(0.62f, 0.75f, 1f));
        Prop("Build/Market", village + new Vector2(0f, -1.5f), new Color(0.6f, 0.72f, 0.95f));
        LootChest.Create("snow_village", village + new Vector2(0f, -3.6f), "Donmuş sandık", () =>
        {
            int g = Mathf.RoundToInt(80 * Difficulty.Loot);
            Coin.Add(g); Bag.Add("iron", 4);
            return "+" + g + " altın, 4 demir";
        });

        LootChest.Create("snow_lookout", lookout + new Vector2(0f, 1f), "Gözcünün sandığı", () =>
        {
            int g = Mathf.RoundToInt(100 * Difficulty.Loot);
            Coin.Add(g); Bag.Add("bomb", 3); Bag.Add("tonic", 1);
            return "+" + g + " altın, 3 bomba, 1 güç tonu";
        });

        LootChest.Create("snow_cave", cave + new Vector2(2f, 0f), "Buz mağarası hazinesi", () =>
        {
            int g = Mathf.RoundToInt(120 * Difficulty.Loot);
            Coin.Add(g); Bag.Add("iron", 6); Bag.Add("potion", 2);
            Progression.AddXp(120);
            return "+" + g + " altın, 6 demir, 2 iksir";
        });

        CrystalLights();
        if (player != null) player.gameObject.AddComponent<SnowFootprints>();
    }

    void AddPack(Vector2 center, float radius, bool alpha)
    {
        packs.Add(new Pack { center = center, radius = radius, alpha = alpha });
    }

    void Update()
    {
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) player = p.transform; return; }
        foreach (var pk in packs) TickPack(pk);
    }

    void TickPack(Pack pk)
    {
        pk.members.RemoveAll(e => e == null || e.IsDead);
        float d = Vector2.Distance(player.position, pk.center);

        if (pk.members.Count == 0)
        {
            if (pk.alerted) { pk.alerted = false; pk.respawnAt = Time.time + 90f; }
            // oyuncu yakınsa (ama dibinde değilse) sürü yerinde olsun
            if (Time.time >= pk.respawnAt && d < 32f && d > 12f) SpawnPack(pk);
            return;
        }

        if (!pk.alerted)
        {
            foreach (var e in pk.members)
            {
                var h = e.GetComponent<Health>();
                bool hurt = h != null && h.Current < h.maxHealth - 0.5f;
                if (hurt || Vector2.Distance(player.position, e.transform.position) < 7.5f)
                {
                    Alert(pk, e.transform.position);
                    break;
                }
            }
        }
    }

    void Alert(Pack pk, Vector2 at)
    {
        pk.alerted = true;
        foreach (var e in pk.members) { e.detectRange = 24f; e.wanderRadius = 0f; }
        Sfx.PlayAt("howl", at, 26f, 1f, 0.55f);
        FloatingText.Spawn(at + Vector2.up * 1.2f, "AUUUU!", new Color(0.8f, 0.9f, 1f), 50);
    }

    void SpawnPack(Pack pk)
    {
        var prefabGo = SkillAssets.Get<GameObject>("prefab/enemy");
        var prefab = prefabGo != null ? prefabGo.GetComponent<Enemy>() : null;
        if (prefab == null) return;
        int n = Difficulty.Pick(2, 3, 5);
        for (int i = 0; i < n; i++)
        {
            bool alpha = pk.alpha && i == 0;
            var e = Instantiate(prefab, pk.center + UnityEngine.Random.insideUnitCircle * pk.radius * 0.6f, Quaternion.identity);
            e.name = alpha ? "Alfa Kurt" : "Kar Kurdu";
            e.castleTarget = null;
            e.wanderRadius = pk.radius;
            e.detectRange = 6f;
            e.moveSpeed *= alpha ? 1.35f : 1.55f;
            e.attackDamage *= alpha ? 1.1f : 0.65f;
            e.attackCooldown *= 0.7f;
            e.transform.localScale *= alpha ? 1.25f : 0.85f;
            var anim = e.GetComponent<DirectionalSheetAnimator>();
            if (anim != null) anim.sheet = SkillAssets.Get<Texture2D>(alpha ? "wolf/alpha" : "wolf/sheet");
            var v = e.gameObject.AddComponent<EnemyVariant>();
            v.hpMul = alpha ? 2.2f : 0.6f;
            e.gameObject.AddComponent<WolfLoot>();
            pk.members.Add(e);
        }
    }

    // ---------------- Süsler ----------------
    static void Prop(string sprite, Vector2 pos, Color tint)
    {
        var go = new GameObject("Prop_" + sprite.Replace("Build/", ""));
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>(sprite);
        sr.color = tint;
        go.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 2;
        BuildingParts.Obstacle(go);
        if (sr.sprite != null)
        {
            var b = sr.sprite.bounds;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(b.size.x * 0.8f, b.size.y * 0.4f);
            col.offset = new Vector2(b.center.x, b.min.y + b.size.y * 0.22f);
        }
    }

    // Kristal karolarının üstüne mavi ışık (en fazla 40)
    static void CrystalLights()
    {
        int n = 0;
        foreach (var tm in FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            var b = tm.cellBounds;
            foreach (var p in b.allPositionsWithin)
            {
                if (n >= 40) return;
                var s = tm.GetSprite(p);
                if (s == null || s.name.IndexOf("rystal", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (n > 0 && UnityEngine.Random.value > 0.5f) continue;
                var go = new GameObject("CrystalGlow");
                go.transform.position = tm.GetCellCenterWorld(p) + Vector3.up * 0.3f;
                var t = go.AddComponent<TorchLight>();
                t.radius = 2.6f; t.intensity = 0.9f; t.color = new Color(0.5f, 0.85f, 1f); t.dayFactor = 0.45f; t.showFlame = false; t.flicker = 0.25f;
                n++;
            }
        }
    }
}

// Kurt ölünce bazen post düşürür
public class WolfLoot : MonoBehaviour
{
    void Start()
    {
        var h = GetComponent<Health>();
        if (h != null) h.OnDied += () =>
        {
            if (UnityEngine.Random.value < 0.6f)
            {
                int n = name.StartsWith("Alfa") ? 3 : 1;
                Bag.Add("hide", n * SkillBuffs.HideMul);
                FloatingText.Spawn((Vector2)transform.position + Vector2.up * 0.8f, "+" + n + " " + ItemDB.Name("hide"), new Color(1f, 0.9f, 0.6f), 50);
            }
        };
    }
}

// Sönmüş kamp ateşi: [E] + 3 odun ile yakılır, gerçek kamp ateşine dönüşür (kalıcı: GameState.Placed)
public class ColdFire : MonoBehaviour
{
    public static void Create(Vector2 pos)
    {
        // daha önce yakıldıysa kamp ateşi zaten inşa sistemiyle geri gelir
        if (GameState.Placed.Exists(b => b.scene == SnowWorldLife.Scene && b.id == "campfire" && (b.pos - pos).sqrMagnitude < 0.5f)) return;
        var go = new GameObject("ColdFire");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>("Build/Campfire");
        sr.color = new Color(0.45f, 0.5f, 0.62f);
        go.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 2;
        go.AddComponent<ColdFire>();
    }

    Transform player;
    Text prompt;
    Camera cam;
    static readonly Cost[] Price = { new Cost("wood", 3) };

    void Start()
    {
        cam = Camera.main;
        prompt = LootChest.MakePrompt("ColdFirePrompt");
    }

    void Update()
    {
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) player = p.transform; return; }
        bool near = Vector2.Distance(player.position, transform.position) < 1.8f && Time.timeScale > 0f && !UIBlock.Active && !DialogueUI.Showing;
        prompt.enabled = near;
        if (!near) return;
        prompt.text = "[E] Ateşi yak  " + ItemDB.CostText(Price, true);
        LootChest.PlacePrompt(prompt, cam, (Vector2)transform.position + Vector2.up * 1.2f);
        if (!Input.GetKeyDown(Keybinds.Interact)) return;
        if (!Bag.Spend(Price)) { Notice.Show("Ateşi yakmak için 3 odun lazım.", 2f); return; }
        Vector2 pos = transform.position;
        Buildables.Create("campfire", pos);
        GameState.Placed.Add(new GameState.PlacedBuild { scene = SnowWorldLife.Scene, id = "campfire", pos = pos });
        GameFx.Smoke(pos, 0.8f);
        Sfx.Play("craft");
        Notice.Show("Kamp ateşi yandı! Burada ısınırsın; ölürsen burada uyanırsın.", 3.5f);
        Destroy(prompt.gameObject);
        Destroy(gameObject);
    }

    void OnDestroy() { if (prompt != null) Destroy(prompt.gameObject); }
}

// Tek seferlik ödül sandığı (açıldığı GameState.QuestsDone'a "chest_<id>" olarak yazılır, kayda dahil)
public class LootChest : MonoBehaviour
{
    string flag, label;
    Func<string> reward;
    Transform player;
    Text prompt;
    Camera cam;

    public static LootChest Create(string id, Vector2 pos, string label, Func<string> reward)
    {
        string flag = "chest_" + id;
        if (GameState.QuestsDone.Contains(flag)) return null;
        var go = new GameObject("Chest_" + id);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>("Build/Chest");
        go.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 2;
        var c = go.AddComponent<LootChest>();
        c.flag = flag; c.label = label; c.reward = reward;
        return c;
    }

    public static Text MakePrompt(string name)
    {
        var canvas = UIBuild.GetCanvas();
        var t = UIBuild.BodyText(name, canvas.transform, 22, Color.white, TextAnchor.MiddleCenter);
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.gameObject.AddComponent<Outline>().effectColor = Color.black;
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;
        t.rectTransform.sizeDelta = new Vector2(500f, 36f);
        t.enabled = false;
        return t;
    }

    public static void PlacePrompt(Text t, Camera cam, Vector2 world)
    {
        if (cam == null) return;
        Vector2 sp = cam.WorldToScreenPoint(world);
        float scale = t.canvas != null ? t.canvas.scaleFactor : 1f;
        t.rectTransform.anchoredPosition = sp / scale;
    }

    void Start()
    {
        cam = Camera.main;
        prompt = MakePrompt("ChestPrompt");
        prompt.text = "[E] " + label;
    }

    void Update()
    {
        transform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.time * 3f));
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) player = p.transform; return; }
        bool near = Vector2.Distance(player.position, transform.position) < 1.6f && Time.timeScale > 0f && !UIBlock.Active && !DialogueUI.Showing;
        prompt.enabled = near;
        if (!near) return;
        PlacePrompt(prompt, cam, (Vector2)transform.position + Vector2.up * 0.9f);
        if (!Input.GetKeyDown(Keybinds.Interact)) return;
        GameState.QuestsDone.Add(flag);
        string got = reward != null ? reward() : "";
        FloatingText.Spawn((Vector2)transform.position + Vector2.up, got, new Color(1f, 0.9f, 0.5f), 50);
        GameFx.HitSpark(transform.position, 0.8f);
        Sfx.Play("chest");
        SaveSystem.Save();
        Destroy(gameObject);
    }

    void OnDestroy() { if (prompt != null) Destroy(prompt.gameObject); }
}

// Karda ayak izleri: oyuncu yürüdükçe arkada kalan, yavaşça silinen izler
public class SnowFootprints : MonoBehaviour
{
    Vector2 last;
    bool left;
    float dist;

    void Start() { last = transform.position; }

    void Update()
    {
        Vector2 p = transform.position;
        Vector2 delta = p - last;
        dist += delta.magnitude;
        last = p;
        if (dist < 0.42f || delta.sqrMagnitude < 0.000001f) return;
        dist = 0f;
        left = !left;
        Vector2 dir = delta.normalized;
        Vector2 side = new Vector2(-dir.y, dir.x) * (left ? 0.09f : -0.09f);
        StartCoroutine(Print(p + Vector2.down * 0.45f + side, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg));
    }

    IEnumerator Print(Vector2 at, float angle)
    {
        var go = new GameObject("Footprint");
        go.transform.position = at;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        go.transform.localScale = new Vector3(3f, 2f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = WorldPolish.Pixel;
        sr.sortingOrder = -3;
        float t = 0f, life = 7f;
        while (t < life)
        {
            t += Time.deltaTime;
            sr.color = new Color(0.55f, 0.62f, 0.78f, 0.45f * (1f - t / life));
            yield return null;
        }
        Destroy(go);
    }
}
