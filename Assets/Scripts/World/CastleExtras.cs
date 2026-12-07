using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Kale sahnesindeki ek içerikler: ev seviyeleri, dedenin günlük sayfaları, görevler, tarla.
// Günlük ve görev metinleri yapay zekayla yazıldı (oyun sonu listesine girecek).
public class CastleExtras : MonoBehaviour
{
    public DialogueUI dialogue;
    public Sprite dedeFace;
    public Transform house;

    // ---------------- Dedenin günlüğü ----------------
    public static readonly string[] Pages =
    {
        "Bu taş ocağını ilk kazdığımda ellerim kan içindeydi. Demir damarı batıya doğru uzanır; sabırlı ol, kazma sesi seni yormasın.",
        "Köy bir zamanlar kalabalıktı. Ayılar gelince herkes göçtü. Bir gün meydan yine dolar, ben buna hep inandım.",
        "Tarlaları ninen ekerdi. Patatesi en çok sen severdin; küçükken çiğ çiğ yemeye çalışırdın, hatırlar mısın?",
        "Ayıların yuvası güneybatıdaki ormanda. Kızıl ay doğduğunda gözleri kor gibi yanar. Oraya asla hazırlıksız gitme.",
        "Nehrin öte yanındaki orman eskiden bizimdi. Köprüyü ben yıktım evlat; onları durdurmanın tek yolu buydu.",
        "Kanlı Ay her döndüğünde daha da azgın gelir. Evini güçlendir, duvarlarını sağlam tut. Bu toprak artık senin. Seni seviyorum.",
    };
    // hücre koordinatları (CastleExpand ile aynı ızgara)
    static readonly Vector2Int[] PageCells =
    {
        new Vector2Int(-40, 8), new Vector2Int(35, -3), new Vector2Int(26, -20),
        new Vector2Int(-39, -25), new Vector2Int(-20, 25), new Vector2Int(5, 35),
    };

    // ---------------- Görevler ----------------
    class Quest
    {
        public string id, text;
        public System.Func<bool> done;
        public int gold, points;
    }
    readonly List<Quest> quests = new List<Quest>();

    // ---------------- Tarla ----------------
    public const float GrowTime = 150f;
    static readonly Vector2Int[] FarmCells =
    {
        new Vector2Int(23, -28), new Vector2Int(26, -28), new Vector2Int(29, -28),
        new Vector2Int(23, -25), new Vector2Int(26, -25), new Vector2Int(29, -25),
        new Vector2Int(36, -28), new Vector2Int(39, -28), new Vector2Int(42, -28),
        new Vector2Int(36, -25), new Vector2Int(39, -25), new Vector2Int(42, -25),
    };

    Transform player;
    Camera cam;
    Text prompt, tracker;
    GameObject journalWindow;
    Text journalText;
    UnityEngine.Tilemaps.Tilemap grid;
    readonly List<GameObject> pageObjs = new List<GameObject>();
    readonly List<FarmPlot> plots = new List<FarmPlot>();
    float houseHold;
    float interactDownAt = -10f, sleepConfirmUntil;
    float baseHouseMax = -1f;
    Health houseHealth;
    readonly List<GameObject> houseDeco = new List<GameObject>();

    Vector2 Cell(Vector2Int c) { return grid != null ? (Vector2)grid.GetCellCenterWorld(new Vector3Int(c.x, c.y, 0)) : (Vector2)c; }
    public Vector2 Door => house != null ? (Vector2)house.position + new Vector2(-0.9f, -1.3f) : Vector2.zero;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;
        var g = GameObject.Find("Grid/Ground");
        if (g != null) grid = g.GetComponent<UnityEngine.Tilemaps.Tilemap>();
        if (house == null) { var h = GameObject.Find("CastleTarget"); if (h != null) house = h.transform; }
        if (house != null) houseHealth = house.GetComponent<Health>();

        var canvas = UIBuild.GetCanvas();
        prompt = UIBuild.BodyText("ExtrasPrompt", canvas.transform, 22, Color.white, TextAnchor.MiddleCenter);
        prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
        prompt.supportRichText = true;
        prompt.gameObject.AddComponent<Outline>().effectColor = Color.black;
        prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = Vector2.zero;
        prompt.rectTransform.sizeDelta = new Vector2(700f, 60f);
        prompt.enabled = false;

