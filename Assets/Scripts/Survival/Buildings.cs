using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Isı kaynağı: yakınında soğuk düşmez, sıcaklık dolar.
public class HeatSource : MonoBehaviour
{
    public static readonly List<HeatSource> All = new List<HeatSource>();
    public float radius = 3f;
    public float warmPerSecond = 18f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { All.Clear(); }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public static float WarmthAt(Vector2 p)
    {
        float best = 0f;
        foreach (var h in All)
        {
            if (h == null) continue;
            float d = Vector2.Distance(p, h.transform.position);
            if (d < h.radius) best = Mathf.Max(best, h.warmPerSecond * (1f - 0.5f * d / h.radius));
        }
        return best;
    }
}

// Kamp ateşi: ısıtır, gece aydınlatır, yanında can yavaşça dolar; ilk yaklaşınca kayıt noktası olur.
public class Campfire : MonoBehaviour
{
    public float healPerSecond = 3f;

    Transform player;
    Health playerHealth;
    float healAcc;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { player = p.transform; playerHealth = p.GetComponent<Health>(); }
    }

    void Update()
    {
        if (player == null) return;
        float d = Vector2.Distance(player.position, transform.position);
        if (d > 3f) return;

        string scene = SceneManager.GetActiveScene().name;
        Vector2 spot = (Vector2)transform.position + Vector2.down * 1.1f;
        if (GameState.CheckpointScene != scene || (GameState.CheckpointPos - spot).sqrMagnitude > 0.01f)
        {
            GameState.CheckpointScene = scene;
            GameState.CheckpointPos = spot;
            Notice.Show("Kamp ateşi: burası artık kayıt noktan. Ölürsen burada uyanırsın.", 3.5f);
        }

        if (playerHealth != null && !playerHealth.IsDead && playerHealth.Current < playerHealth.maxHealth)
        {
            healAcc += healPerSecond * Time.deltaTime;
            if (healAcc >= 1f) { playerHealth.Heal(Mathf.Floor(healAcc)); healAcc -= Mathf.Floor(healAcc); }
        }
    }
}

// Çalışma tezgâhı: yakınında [E] ile craft (sonraki adımda tarifler eklenecek).
public class Workbench : MonoBehaviour
{
    Transform player;
    float nextNotice;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (player == null || UIBlock.Active) return;
        if (Vector2.Distance(player.position, transform.position) > 1.6f) return;
        if (Input.GetKeyDown(KeyCode.E) && Time.time > nextNotice)
        {
            nextNotice = Time.time + 2f;
            Notice.Show("Çalışma tezgâhı hazır. Tarifler bir sonraki güncellemede geliyor!", 3f);
        }
    }
}

// İnşa edilebilen yapıların listesi ve sahneye yerleştirilmesi
public static class Buildables
{
    public class Def
    {
        public string id, name, desc, sprite, category;
        public Cost[] cost;
        public Vector2 footprint = Vector2.one;   // yerleşim kontrolü (birim)
        public bool repeat;                       // çit/duvar: kurduktan sonra seçili kalır (basılı tutup sürükle)
        public bool unique;                       // sahnede bir tane (pazar)
        public float hp = 100f;
        public string scene;                      // boşsa her sahnede kurulur; doluysa sadece o sahnede
        public int houseLevel = 1;                // gereken ev seviyesi
        public bool Locked => houseLevel > GameState.HouseLevel;
    }

    static Cost[] C(params object[] a)
    {
        var list = new Cost[a.Length / 2];
        for (int i = 0; i < list.Length; i++) list[i] = new Cost((string)a[i * 2], (int)a[i * 2 + 1]);
        return list;
    }

