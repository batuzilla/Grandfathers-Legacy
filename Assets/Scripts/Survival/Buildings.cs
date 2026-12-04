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
        public string id, name, desc, sprite;
        public Cost[] cost;
        public Vector2 footprint = Vector2.one;   // yerleşim kontrolü (birim)
    }

    public static readonly Def[] All =
    {
        new Def { id = "campfire",  name = "Kamp Ateşi", sprite = "Campfire",  desc = "Isıtır, can doldurur, kayıt noktası olur.", cost = new[] { new Cost("wood", 4), new Cost("stone", 2) }, footprint = new Vector2(1.4f, 0.9f) },
        new Def { id = "lantern",   name = "Fener",      sprite = "Lantern",   desc = "Etrafını aydınlatır, biraz ısıtır.",         cost = new[] { new Cost("wood", 2), new Cost("stone", 1) }, footprint = new Vector2(0.6f, 0.6f) },
        new Def { id = "workbench", name = "Çalışma Tezgâhı", sprite = "Workbench", desc = "Alet ve silah üretimi (yakında).", cost = new[] { new Cost("wood", 8), new Cost("stone", 4) }, footprint = new Vector2(0.9f, 0.8f) },
    };

    public static Def Get(string id)
    {
        foreach (var d in All) if (d.id == id) return d;
        return null;
    }

    static Texture2D fire;

    public static GameObject Create(string id, Vector2 pos)
    {
        var def = Get(id);
        if (def == null) return null;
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