        tracker = UIBuild.BodyText("QuestTracker", canvas.transform, 19, new Color(1f, 0.95f, 0.85f), TextAnchor.UpperRight);
        tracker.supportRichText = true;
        tracker.horizontalOverflow = HorizontalWrapMode.Overflow;
        tracker.gameObject.AddComponent<Outline>().effectColor = Color.black;
        var trt = tracker.rectTransform;
        trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(1f, 1f);
        trt.anchoredPosition = new Vector2(-24f, -146f);
        trt.sizeDelta = new Vector2(460f, 120f);

        BuildJournalWindow(canvas);
        SetupQuests();
        SpawnPages();
        SpawnFarm();
        StartCoroutine(ApplyHouseLater());
    }

    // ================= Ev seviyesi =================
    public static Cost[] HouseCost(int toLevel)
    {
        return toLevel == 2
            ? new[] { new Cost("wood", 40), new Cost("stone", 25), new Cost("gold", 100) }
            : new[] { new Cost("wood", 80), new Cost("stone", 50), new Cost("iron", 10), new Cost("gold", 300) };
    }

    IEnumerator ApplyHouseLater()
    {
        yield return null;   // CastleState kaydı geri yüklesin
        if (houseHealth != null) baseHouseMax = houseHealth.maxHealth;
        ApplyHouse();
    }

    void ApplyHouse()
    {
        if (houseHealth != null && baseHouseMax > 0f)
            houseHealth.SetMax(baseHouseMax * (1f + 0.5f * (GameState.HouseLevel - 1)));
        foreach (var d in houseDeco) if (d != null) Destroy(d);
        houseDeco.Clear();
        if (house == null) return;
        if (GameState.HouseLevel >= 2)
        {
            Deco("Build/Lantern", Door + new Vector2(-1.4f, 0.3f));
            Deco("Build/Lantern", Door + new Vector2(1.4f, 0.3f));
        }
        if (GameState.HouseLevel >= 3)
        {
            Deco("Build/Chest", Door + new Vector2(2.6f, 0.6f));
            Deco("Build/Campfire", Door + new Vector2(-2.8f, -0.4f));
        }
    }

    void Deco(string sprite, Vector2 pos)
    {
        var go = new GameObject("HouseDeco");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>(sprite);
        go.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 2;
        houseDeco.Add(go);
    }

    bool HousePrompt()
    {
        if (house == null) return false;
        if (Vector2.Distance(player.position, Door) > 1.8f) return false;
        // Kısa bas: uyu (Stardew gibi yeni güne geç). Basılı tut: evi geliştir.
        string sleepLine = sleepConfirmUntil > Time.time ? "<color=#ffd25a>Uyumak için tekrar [E]</color>" : "[E] bas: uyu (sabaha geç)";
        if (Input.GetKeyDown(Keybinds.Interact)) interactDownAt = Time.time;
        if (Input.GetKeyUp(Keybinds.Interact) && Time.time - interactDownAt < 0.3f) TrySleep();
        if (GameState.HouseLevel >= 3) { ShowPrompt(Door + Vector2.up * 1.4f, sleepLine); return true; }
        int next = GameState.HouseLevel + 1;
        var cost = HouseCost(next);
        bool has = Bag.Has(cost);
        string unlock = next == 2 ? "Taş Kule, Ateş Kulesi, Asker Çadırı, +%50 ev canı" : "Kristal Kule, Mancınık, +%100 ev canı";
        ShowPrompt(Door + Vector2.up * 1.4f, "Ev Seviye " + GameState.HouseLevel + " → " + next + "  <size=17>(" + unlock + ")</size>\n" +
            (has ? "[E] basılı tut: geliştir   " : "Gereken: ") + ItemDB.CostText(cost, true) + "\n" + sleepLine);
        if (has && Input.GetKey(Keybinds.Interact))
        {
            houseHold += Time.deltaTime;
            if (houseHold >= 1.2f && Bag.Spend(cost))
            {
                houseHold = 0f;
                GameState.HouseLevel = next;
                ApplyHouse();
                if (houseHealth != null) houseHealth.Heal(houseHealth.maxHealth);
                GameFx.Smoke(house.position, 2.2f);
                GameFx.Shake(0.12f);
                Sfx.Play("upgrade");
                Notice.Show("Evin " + next + ". seviyeye çıktı! Yeni yapılar açıldı: " + unlock, 4f);
            }
        }
        else houseHold = 0f;
        return true;
    }

    void TrySleep()
    {
        if (GameClock.Sleeping) return;
        if (DayNight.BloodMoonActive) { Notice.Show("Kanlı Ay sürerken uyuyamazsın!"); return; }
        var sp = FindFirstObjectByType<WaveSpawner>();
        if (sp != null && sp.WaveActive) { Notice.Show("Ayılar saldırırken uyuyamazsın!"); return; }
        if (sleepConfirmUntil > Time.time) { sleepConfirmUntil = 0f; GameClock.Sleep(); }
        else sleepConfirmUntil = Time.time + 3f;
    }

    // ================= Günlük =================
    void SpawnPages()
    {
        var icon = Resources.Load<Sprite>("Items/page");
        for (int i = 0; i < PageCells.Length; i++)
        {
            if (GameState.JournalPages.Contains(i)) { pageObjs.Add(null); continue; }
            var go = new GameObject("GunlukSayfasi_" + (i + 1));
            go.transform.position = Cell(PageCells[i]);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = icon;
            sr.sortingOrder = 1;
            pageObjs.Add(go);
        }
    }

    bool PagePrompt()
    {
        for (int i = 0; i < pageObjs.Count; i++)
        {
            var go = pageObjs[i];
            if (go == null) continue;
            if (Vector2.Distance(player.position, go.transform.position) > 1.3f) continue;
            ShowPrompt((Vector2)go.transform.position + Vector2.up * 0.8f, "[E] Dedenin günlük sayfası");
            if (Input.GetKeyDown(Keybinds.Interact)) StartCoroutine(ReadPage(i));
            return true;
        }
        return false;
    }

    IEnumerator ReadPage(int i)
    {
        var go = pageObjs[i];
        pageObjs[i] = null;
        if (go != null) { GameFx.HitSpark(go.transform.position, 0.5f); Destroy(go); }
        GameState.JournalPages.Add(i);
        if (dialogue != null)
        {
            yield return dialogue.ShowLine("Dedenin Günlüğü (" + GameState.JournalPages.Count + "/" + Pages.Length + ")", dedeFace, Pages[i]);
            dialogue.Hide();
        }
        Notice.Show("Günlük sayfası bulundu (" + GameState.JournalPages.Count + "/" + Pages.Length + "). [J] ile tekrar oku.", 3f);
    }

    void BuildJournalWindow(Canvas canvas)
    {
        var win = UIBuild.Panel("JournalWindow", canvas.transform);
        journalWindow = win.gameObject;
        var rt = win.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(900f, 700f);
        var title = UIBuild.Text("Title", win.transform, UIBuild.DefaultFont, 34, FontStyle.Normal, new Color(1f, 0.85f, 0.5f), TextAnchor.UpperCenter);
        UIBuild.Stretch(title.rectTransform, new Vector2(20f, 20f), new Vector2(-20f, -24f));
        title.text = "DEDENİN GÜNLÜĞÜ";
        journalText = UIBuild.BodyText("Body", win.transform, 20, Color.white, TextAnchor.UpperLeft);
        journalText.supportRichText = true;
        UIBuild.Stretch(journalText.rectTransform, new Vector2(40f, 60f), new Vector2(-40f, -90f));
        var hint = UIBuild.BodyText("Hint", win.transform, 18, new Color(0.9f, 0.85f, 0.75f), TextAnchor.LowerCenter);
        UIBuild.Stretch(hint.rectTransform, new Vector2(20f, 20f), new Vector2(-20f, -20f));
        hint.text = "[J] / ESC kapat";
        journalWindow.SetActive(false);
    }

    void ToggleJournal(bool on)
    {
        journalWindow.SetActive(on);
        UIBlock.SmithOpen = on;   // oyun girdilerini kilitler
        if (!on) return;
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < Pages.Length; i++)
        {
            sb.Append("<color=#ffd890>Sayfa ").Append(i + 1).Append(":</color> ");
            sb.Append(GameState.JournalPages.Contains(i) ? Pages[i] : "<color=#888888>??? (henüz bulunmadı)</color>");
            sb.Append("\n\n");
        }
        journalText.text = sb.ToString();
    }

    // ================= Görevler =================
    void SetupQuests()
    {
        quests.Add(new Quest { id = "iron", text = "Batıdaki taş ocağından 3 demir çıkar", done = () => Bag.Count("iron") >= 3 || GameState.WeaponTier > 0, gold = 50 });
        quests.Add(new Quest { id = "weapon", text = "Demirci Usta'da silahını geliştir", done = () => GameState.WeaponTier >= 1, gold = 80 });
        quests.Add(new Quest { id = "house2", text = "Evini 2. seviyeye çıkar (kapıda [E])", done = () => GameState.HouseLevel >= 2, gold = 100 });
        quests.Add(new Quest { id = "farm", text = "Güneydoğudaki tarlada ekin ek ve hasat et", done = () => GameState.Harvests >= 1, gold = 60 });
        quests.Add(new Quest { id = "elder", text = "Güneybatı ormanındaki Yaşlı Boz'u yen", done = () => GameState.QuestsDone.Contains("elder_bear_dead"), gold = 80 });
        quests.Add(new Quest { id = "pages3", text = "Dedenin günlüğünden 3 sayfa bul", done = () => GameState.JournalPages.Count >= 3, points = 1 });
        quests.Add(new Quest { id = "blood1", text = "İlk Kanlı Ay'ı atlat", done = () => GameState.BloodMoons >= 1, gold = 150 });
        quests.Add(new Quest { id = "bridge", text = "Kuzeydeki yıkık köprüyü onar", done = () => GameState.BridgeRepaired, gold = 100 });
        quests.Add(new Quest { id = "house3", text = "Evini 3. seviyeye çıkar", done = () => GameState.HouseLevel >= 3, gold = 200 });
        quests.Add(new Quest { id = "pages6", text = "Dedenin günlüğünün tamamını bul", done = () => GameState.JournalPages.Count >= Pages.Length, points = 2 });
    }

    void UpdateQuests()
    {
        var sb = new System.Text.StringBuilder();
        int shown = 0;
        foreach (var q in quests)
        {
            if (GameState.QuestsDone.Contains(q.id)) continue;
            if (q.done())
            {
                GameState.QuestsDone.Add(q.id);
                if (q.gold > 0) Coin.Add(q.gold);
                if (q.points > 0) Progression.AddPoints(q.points);
                Notice.Show("Görev tamam: " + q.text + "  (+" + (q.gold > 0 ? q.gold + " altın" : q.points + " yetenek puanı") + ")", 3.5f);
                continue;
            }
            if (shown < 2) { sb.Append("• ").Append(q.text).Append('\n'); shown++; }
        }
        bool show = GameState.IntroDone && shown > 0 && !DialogueUI.Showing;
        tracker.enabled = show;
        if (show) tracker.text = "<color=#ffd25a>GÖREVLER</color>  <size=15>[J] günlük</size>\n" + sb;
    }

    // ================= Tarla =================
    void SpawnFarm()
    {
        var plant = Resources.Load<Sprite>("Farm/plant");
        Sprite[] frames = null;
        if (plant != null && plant.texture.isReadable)
        {
            frames = new Sprite[4];
            for (int i = 0; i < 4; i++)
                frames[i] = Sprite.Create(plant.texture, new Rect(i * 16, 0, 16, 16), new Vector2(0.5f, 0.3f), 16f);
        }
        for (int i = 0; i < FarmCells.Length; i++)
        {
            var go = new GameObject("Tarla_" + i);
            go.transform.position = Cell(FarmCells[i]);
            var fp = go.AddComponent<FarmPlot>();
            fp.index = i;
            fp.frames = frames;
            plots.Add(fp);
        }
    }

    bool FarmPrompt()
    {
        FarmPlot best = null;
        float bd = 1.1f;
        foreach (var f in plots)
        {
            float d = Vector2.Distance(player.position, f.transform.position);
            if (d < bd) { bd = d; best = f; }
        }
        if (best == null) return false;
        string txt = best.Empty ? "[E] Patates ek" : best.Ripe ? "[E] Hasat et" : "Büyüyor... %" + Mathf.RoundToInt(best.Progress * 100f);
        ShowPrompt((Vector2)best.transform.position + Vector2.up * 0.9f, txt);
        if (Input.GetKeyDown(Keybinds.Interact))
        {
            if (best.Empty) best.Plant();
            else if (best.Ripe) best.Harvest();
        }
        return true;
    }

    // ================= Ortak =================
    void ShowPrompt(Vector2 world, string text)
    {
        prompt.enabled = true;
        prompt.text = text;
        Vector2 sp = cam.WorldToScreenPoint(world);
        float scale = prompt.canvas != null ? prompt.canvas.scaleFactor : 1f;
        prompt.rectTransform.anchoredPosition = sp / scale;
    }

    void Update()
    {
        if (player == null || prompt == null) return;
        UpdateQuests();

        if (journalWindow.activeSelf)
        {
            if (Input.GetKeyDown(Keybinds.Journal)) ToggleJournal(false);
            else if (Input.GetKeyDown(KeyCode.Escape)) { UIBlock.EscFrame = Time.frameCount; ToggleJournal(false); }
            return;
        }

        prompt.enabled = false;
        if (Time.timeScale == 0f || UIBlock.Active || DialogueUI.Showing) return;
        if (Input.GetKeyDown(Keybinds.Journal)) { ToggleJournal(true); return; }

        if (HousePrompt()) return;
        if (PagePrompt()) return;
        FarmPrompt();

        // Ev 3. seviye: dalga yokken yavaşça onarılır
        if (GameState.HouseLevel >= 3 && houseHealth != null && !houseHealth.IsDead && houseHealth.Current < houseHealth.maxHealth && Enemy.All.Count == 0)
            houseHealth.Heal(Time.deltaTime * 2f);
    }

    void OnDestroy() { UIBlock.SmithOpen = false; }
}

