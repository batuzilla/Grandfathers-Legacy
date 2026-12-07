using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Köye gelen yeni NPC'ler: Çiftçi Nermin, Avcı Kerem, Şifacı Ayla + meydanda dolaşan köylüler.
// Koşulu sağlanan NPC bir dalga bitince yürüyerek gelir, oyuncuyla konuşur, doğudaki köy meydanına tezgâhını kurar.
// Durum GameState.Villagers'da (kayıt sistemine dahil).
// Metinler yapay zekayla yazıldı (oyun sonundaki listeye girecek).
public class VillageNpcs : MonoBehaviour
{
    public class Def
    {
        public string id, name, character, prop;
        public Vector2 pos;
        public Color propTint = Color.white;
        public Func<bool> ready;
        public string notice;
        public string[] lines;          // "N:" NPC, "B:" oyuncu
        public Func<List<NpcStation.Offer>> offers;
    }

    static int Sell(int n) { return Mathf.Max(1, Mathf.RoundToInt(n * Difficulty.Loot)); }

    public static readonly Def[] All =
    {
        new Def
        {
            id = "farmer", name = "Çiftçi Nermin", character = "Woman", prop = "Market", pos = new Vector2(34.6f, 0.4f),
            propTint = new Color(0.8f, 1f, 0.75f),
            ready = () => GameState.Harvests >= 1 || GameState.Day >= 3,
            notice = "Çiftçi Nermin köy meydanına tezgâhını kurdu. O varken her hasatta +1 patates!",
            lines = new[]
            {
                "N:Selam komşu! Tarlandaki patatesleri gördüm, toprağın bereketli.",
                "B:Hoş geldin. Sen de mi bu taraflara yerleşiyorsun?",
                "N:Köy meydanına küçük bir tezgâh açacağım. Fazla patatesini alırım, lazım olursa satarım.",
                "N:Bir de tarlana göz kulak olurum; hasatların daha bol çıkar.",
                "B:Anlaştık Nermin abla.",
            },
            offers = () => new List<NpcStation.Offer>
            {
                new NpcStation.Offer { title = "5 Patates sat", desc = () => "+" + Sell(20) + " altın",
                    can = () => Bag.Count("potato") >= 5, act = () => { Bag.Spend(new[] { new Cost("potato", 5) }); Coin.Add(Sell(20)); } },
                new NpcStation.Offer { title = "3 Patates al", desc = () => ItemDB.CostText(new[] { new Cost("gold", 15) }, true),
                    can = () => Coin.Total >= 15, act = () => { Coin.Spend(15); Bag.Add("potato", 3); } },
                new NpcStation.Offer { title = "Bereket", desc = () => "Nermin köydeyken her hasat +1 patates verir.", info = true },
            },
        },
        new Def
        {
            id = "hunter", name = "Avcı Kerem", character = "Caveman", prop = "Tent", pos = new Vector2(42.4f, 0.2f),
            propTint = new Color(0.9f, 0.8f, 0.65f),
            ready = () => GameState.BossDefeated,
            notice = "Avcı Kerem köy meydanında çadırını kurdu. Deri alır, demir satar.",
            lines = new[]
            {
                "N:Dead Eye'ı sen mi devirdin? Ormanda adın dilden dile dolaşıyor!",
                "B:Kolay olmadı. Sen kimsin?",
                "N:Kerem, avcıyım. Geyik derisine iyi para veririm; taş ocağından fazla demirim de var.",
                "N:Meydanın doğusuna çadırımı kuruyorum. İşin düşerse uğra.",
            },
            offers = () => new List<NpcStation.Offer>
            {
                new NpcStation.Offer { title = "5 Geyik Derisi sat", desc = () => "+" + Sell(35) + " altın",
                    can = () => Bag.Count("hide") >= 5, act = () => { Bag.Spend(new[] { new Cost("hide", 5) }); Coin.Add(Sell(35)); } },
                new NpcStation.Offer { title = "2 Demir al", desc = () => ItemDB.CostText(new[] { new Cost("gold", 40) }, true),
                    can = () => Coin.Total >= 40, act = () => { Coin.Spend(40); Bag.Add("iron", 2); } },
                new NpcStation.Offer { title = "2 Ayı Kapanı al", desc = () => ItemDB.CostText(new[] { new Cost("gold", 30) }, true),
                    can = () => Coin.Total >= 30, act = () => { Coin.Spend(30); Bag.Add("trap", 2); } },
            },
        },
        new Def
        {
            id = "healer", name = "Şifacı Ayla", character = "Monk2", prop = "Tent", pos = new Vector2(34.2f, 7.4f),
            propTint = new Color(1f, 0.95f, 1f),
            ready = () => GameState.BloodMoons >= 1,
            notice = "Şifacı Ayla köy meydanına yerleşti. Yaralarını sarar, iksir satar.",
            lines = new[]
            {
                "N:Kanlı Ay gecesini atlatmışsın... Çok az kişi bunu başarır.",
                "B:Zor bir geceydi. Yaralarım hâlâ sızlıyor.",
                "N:Ben Ayla, şifacıyım. Meydanda bir çadır kuracağım; yaraların için bana gel.",
                "N:Kanlı Ay her seferinde daha güçlü doğar. Hazırlıklı ol.",
            },
            offers = () => new List<NpcStation.Offer>
            {
                new NpcStation.Offer { title = "Yaraları sar", desc = () => "Canı tamamen doldurur  " + ItemDB.CostText(new[] { new Cost("gold", 15) }, true),
                    can = () => Coin.Total >= 15 && PlayerHurt(), act = () => { Coin.Spend(15); HealPlayer(); } },
                new NpcStation.Offer { title = "Şifa İksiri al", desc = () => ItemDB.CostText(new[] { new Cost("gold", 25) }, true),
                    can = () => Coin.Total >= 25, act = () => { Coin.Spend(25); Bag.Add("potion", 1); } },
                new NpcStation.Offer { title = "Güç Tonu al", desc = () => ItemDB.CostText(new[] { new Cost("gold", 35) }, true),
                    can = () => Coin.Total >= 35, act = () => { Coin.Spend(35); Bag.Add("tonic", 1); } },
            },
        },
    };

