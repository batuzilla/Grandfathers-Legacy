using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// ===================================================================================
// Çalışma tezgâhı: yanında [E] ile açılan üretim penceresi.
// Aletler (demir balta/kazma), kalıcı ekipman (bileği taşı, deri zırh), iksirler (şifa, güç),
// savaş eşyaları (bomba, ayı kapanı) ve yapıları onarma.
// Kullanım tuşları: [H] şifa iksiri / patates   [Y] güç tonu   [Z] bomba fırlat   [T] kapan kur
// ===================================================================================

public static class WorkbenchRecipes
{
    public class Recipe
    {
        public string id, category, desc;
        public int amount = 1;
        public bool unique;        // kalıcı eşya: bir tane yeter
        public bool action;        // eşya vermez, hemen bir şey yapar (onarım)
        public Cost[] cost;
    }

    static Cost[] C(params object[] a)
    {
        var list = new Cost[a.Length / 2];
        for (int i = 0; i < list.Length; i++) list[i] = new Cost((string)a[i * 2], (int)a[i * 2 + 1]);
        return list;
    }

    public static readonly Recipe[] All =
    {
        new Recipe { id = "iron_axe",     category = "ALET",    unique = true, desc = "Ağaçları 2 kat hızlı keser.",             cost = C("wood", 4, "iron", 2) },
        new Recipe { id = "iron_pickaxe", category = "ALET",    unique = true, desc = "Kaya ve demiri 2 kat hızlı kırar.",       cost = C("wood", 4, "iron", 3) },
        new Recipe { id = "whetstone",    category = "EKİPMAN", unique = true, desc = "Kalıcı: verdiğin hasar +%10.",            cost = C("stone", 8, "iron", 2, "gold", 40) },
        new Recipe { id = "leather",      category = "EKİPMAN", unique = true, desc = "Kalıcı: aldığın hasar -%12.",             cost = C("hide", 8, "iron", 2) },
        new Recipe { id = "potion",       category = "İKSİR",   amount = 2,    desc = "[H] iç: +60 can.",                        cost = C("potato", 3, "gold", 10) },
        new Recipe { id = "tonic",        category = "İKSİR",                  desc = "[Y] iç: 60 sn boyunca +%30 hasar.",       cost = C("potato", 2, "iron", 1) },
        new Recipe { id = "bomb",         category = "SAVAŞ",   amount = 2,    desc = "[Z] fare yönüne fırlat: alan hasarı.",    cost = C("iron", 1, "pebble", 3, "wood", 2) },
        new Recipe { id = "trap",         category = "SAVAŞ",   amount = 2,    desc = "[T] ayağının dibine kur: basan sersemler.", cost = C("iron", 1, "wood", 3) },
        new Recipe { id = "repair",       category = "ONARIM",  action = true, desc = "Hasarlı tüm yapıları %50 onarır.",        cost = C("wood", 6, "stone", 6) },
    };

    // Zorluk: üretim maliyeti çarpanı (altın hariç)
    public static Cost[] CostOf(Recipe r)
    {
        var list = new Cost[r.cost.Length];
        for (int i = 0; i < list.Length; i++)
        {
            int n = r.cost[i].id == "gold" ? r.cost[i].amount : Mathf.Max(1, Mathf.RoundToInt(r.cost[i].amount * Difficulty.CraftCost));
            list[i] = new Cost(r.cost[i].id, n);
        }
        return list;
    }

    public static bool CanCraft(Recipe r, out string why)
    {
        why = "";
        if (r.unique && Bag.Count(r.id) > 0) { why = "Var"; return false; }
        if (r.action && Consumables.DamagedBuildings().Count == 0) { why = "Hasar yok"; return false; }
        if (!Bag.Has(CostOf(r))) { why = "Malzeme yok"; return false; }
        return true;
    }

    public static bool Craft(Recipe r)
    {
        string why;
        if (!CanCraft(r, out why) || !Bag.Spend(CostOf(r))) return false;
        if (r.action) Consumables.RepairAll(0.5f);
        else Bag.Add(r.id, r.amount);
        return true;
    }
}