// Tek tarla hücresi: boş -> ekili (tohum) -> filiz -> olgun
public class FarmPlot : MonoBehaviour
{
    public int index;
    public Sprite[] frames;
    SpriteRenderer soil, crop;

    public bool Empty => !GameState.FarmPlantedAt.ContainsKey(index);
    public float Progress => Empty ? 0f : Mathf.Clamp01((Time.time - GameState.FarmPlantedAt[index]) / CastleExtras.GrowTime);
    public bool Ripe => !Empty && Progress >= 1f;

    void Start()
    {
        var s = new GameObject("Soil");
        s.transform.SetParent(transform, false);
        soil = s.AddComponent<SpriteRenderer>();
        soil.sprite = Resources.Load<Sprite>("Farm/seed");
        soil.sortingOrder = 0;
        var c = new GameObject("Crop");
        c.transform.SetParent(transform, false);
        crop = c.AddComponent<SpriteRenderer>();
        crop.sortingOrder = 1;
    }

    public void Plant()
    {
        GameState.FarmPlantedAt[index] = Time.time;
        GameFx.Smoke(transform.position, 0.4f);
        Sfx.Play("plant", 0.8f);
    }

    public void Harvest()
    {
        GameState.FarmPlantedAt.Remove(index);
        GameState.Harvests++;
        int crop = 2 + (GameState.Villagers.Contains("farmer") ? 1 : 0);   // Çiftçi Nermin: bereket
        Sfx.Play("harvest", 0.8f);
        Bag.Add("potato", crop);
        FloatingText.Spawn((Vector2)transform.position + Vector2.up * 0.6f, "+" + crop + " " + ItemDB.Name("potato"), new Color(1f, 0.9f, 0.6f), 60);
        GameFx.Smoke(transform.position, 0.4f);
    }