    public static readonly Def[] All =
    {
        // ---- Savunma ----
        new Def { id = "fence",   category = "SAVUNMA", name = "Ahşap Çit",   sprite = "Fence",     desc = "Ayıları yavaşlatır. Basılı tutup sürükleyerek dizebilirsin.", cost = C("wood", 2), repeat = true, hp = 80f },
        new Def { id = "wall",    category = "SAVUNMA", name = "Taş Duvar",   sprite = "StoneWall", desc = "Sağlam duvar. Ayılar kırmak için uğraşır.", cost = C("stone", 3), repeat = true, hp = 220f },
        new Def { id = "gate",    category = "SAVUNMA", name = "Kapı",        sprite = "Gate",      desc = "Sen geçebilirsin, ayılar kırmak zorunda.", cost = C("wood", 5, "stone", 2), hp = 180f },
        new Def { id = "spikes",  category = "SAVUNMA", name = "Diken Tuzağı", sprite = "Spikes",   desc = "Üstünden geçen ayılara hasar verir ve yavaşlatır.", cost = C("wood", 3, "pebble", 2), repeat = true, hp = 60f },

        // ---- Kuleler ----
        new Def { id = "tower_wood",   category = "KULELER", name = "Okçu Kulesi",  sprite = "TowerWood",    desc = "Menzildeki ayılara ok atar.", cost = C("wood", 10, "stone", 4), footprint = new Vector2(1.6f, 1.2f), hp = 200f },
        new Def { id = "tower_stone",  category = "KULELER", name = "Taş Kule",     houseLevel = 2, sprite = "TowerStone",   desc = "Daha uzağa, daha hızlı ve sert vurur. Çok dayanıklı.", cost = C("wood", 6, "stone", 12, "gold", 30), footprint = new Vector2(1.6f, 1.2f), hp = 420f },
        new Def { id = "tower_fire",   category = "KULELER", name = "Ateş Kulesi",  houseLevel = 2, sprite = "TowerFire",    desc = "Ateş topu atar: alan hasarı ve yanma.", cost = C("wood", 8, "stone", 10, "gold", 60), footprint = new Vector2(1.6f, 1.2f), hp = 260f },
        new Def { id = "tower_crystal",category = "KULELER", name = "Kristal Kule", houseLevel = 3, sprite = "TowerCrystal", desc = "Şimşek çaktırır: 3 ayıya sıçrar ve yavaşlatır.", cost = C("wood", 6, "stone", 8, "gold", 80), footprint = new Vector2(1.6f, 1.2f), hp = 260f },
        new Def { id = "catapult",     category = "KULELER", name = "Mancınık",     houseLevel = 3, sprite = "Catapult",     desc = "Çok uzağa kaya fırlatır, düştüğü yerdeki herkesi ezer.", cost = C("wood", 15, "stone", 10, "gold", 50), footprint = new Vector2(1.6f, 1.2f), hp = 240f },

        // ---- Yaşam ----
        new Def { id = "tent",      category = "YAŞAM", name = "Asker Çadırı",    houseLevel = 2, sprite = "Tent",      desc = "Bir muhafız çadırın çevresini korur. Ölürse 40 sn sonra yenisi gelir.", cost = C("wood", 12, "gold", 40), footprint = new Vector2(2.2f, 1.6f), hp = 250f },
        new Def { id = "campfire",  category = "YAŞAM", name = "Kamp Ateşi",      sprite = "Campfire",  desc = "Isıtır, can doldurur, kayıt noktası olur.", cost = C("wood", 4, "stone", 2), footprint = new Vector2(1.4f, 0.9f) },
        new Def { id = "lantern",   category = "YAŞAM", name = "Fener",           sprite = "Lantern",   desc = "Etrafını aydınlatır, biraz ısıtır.", cost = C("wood", 2, "stone", 1), footprint = new Vector2(0.6f, 0.6f) },
        new Def { id = "workbench", category = "YAŞAM", name = "Çalışma Tezgâhı", sprite = "Workbench", desc = "Alet ve silah üretimi (yakında).", cost = C("wood", 8, "stone", 4), footprint = new Vector2(0.9f, 0.8f) },
    };