    static readonly string[] VillagerChars = { "Villager", "Villager3", "Child", "OldMan2", "Villager4" };
    static readonly Rect WanderArea = new Rect(36.2f, -2.6f, 4.4f, 5.4f);   // tezgâhların arasındaki orta şerit

    static bool PlayerHurt()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        var h = p != null ? p.GetComponent<Health>() : null;
        return h != null && h.Current < h.maxHealth - 0.5f;
    }

    static void HealPlayer()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        var h = p != null ? p.GetComponent<Health>() : null;
        if (h == null) return;
        h.Heal(h.maxHealth);
        FloatingText.Spawn((Vector2)p.transform.position + Vector2.up, "Yaraların sarıldı", new Color(0.6f, 1f, 0.6f), 45);
    }

    // ---------------- Kurulum: kale sahnesine kendiliğinden eklenir ----------------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name != "SampleScene") return;
        if (FindFirstObjectByType<VillageNpcs>() != null) return;
        new GameObject("VillageNpcs").AddComponent<VillageNpcs>();
    }

    WaveSpawner spawner;
    DialogueUI dialogue;
    bool arriving;
    readonly List<Transform> villagers = new List<Transform>();

    void Start()
    {
        spawner = FindFirstObjectByType<WaveSpawner>();
        dialogue = FindFirstObjectByType<DialogueUI>();
        foreach (var d in All) if (GameState.Villagers.Contains(d.id)) Place(d);
        RefreshVillagers();
        if (spawner != null) spawner.OnWaveEnded += OnWaveEnded;
    }

    void OnDestroy() { if (spawner != null) spawner.OnWaveEnded -= OnWaveEnded; }

    void OnWaveEnded()
    {
        if (arriving || !GameState.IntroDone) return;
        foreach (var d in All)
        {
            if (GameState.Villagers.Contains(d.id) || !d.ready()) continue;
            StartCoroutine(Arrive(d));
            return;   // dalga başına bir kişi
        }
    }

    public static Texture2D Sheet(string character) { return SkillAssets.Get<Texture2D>("npc/" + character + "/sheet"); }
    public static Sprite Face(string character) { return SkillAssets.Get<Sprite>("npc/" + character + "/face"); }

    IEnumerator Arrive(Def d)
    {
        arriving = true;
        if (spawner != null) spawner.HoldWaves = true;
        yield return new WaitForSeconds(5f);
        while (DialogueUI.Showing || UIBlock.Active || SceneTravel.Busy) yield return null;

        var playerGo = GameObject.FindGameObjectWithTag("Player");
        var controller = playerGo != null ? playerGo.GetComponent<PlayerController>() : null;
        var body = playerGo != null ? playerGo.GetComponent<Rigidbody2D>() : null;
        var animator = playerGo != null ? playerGo.GetComponent<Animator>() : null;
        /* diyalogda oyuncu yürüyebilir */
        if (body != null) body.linearVelocity = Vector2.zero;
        if (animator != null) animator.SetFloat("Speed", 0f);

        Vector2 pp = playerGo != null ? (Vector2)playerGo.transform.position : Vector2.zero;
        Sfx.Play("arrive", 0.8f);
        var npc = Forge.CreateNpc(pp + new Vector2(0f, -8f), Sheet(d.character));
        npc.name = d.name;
        yield return Walk(npc, pp + new Vector2(0f, -1.4f), 2.6f);

        var face = Face(d.character);
        if (dialogue != null)
        {
            foreach (var l in d.lines)
            {
                bool player = l.StartsWith("B:");
                yield return dialogue.ShowLine(player ? DialogueUI.PlayerSpeaker : d.name, player ? null : face, l.Substring(2));
            }
            dialogue.Hide();
        }

        if (controller != null) controller.enabled = true;
        if (spawner != null) spawner.HoldWaves = false;

        GameState.Villagers.Add(d.id);
        Notice.Show(d.notice, 5f);
        StartCoroutine(WalkAway(npc, d));
        arriving = false;
        SaveSystem.Save();
    }

    IEnumerator WalkAway(Transform npc, Def d)
    {
        yield return Walk(npc, (Vector2)npc.position + new Vector2(0f, -10f), 2.8f);
        if (npc != null) Destroy(npc.gameObject);
        Place(d);
        RefreshVillagers();
    }

    static IEnumerator Walk(Transform t, Vector2 to, float speed)
    {
        while (t != null && Vector2.Distance(t.position, to) > 0.05f)
        {
            t.position = Vector2.MoveTowards(t.position, to, speed * Time.deltaTime);
            yield return null;
        }
    }

    // Tezgâh + NPC'yi meydana yerleştir
    void Place(Def d)
    {
        if (GameObject.Find("Npc_" + d.id) != null) return;
        var root = new GameObject("Npc_" + d.id);
        root.transform.position = d.pos;

        var stall = new GameObject("Stall");
        stall.transform.SetParent(root.transform, false);
        var ssr = stall.AddComponent<SpriteRenderer>();
        ssr.sprite = Resources.Load<Sprite>("Build/" + d.prop);
        ssr.color = d.propTint;
        BuildingParts.Obstacle(stall);
        stall.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 2;
        var col = stall.AddComponent<BoxCollider2D>();
        if (ssr.sprite != null)
        {
            var b = ssr.sprite.bounds;
            col.size = new Vector2(b.size.x * 0.8f, b.size.y * 0.45f);
            col.offset = new Vector2(b.center.x, b.min.y + b.size.y * 0.25f);
        }

        var npc = Forge.CreateNpc(d.pos + new Vector2(0f, -1.6f), Sheet(d.character));
        npc.SetParent(root.transform, true);
        var st = root.AddComponent<NpcStation>();
        st.Setup(d.name, Face(d.character), npc, d.offers());
        Pathfinder.Rebuild();
    }

    // Köy kalabalıklaştıkça meydanda dolaşan köylüler (en fazla 4)
    void RefreshVillagers()
    {
        int want = Mathf.Min(4, GameState.Villagers.Count + (GameState.SmithArrived ? 1 : 0));
        for (int i = villagers.Count; i < want; i++)
        {
            string ch = VillagerChars[i % VillagerChars.Length];
            var v = Forge.CreateNpc(new Vector2(UnityEngine.Random.Range(WanderArea.xMin, WanderArea.xMax), UnityEngine.Random.Range(WanderArea.yMin, WanderArea.yMax)), Sheet(ch));
            v.name = "Koylu_" + ch;
            v.gameObject.AddComponent<VillagerWander>().area = WanderArea;
            villagers.Add(v);
        }
    }
}