// Ekipman ve iksir etkileri: PlayerClass.DamageMul / DamageTakenMul buradan çarpan alır.
public static class Consumables
{
    public static float TonicUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { TonicUntil = 0f; }

    public static bool TonicActive => Time.time < TonicUntil;
    public static float DamageMul => (Bag.Count("whetstone") > 0 ? 1.1f : 1f) * (TonicActive ? 1.3f : 1f);
    public static float DamageTakenMul => Bag.Count("leather") > 0 ? 0.88f : 1f;

    // Demir aletler: süre çarpanı (normal alete göre)
    public static float ToolTimeMul(string tool)
    {
        if (tool == "axe" && InventoryController.HeldTool == "iron_axe") return 0.5f;
        if (tool == "pickaxe" && InventoryController.HeldTool == "iron_pickaxe") return 0.5f;
        return 1f;
    }

    // Oyuncunun kurduğu yapılar ve ev (oyuncu, düşman, asker, hayvan hariç)
    public static List<Health> DamagedBuildings()
    {
        var list = new List<Health>();
        foreach (var h in Object.FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (h == null || h.IsDead || h.Current >= h.maxHealth - 0.5f) continue;
            if (h.CompareTag("Player") || h.GetComponent<Enemy>() != null || h.GetComponent<Soldier>() != null
                || h.GetComponent<Minion>() != null || h.GetComponent<Deer>() != null || h.GetComponent<WanderAnimal>() != null) continue;
            list.Add(h);
        }
        return list;
    }

    public static void RepairAll(float ratio)
    {
        var list = DamagedBuildings();
        foreach (var h in list)
        {
            h.Heal(h.maxHealth * ratio);
            GameFx.Smoke(h.transform.position, 0.6f);
        }
        Notice.Show(list.Count + " yapı onarıldı.", 2.5f);
    }
}

// Tezgâh nesnesi: yaklaşınca ipucu, [E] ile pencere
public class Workbench : MonoBehaviour
{
    Transform player;
    float hintCooldown;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) player = p.transform; return; }
        bool near = Vector2.Distance(player.position, transform.position) < 1.7f;
        if (!near || Time.timeScale == 0f || DialogueUI.Showing) return;
        if (WorkbenchUI.IsOpen) return;
        if (UIBlock.Active) return;
        if (Time.time > hintCooldown)
        {
            hintCooldown = Time.time + 6f;
            FloatingText.Spawn((Vector2)transform.position + Vector2.up * 1.2f, "[E] Tezgâh", new Color(1f, 0.9f, 0.6f), 40);
        }
        if (Input.GetKeyDown(Keybinds.Interact)) WorkbenchUI.Open();
    }
}

// Üretim penceresi (tek örnek, ilk açılışta kurulur)
public class WorkbenchUI : MonoBehaviour
{
    static WorkbenchUI inst;
    public static bool IsOpen => inst != null && inst.window != null && inst.window.activeSelf;

    GameObject window;
    readonly List<Text> costs = new List<Text>();
    readonly List<Button> buttons = new List<Button>();
    readonly List<Text> labels = new List<Text>();
    readonly List<Text> owned = new List<Text>();
    int openedFrame;

    const float RowW = 560f, RowH = 104f, Gap = 12f;

    public static void Open()
    {
        if (inst == null)
        {
            var go = new GameObject("WorkbenchUI");
            inst = go.AddComponent<WorkbenchUI>();
            inst.Build();
        }
        inst.window.SetActive(true);
        inst.openedFrame = Time.frameCount;
        UIBlock.WorkbenchOpen = true;
        inst.Refresh();
    }

    void Close()
    {
        window.SetActive(false);
        UIBlock.WorkbenchOpen = false;
    }

    void OnDestroy()
    {
        Bag.Changed -= Refresh;
        UIBlock.WorkbenchOpen = false;
        if (inst == this) inst = null;
    }