    public static Def Get(string id)
    {
        foreach (var d in All) if (d.id == id) return d;
        return null;
    }

    // Bu sahnede kurulabilenler
    public static List<Def> ForScene(string scene)
    {
        var list = new List<Def>();
        foreach (var d in All) if (string.IsNullOrEmpty(d.scene) || d.scene == scene) list.Add(d);
        return list;
    }

    public static bool IsEven(Def d) { return d.footprint.x >= 1.5f; }   // 2x2 yapılar hücre köşesine oturur

    static Texture2D fire;

    public static GameObject Create(string id, Vector2 pos)
    {
        var def = Get(id);
        if (def == null) return null;

        switch (id)
        {
            case "fence": case "wall": case "gate": return BuildingParts.Wall(def, pos);
            case "spikes": return BuildingParts.Spikes(def, pos);
            case "tower_wood": return BuildingParts.Tower(def, pos, Turret.Kind.Arrow, 7f, 1.0f, 12f);
            case "tower_stone": return BuildingParts.Tower(def, pos, Turret.Kind.Arrow, 8.5f, 0.7f, 18f);
            case "tower_fire": return BuildingParts.Tower(def, pos, Turret.Kind.Fire, 7f, 1.6f, 22f);
            case "tower_crystal": return BuildingParts.Tower(def, pos, Turret.Kind.Crystal, 6.5f, 1.4f, 16f);
            case "catapult": return BuildingParts.Tower(def, pos, Turret.Kind.Catapult, 13f, 3.5f, 45f);
            case "tent": return BuildingParts.Tent(def, pos);
            case "market": return BuildingParts.Market(pos);
        }

        var go = new GameObject("Build_" + id);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>("Build/" + def.sprite);
        sr.sortingOrder = 0;
        var group = go.AddComponent<UnityEngine.Rendering.SortingGroup>();
        group.sortingOrder = 2;   // oyuncu ve ağaçlarla aynı katman, Y'ye göre sıralanır
        var col = go.AddComponent<BoxCollider2D>();
        col.size = def.footprint * 0.8f;
        col.offset = new Vector2(0f, def.footprint.y * 0.3f);
        BuildingParts.Obstacle(go);

        if (fire == null) fire = Resources.Load<Texture2D>("Build/FireSheet");

        if (id == "campfire")
        {
            var flame = new GameObject("Flame");
            flame.transform.SetParent(go.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            flame.transform.localScale = Vector3.one * 1.05f;
            var fsr = flame.AddComponent<SpriteRenderer>();
            fsr.sortingOrder = 1;
            fsr.sharedMaterial = Mats.Unlit;
            if (fire != null)
            {
                var a = flame.AddComponent<SheetAnimator>();
                a.sheet = fire; a.cellWidth = 12; a.cellHeight = 12; a.frames = 8; a.fps = 12f; a.loop = true;
            }
            var light = new GameObject("Light");
            light.transform.SetParent(go.transform, false);
            light.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            var t = light.AddComponent<TorchLight>();
            t.radius = 6f; t.intensity = 1.5f; t.dayFactor = 0.45f; t.showFlame = false;
            var h = go.AddComponent<HeatSource>(); h.radius = 3.2f; h.warmPerSecond = 20f;
            go.AddComponent<Campfire>();
        }
        else if (id == "lantern")
        {
            var light = new GameObject("Light");
            light.transform.SetParent(go.transform, false);
            light.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            var t = light.AddComponent<TorchLight>();
            t.radius = 4.5f; t.intensity = 1.2f; t.dayFactor = 0.3f; t.showFlame = false;
            t.color = new Color(1f, 0.78f, 0.45f);
            var h = go.AddComponent<HeatSource>(); h.radius = 1.8f; h.warmPerSecond = 8f;
        }
        else if (id == "workbench")
        {
            go.AddComponent<Workbench>();
        }
        return go;
    }
}