// Meydanda dolaşan köylü: rastgele noktaya yürür, biraz bekler
public class VillagerWander : MonoBehaviour
{
    public Rect area;
    Vector2 target;
    float waitUntil;

    void Start() { target = transform.position; waitUntil = Time.time + UnityEngine.Random.Range(0.5f, 3f); }

    void Update()
    {
        if (Time.time < waitUntil) return;
        if (Vector2.Distance(transform.position, target) < 0.05f)
        {
            target = new Vector2(UnityEngine.Random.Range(area.xMin, area.xMax), UnityEngine.Random.Range(area.yMin, area.yMax));
            waitUntil = Time.time + UnityEngine.Random.Range(2f, 6f);
            return;
        }
        transform.position = Vector2.MoveTowards(transform.position, target, 1.1f * Time.deltaTime);
    }
}

// Konuşulabilen NPC: yaklaşınca [E] ipucu, alışveriş penceresi
public class NpcStation : MonoBehaviour
{
    public class Offer
    {
        public string title;
        public Func<string> desc;
        public Func<bool> can;
        public Action act;
        public bool info;      // sadece bilgi satırı (buton yok)
    }

    string npcName;
    Sprite face;
    Transform npc, player;
    List<Offer> offers;
    Camera cam;
    Text prompt;
    GameObject window;
    readonly List<Text> descs = new List<Text>();
    readonly List<Button> buttons = new List<Button>();
    int openedFrame;
    static int openCount;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { openCount = 0; }