    void Build()
    {
        MenuUI.EnsureEventSystem();
        var canvas = UIBuild.GetCanvas();
        var recipes = WorkbenchRecipes.All;
        int rows = (recipes.Length + 1) / 2;
        float w = RowW * 2f + Gap + 90f;
        float h = rows * (RowH + Gap) + 190f;

        var win = UIBuild.Panel("WorkbenchWindow", canvas.transform, "nine_path_bg");
        window = win.gameObject;
        var rt = win.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(0f, 30f);

        var title = UIBuild.Text("Title", win.transform, null, 44, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
        title.text = "ÇALIŞMA TEZGÂHI";
        title.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0f, 1f);
        var trt = title.rectTransform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.sizeDelta = new Vector2(w, 64f);
        trt.anchoredPosition = new Vector2(0f, -28f);

        float top = h / 2f - 110f - RowH / 2f;
        for (int i = 0; i < recipes.Length; i++)
        {
            var r = recipes[i];
            int col = i % 2, row = i / 2;
            var panel = UIBuild.Panel("Row_" + r.id, win.transform, "nine_path_panel_interior");
            var prt = panel.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(RowW, RowH);
            prt.anchoredPosition = new Vector2((col == 0 ? -1f : 1f) * (RowW + Gap) / 2f, top - row * (RowH + Gap));

            var frame = UIBuild.Panel("IconFrame", panel.transform, "inventory_cell");
            var frt = frame.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f);
            frt.pivot = new Vector2(0f, 0.5f);
            frt.sizeDelta = new Vector2(76f, 76f);
            frt.anchoredPosition = new Vector2(12f, 0f);
            var icon = UIBuild.Image("Icon", frame.transform, Color.white);
            icon.sprite = ItemDB.Icon(r.id);
            icon.preserveAspect = true;
            UIBuild.Stretch(icon.rectTransform, new Vector2(14f, 14f), new Vector2(-14f, -14f));
            var have = UIBuild.Text("Have", frame.transform, null, 20, FontStyle.Normal, Color.white, TextAnchor.LowerRight);
            have.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UIBuild.Stretch(have.rectTransform, new Vector2(2f, 2f), new Vector2(-6f, -2f));
            owned.Add(have);

            var name = UIBuild.Text("Name", panel.transform, null, 22, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.UpperLeft);
            name.supportRichText = true;
            name.text = ItemDB.Name(r.id) + "  <size=15><color=#c9b48a>" + r.category + "</color></size>";
            UIBuild.Stretch(name.rectTransform, new Vector2(102f, 60f), new Vector2(-140f, -10f));

            var desc = UIBuild.BodyText("Desc", panel.transform, 18, new Color(0.92f, 0.9f, 0.84f), TextAnchor.UpperLeft);
            desc.supportRichText = true;
            UIBuild.Stretch(desc.rectTransform, new Vector2(102f, 6f), new Vector2(-140f, -40f));
            costs.Add(desc);

            var btnImg = UIBuild.Panel("Craft", panel.transform, "button_normal");
            btnImg.raycastTarget = true;
            var brt = btnImg.rectTransform;
            brt.anchorMin = brt.anchorMax = new Vector2(1f, 0.5f);
            brt.pivot = new Vector2(1f, 0.5f);
            brt.sizeDelta = new Vector2(118f, 58f);
            brt.anchoredPosition = new Vector2(-12f, 0f);
            var btn = btnImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            var captured = r;
            btn.onClick.AddListener(() => DoCraft(captured));
            buttons.Add(btn);
            var bl = UIBuild.Text("Label", btnImg.transform, null, 19, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
            bl.gameObject.AddComponent<Shadow>().effectColor = new Color(0.25f, 0.1f, 0.05f, 1f);
            UIBuild.Stretch(bl.rectTransform, new Vector2(0f, 4f), Vector2.zero);
            labels.Add(bl);
        }

        var hint = UIBuild.BodyText("Hint", win.transform, 21, new Color(0.95f, 0.9f, 0.8f), TextAnchor.MiddleCenter);
        hint.supportRichText = true;
        var hrt = hint.rectTransform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0f);
        hrt.pivot = new Vector2(0.5f, 0f);
        hrt.sizeDelta = new Vector2(w - 40f, 40f);
        hrt.anchoredPosition = new Vector2(0f, 26f);
        hint.text = "<color=#ffd25a>[H]</color> şifa  ·  <color=#ffd25a>[Y]</color> güç tonu  ·  <color=#ffd25a>[Z]</color> bomba  ·  <color=#ffd25a>[T]</color> kapan  ·  <color=#ffd25a>[E] / [ESC]</color> kapat";