    void Update()
    {
        if (soil == null) return;
        soil.enabled = !Empty && Progress < 0.25f;
        float p = Progress;
        crop.enabled = !Empty && p >= 0.25f;
        if (!crop.enabled || frames == null) return;
        int f = (int)(Time.time * 3f + index) % 4;
        crop.sprite = frames[f];
        float sc = p >= 1f ? 1.15f : Mathf.Lerp(0.5f, 0.95f, (p - 0.25f) / 0.75f);
        crop.transform.localScale = Vector3.one * sc;
        crop.color = p >= 1f ? Color.Lerp(Color.white, new Color(1f, 1f, 0.6f), 0.5f + 0.5f * Mathf.Sin(Time.time * 4f)) : Color.white;
    }
}

// Düşman çeşitleri (dalgalarda): hızlı yavru, zırhlı ayı
public class EnemyVariant : MonoBehaviour
{
    public float hpMul = 1f;
    public Color tint = Color.white;
    SpriteRenderer[] srs;

    IEnumerator Start()
    {
        yield return null;
        var h = GetComponent<Health>();
        if (h != null && hpMul != 1f) { h.SetMax(h.maxHealth * hpMul); h.Heal(h.maxHealth); }
    }

    void LateUpdate()
    {
        if (srs == null) srs = GetComponentsInChildren<SpriteRenderer>();
        foreach (var sr in srs) if (sr != null && sr.color == Color.white) sr.color = tint;
    }

    public static void Apply(Enemy e, int wave)
    {
        if (e == null) return;
        float r = Random.value;
        if (wave >= 6 && r < 0.15f)
        {
            var v = e.gameObject.AddComponent<EnemyVariant>();
            v.hpMul = 2.2f; v.tint = new Color(0.7f, 0.75f, 0.85f);
            e.transform.localScale *= 1.25f;
            e.moveSpeed *= 0.75f;
            e.attackDamage *= 1.4f;
            e.knockbackResist = Mathf.Max(e.knockbackResist, 0.6f);
        }
        else if (wave >= 4 && r < 0.35f)
        {
            var v = e.gameObject.AddComponent<EnemyVariant>();
            v.hpMul = 0.5f; v.tint = new Color(1f, 0.9f, 0.7f);
            e.transform.localScale *= 0.75f;
            e.moveSpeed *= 1.5f;
            e.attackDamage *= 0.7f;
        }
    }
}