    public void Setup(string n, Sprite f, Transform npcT, List<Offer> list)
    {
        npcName = n; face = f; npc = npcT; offers = list;
    }

    Vector2 Spot => npc != null ? (Vector2)npc.position : (Vector2)transform.position;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;
        var canvas = UIBuild.GetCanvas();
        prompt = UIBuild.BodyText(npcName + "Prompt", canvas.transform, 22, Color.white, TextAnchor.MiddleCenter);
        prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
        prompt.gameObject.AddComponent<Outline>().effectColor = Color.black;
        prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = Vector2.zero;
        prompt.rectTransform.sizeDelta = new Vector2(500f, 36f);
        prompt.text = "[E] " + npcName;
        prompt.enabled = false;
        BuildWindow(canvas);
    }

    void BuildWindow(Canvas canvas)
    {
        float rowH = 84f;
        float h = 200f + offers.Count * (rowH + 10f);
        var win = UIBuild.Panel(npcName + "Window", canvas.transform, "nine_path_bg");
        window = win.gameObject;
        var rt = win.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(760f, h);
        rt.anchoredPosition = new Vector2(0f, 20f);

        var frame = UIBuild.Panel("FaceFrame", win.transform, "FacesetBox");
        var frt = frame.rectTransform;
        frt.anchorMin = frt.anchorMax = new Vector2(0f, 1f);
        frt.pivot = new Vector2(0f, 1f);
        frt.anchoredPosition = new Vector2(34f, -28f);
        frt.sizeDelta = new Vector2(96f, 96f);
        var fi = UIBuild.Image("Face", frame.transform, Color.white);
        fi.sprite = face; fi.preserveAspect = true; fi.enabled = face != null;
        UIBuild.Stretch(fi.rectTransform, new Vector2(12f, 12f), new Vector2(-12f, -12f));

        var title = UIBuild.Text("Title", win.transform, null, 40, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleLeft);
        title.text = npcName.ToUpperInvariant();
        title.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0f, 1f);
        var trt = title.rectTransform;
        trt.anchorMin = trt.anchorMax = new Vector2(0f, 1f);
        trt.pivot = new Vector2(0f, 1f);
        trt.anchoredPosition = new Vector2(150f, -50f);
        trt.sizeDelta = new Vector2(560f, 56f);

        float y = h / 2f - 150f - rowH / 2f;
        for (int i = 0; i < offers.Count; i++)
        {
            var o = offers[i];
            var row = UIBuild.Panel("Offer" + i, win.transform, "nine_path_panel_interior");
            var rrt = row.rectTransform;
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.sizeDelta = new Vector2(680f, rowH);
            rrt.anchoredPosition = new Vector2(0f, y - i * (rowH + 10f));

            var name = UIBuild.Text("Name", row.transform, null, 24, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.UpperLeft);
            name.text = o.title;
            UIBuild.Stretch(name.rectTransform, new Vector2(20f, 40f), new Vector2(-170f, -10f));
            var desc = UIBuild.BodyText("Desc", row.transform, 19, new Color(0.92f, 0.9f, 0.84f), TextAnchor.LowerLeft);
            desc.supportRichText = true;
            UIBuild.Stretch(desc.rectTransform, new Vector2(20f, 10f), new Vector2(-170f, -42f));
            descs.Add(desc);

            if (o.info) { buttons.Add(null); continue; }
            var captured = o;
            var btn = MenuUI.MakeButton("AL", row.transform, UIBuild.DefaultFont, new Vector2(140f, 56f), new Vector2(255f, 0f), () => Buy(captured));
            if (o.title.Contains("sat")) btn.GetComponentInChildren<Text>().text = "SAT";
            else if (o.title.Contains("sar")) btn.GetComponentInChildren<Text>().text = "TEDAVİ";
            buttons.Add(btn);
        }

        var hint = UIBuild.BodyText("Hint", win.transform, 20, new Color(0.95f, 0.9f, 0.8f), TextAnchor.MiddleCenter);
        var hrt = hint.rectTransform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0f);
        hrt.pivot = new Vector2(0.5f, 0f);
        hrt.sizeDelta = new Vector2(700f, 36f);
        hrt.anchoredPosition = new Vector2(0f, 22f);
        hint.text = "[E] / [ESC] kapat";

        window.SetActive(false);
    }

    void Buy(Offer o)
    {
        if (o.can != null && !o.can()) return;
        o.act?.Invoke();
        Sfx.Play("coin");
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < offers.Count; i++)
        {
            descs[i].text = offers[i].desc != null ? offers[i].desc() : "";
            var b = buttons[i];
            if (b == null) continue;
            bool ok = offers[i].can == null || offers[i].can();
            b.interactable = ok;
            var img = b.GetComponent<Image>();
            if (img != null) img.color = ok ? Color.white : new Color(0.6f, 0.6f, 0.6f, 1f);
        }
    }

    void SetOpen(bool on)
    {
        if (window == null || window.activeSelf == on) return;
        window.SetActive(on);
        openCount += on ? 1 : -1;
        UIBlock.SmithOpen = openCount > 0;
        if (on) { openedFrame = Time.frameCount; Refresh(); }
    }

    void Update()
    {
        if (prompt == null || player == null) return;
        bool near = Vector2.Distance(player.position, Spot) < 2f;

        if (window.activeSelf)
        {
            prompt.enabled = false;
            if (Time.frameCount == openedFrame) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { UIBlock.EscFrame = Time.frameCount; SetOpen(false); }
            else if (Input.GetKeyDown(Keybinds.Interact) || !near) SetOpen(false);
            else if (Time.frameCount % 15 == 0) Refresh();
            return;
        }

        bool can = near && Time.timeScale > 0f && !UIBlock.Active && !DialogueUI.Showing;
        prompt.enabled = can;
        if (!can) return;
        Vector2 sp = cam.WorldToScreenPoint(Spot + Vector2.up * 1.1f);
        float scale = prompt.canvas != null ? prompt.canvas.scaleFactor : 1f;
        prompt.rectTransform.anchoredPosition = sp / scale;
        if (Input.GetKeyDown(Keybinds.Interact)) SetOpen(true);
    }

    void OnDestroy()
    {
        if (window != null && window.activeSelf) { openCount = Mathf.Max(0, openCount - 1); UIBlock.SmithOpen = openCount > 0; }
        if (prompt != null) Destroy(prompt.gameObject);
    }
}