        Bag.Changed += Refresh;
        window.SetActive(false);
    }

    void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { UIBlock.EscFrame = Time.frameCount; Close(); }
        else if (Input.GetKeyDown(Keybinds.Interact)) Close();
    }

    void DoCraft(WorkbenchRecipes.Recipe r)
    {
        if (!WorkbenchRecipes.Craft(r)) return;
        Sfx.Play(r.action ? "anvil" : "craft");
        if (!r.action) Notice.Show(ItemDB.Name(r.id) + (r.amount > 1 ? " x" + r.amount : "") + " üretildi!  " + r.desc, 2.5f);
        Refresh();
    }

    void Refresh()
    {
        if (window == null) return;
        var recipes = WorkbenchRecipes.All;
        for (int i = 0; i < recipes.Length && i < costs.Count; i++)
        {
            var r = recipes[i];
            string why;
            bool ok = WorkbenchRecipes.CanCraft(r, out why);
            costs[i].text = r.desc + "\n" + (why == "Var" ? "<color=#b8f0a0>Sende var</color>" : ItemDB.CostText(WorkbenchRecipes.CostOf(r), true));
            buttons[i].interactable = ok;
            buttons[i].GetComponent<Image>().color = ok ? Color.white : new Color(0.6f, 0.6f, 0.6f, 1f);
            labels[i].text = why == "Var" ? "VAR" : r.action ? "ONAR" : "ÜRET";
            int n = r.action ? 0 : Bag.Count(r.id);
            owned[i].text = !r.unique && n > 0 ? n.ToString() : "";
        }
    }
}

// Eşya kullanım tuşları (her sahnede çalışır)
public class ItemUse : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("ItemUse");
        DontDestroyOnLoad(go);
        go.AddComponent<ItemUse>();
    }

    const int MaxTraps = 6;
    static readonly List<BearTrap> traps = new List<BearTrap>();
    GameObject tonicFx;

    void Update()
    {
        if (Time.timeScale == 0f || UIBlock.Active || DialogueUI.Showing) return;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        var h = p.GetComponent<Health>();
        if (h == null || h.IsDead) return;

        if (Input.GetKeyDown(Keybinds.Heal)) Heal(p, h);
        if (Input.GetKeyDown(Keybinds.Tonic)) Tonic(p);
        if (Input.GetKeyDown(Keybinds.Bomb)) Bomb(p);
        if (Input.GetKeyDown(Keybinds.Trap)) Trap(p);
    }

    static void Heal(GameObject p, Health h)
    {
        if (h.Current >= h.maxHealth) { Notice.Show("Canın zaten dolu.", 1.5f); return; }
        string id = Bag.Count("potion") > 0 ? "potion" : Bag.Count("potato") > 0 ? "potato" : null;
        if (id == null) { Notice.Show("İksir ya da yiyecek yok. Tarlada patates yetiştir, tezgâhta iksir yap.", 2.5f); return; }
        float amount = id == "potion" ? 60f : 30f;
        Bag.Spend(new[] { new Cost(id, 1) });
        h.Heal(amount);
        Sfx.Play("heal", 0.8f);
        FloatingText.Spawn((Vector2)p.transform.position + Vector2.up, "+" + (int)amount + " can", new Color(0.6f, 1f, 0.6f), 50);
        GameFx.HitSpark((Vector2)p.transform.position + Vector2.up * 0.3f, 0.35f);
    }

    void Tonic(GameObject p)
    {
        if (Bag.Count("tonic") <= 0) { Notice.Show("Güç tonu yok. Tezgâhta üretebilirsin.", 2f); return; }
        Bag.Spend(new[] { new Cost("tonic", 1) });
        Consumables.TonicUntil = Time.time + 60f;
        Sfx.Play("powerup");
        FloatingText.Spawn((Vector2)p.transform.position + Vector2.up, "GÜÇ! +%30 hasar", new Color(1f, 0.6f, 0.3f), 50);
        GameFx.Shake(0.08f);
    }

    static void Bomb(GameObject p)
    {
        if (Bag.Count("bomb") <= 0) { Notice.Show("Bomba yok. Tezgâhta üretebilirsin.", 2f); return; }
        Bag.Spend(new[] { new Cost("bomb", 1) });
        var cam = Camera.main;
        Vector2 from = p.transform.position;
        Vector2 to = from;
        if (cam != null)
        {
            var m = Input.mousePosition; m.z = Mathf.Abs(cam.transform.position.z);
            to = cam.ScreenToWorldPoint(m);
        }
        Vector2 d = to - from;
        if (d.magnitude > 6f) to = from + d.normalized * 6f;
        var go = new GameObject("Bomb");
        go.transform.position = from;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ItemDB.Icon("bomb");
        sr.sortingOrder = 50;
        go.AddComponent<ThrownBomb>().Launch(from, to);
    }

    static void Trap(GameObject p)
    {
        if (Bag.Count("trap") <= 0) return;   // sessiz: T öğreticiyi geçme tuşuyla da aynı
        traps.RemoveAll(t => t == null);
        if (traps.Count >= MaxTraps) { Notice.Show("En fazla " + MaxTraps + " kapan kurabilirsin.", 2f); return; }
        Bag.Spend(new[] { new Cost("trap", 1) });
        var go = new GameObject("BearTrap");
        go.transform.position = (Vector2)p.transform.position + Vector2.down * 0.35f;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ItemDB.Icon("trap");
        sr.sortingOrder = -1;
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.45f;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        traps.Add(go.AddComponent<BearTrap>());
        GameFx.Smoke(go.transform.position, 0.4f);
    }
}

// Fırlatılan bomba: kavisle uçar, düştüğü yerde patlar
public class ThrownBomb : MonoBehaviour
{
    public const float Radius = 1.9f;
    public const float Damage = 70f;

    public void Launch(Vector2 from, Vector2 to) { StartCoroutine(Fly(from, to)); }

    IEnumerator Fly(Vector2 from, Vector2 to)
    {
        float t = 0f, dur = 0.55f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            Vector2 p = Vector2.Lerp(from, to, k) + Vector2.up * Mathf.Sin(k * Mathf.PI) * 1.4f;
            transform.position = p;
            transform.Rotate(0f, 0f, -720f * Time.deltaTime);
            yield return null;
        }
        Explode(to);
        Destroy(gameObject);
    }

    static void Explode(Vector2 at)
    {
        GameFx.Explosion(at, 1.8f);
        GameFx.Shake(0.3f);
        Sfx.Play("explosion");
        float dmg = Damage * PlayerClass.DamageMul;
        foreach (var c in Physics2D.OverlapCircleAll(at, Radius))
        {
            Vector2 dir = ((Vector2)c.transform.position - at).normalized;
            Enemy e;
            Combat.Hit(c, dmg, dir, c.transform.position, 7f, out e);
        }
    }
}

// Ayı kapanı: üstüne basan ilk düşmana hasar + sersemletme
public class BearTrap : MonoBehaviour
{
    bool sprung;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (sprung) return;
        var e = other.GetComponent<Enemy>();
        if (e == null || e.IsDead) return;
        sprung = true;
        var h = e.GetComponent<Health>();
        if (h != null) h.TakeDamage(45f * PlayerClass.DamageMul);
        var st = EnemyStatus.Of(e);
        if (st != null) st.Stun(3f);
        GameFx.HitSpark(transform.position, 0.6f);
        Sfx.PlayAt("trap", transform.position, 14f);
        FloatingText.Spawn((Vector2)transform.position + Vector2.up * 0.6f, "KAPAN!", new Color(1f, 0.8f, 0.4f), 45);
        Destroy(gameObject, 0.15f);
    }
}
