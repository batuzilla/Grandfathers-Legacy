using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// [B] inşa menüsü: kategorilere ayrılmış kart listesi. Yapı seç, yarı saydam önizleme fareyi takip eder,
// yeşilse sol tıkla kur. Çit/duvar gibi yapılarda sol tıkı basılı tutup sürükleyerek dizebilirsin.
// Sağ tık / ESC / B ile iptal. Kurulan yapılar sahneye dönünce yerinde durur.
public class BuildSystem : MonoBehaviour
{
    public float maxDistance = 60f;   // haritada istediğin yere kurabilirsin

    GameObject menu;
    readonly List<Text> costTexts = new List<Text>();
    readonly List<Image> cardImages = new List<Image>();
    List<Buildables.Def> defs;
    Transform player;
    Camera cam;
    string sceneName;

    Buildables.Def placing;
    UnityEngine.Tilemaps.Tilemap decorMap;
    SpriteRenderer ghost;
    Text helper;
    Vector2 lastPlaced = new Vector2(99999f, 99999f);

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;
        MenuUI.EnsureEventSystem();
        var dm = GameObject.Find("Grid/Decor");
        if (dm != null) decorMap = dm.GetComponent<UnityEngine.Tilemaps.Tilemap>();
        sceneName = SceneManager.GetActiveScene().name;
        defs = Buildables.ForScene(sceneName);

        // Bu sahnede daha önce kurulanları geri koy
        foreach (var b in GameState.Placed)
            if (b.scene == sceneName) Buildables.Create(b.id, b.pos);

        BuildMenu();

        var g = new GameObject("BuildGhost");
        ghost = g.AddComponent<SpriteRenderer>();
        ghost.sortingOrder = 50;
        ghost.sharedMaterial = Mats.Unlit;
        ghost.enabled = false;

        var canvas = UIBuild.GetCanvas();
        helper = UIBuild.BodyText("BuildHelp", canvas.transform, 22, new Color(1f, 0.95f, 0.8f), TextAnchor.MiddleCenter);
        helper.gameObject.AddComponent<Outline>().effectColor = Color.black;
        helper.supportRichText = true;
        var hrt = helper.rectTransform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0f);
        hrt.pivot = new Vector2(0.5f, 0f);
        hrt.sizeDelta = new Vector2(1400f, 36f);
        hrt.anchoredPosition = new Vector2(0f, 180f);
        helper.enabled = false;
    }

    void OnDestroy() { UIBlock.BuildOpen = false; }

    void BuildMenu()
    {
        var canvas = UIBuild.GetCanvas();
        // Kategorilere göre grupla
        var cats = new List<string>();
        foreach (var d in defs) if (!cats.Contains(d.category)) cats.Add(d.category);

        const int cols = 4;
        const float cardW = 330f, cardH = 112f, gap = 10f;
        int rowsTotal = 0;
        foreach (var cat in cats) { int n = 0; foreach (var d in defs) if (d.category == cat) n++; rowsTotal += (n + cols - 1) / cols; }
        float w = cols * cardW + (cols - 1) * gap + 60f;
        float h = 110f + rowsTotal * (cardH + gap) + cats.Count * 44f + 60f;

        var win = UIBuild.Panel("BuildMenu", canvas.transform, "nine_path_bg");
        menu = win.gameObject;
        var rt = win.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(0f, 30f);

        var title = UIBuild.Text("Title", win.transform, null, 40, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
        title.text = "İNŞA ET";
        title.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0f, 1f);
        var trt = title.rectTransform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.sizeDelta = new Vector2(w, 60f);
        trt.anchoredPosition = new Vector2(0f, -24f);

        float y = -90f;
        int index = 0;
        foreach (var cat in cats)
        {
            var ct = UIBuild.Text("Cat_" + cat, win.transform, null, 26, FontStyle.Normal, new Color(1f, 0.85f, 0.4f, 0.85f), TextAnchor.MiddleLeft);
            ct.text = cat;
            var crt = ct.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0f, 1f);
            crt.pivot = new Vector2(0f, 1f);
            crt.sizeDelta = new Vector2(w - 60f, 36f);
            crt.anchoredPosition = new Vector2(34f, y);
            y -= 44f;

            int col = 0;
            foreach (var def in defs)
            {
                if (def.category != cat) continue;
                var card = UIBuild.Panel("Card_" + def.id, win.transform, "nine_path_panel_interior");
                card.raycastTarget = true;
                var r = card.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
                r.pivot = new Vector2(0f, 1f);
                r.sizeDelta = new Vector2(cardW, cardH);
                r.anchoredPosition = new Vector2(30f + col * (cardW + gap), y);
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                var captured = def;
                btn.onClick.AddListener(() => Select(captured));
                cardImages.Add(card);

                var frame = UIBuild.Panel("IconFrame", card.transform, "inventory_cell");
                var frt = frame.rectTransform;
                frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f);
                frt.pivot = new Vector2(0f, 0.5f);
                frt.sizeDelta = new Vector2(84f, 84f);
                frt.anchoredPosition = new Vector2(10f, 0f);
                var icon = UIBuild.Image("Icon", frame.transform, Color.white);
                icon.sprite = Resources.Load<Sprite>("Build/" + def.sprite);
                icon.preserveAspect = true;
                UIBuild.Stretch(icon.rectTransform, new Vector2(8f, 8f), new Vector2(-8f, -8f));

                var name = UIBuild.BodyText("Name", card.transform, 22, new Color(1f, 0.85f, 0.4f), TextAnchor.UpperLeft);
                name.text = (index < 9 ? (index + 1) + ". " : "") + def.name;
                UIBuild.Stretch(name.rectTransform, new Vector2(104f, 60f), new Vector2(-8f, -8f));

                var desc = UIBuild.BodyText("Desc", card.transform, 16, new Color(0.9f, 0.88f, 0.82f), TextAnchor.LowerLeft);
                desc.supportRichText = true;
                // uzun açıklama başlığın üstüne taşmasın: sığmazsa küçülsün
                desc.verticalOverflow = VerticalWrapMode.Truncate;
                desc.resizeTextForBestFit = true; desc.resizeTextMinSize = 12; desc.resizeTextMaxSize = 16;
                UIBuild.Stretch(desc.rectTransform, new Vector2(104f, 8f), new Vector2(-8f, -34f));
                costTexts.Add(desc);

                index++;
                col++;
                if (col >= cols) { col = 0; y -= cardH + gap; }
            }
            if (col != 0) y -= cardH + gap;
        }

        var hint = UIBuild.BodyText("Hint", win.transform, 20, new Color(0.95f, 0.9f, 0.8f), TextAnchor.MiddleCenter);
        var hr = hint.rectTransform;
        hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f);
        hr.pivot = new Vector2(0.5f, 0f);
        hr.sizeDelta = new Vector2(w - 40f, 34f);
        hr.anchoredPosition = new Vector2(0f, 20f);
        hint.text = "Tıkla ya da 1-9 tuşuyla seç   ·   [B] kapat   ·   Altın: ayılardan düşer";

        menu.SetActive(false);
    }

    void RefreshCosts()
    {
        for (int i = 0; i < defs.Count && i < costTexts.Count; i++)
        {
            var d = defs[i];
            bool placedUnique = d.unique && GameState.Placed.Exists(b => b.scene == sceneName && b.id == d.id);
            if (d.Locked)
            {
                costTexts[i].text = d.desc + "\n<color=#ff8a7a>Ev seviyesi " + d.houseLevel + " gerekli</color>";
                cardImages[i].color = new Color(0.5f, 0.48f, 0.48f);
                continue;
            }
            costTexts[i].text = d.desc + "\n" + (placedUnique ? "<color=#b8f0a0>Kuruldu</color>" : ItemDB.CostText(d.cost, true));
            cardImages[i].color = Bag.Has(d.cost) && !placedUnique ? Color.white : new Color(0.75f, 0.72f, 0.72f);
        }
    }

    void Update()
    {
        if (player == null || SceneTravel.Busy) return;
        if (Time.timeScale == 0f && !UIBlock.BuildOpen) return;

        if (placing != null) { UpdatePlacing(); return; }

        if (Input.GetKeyDown(Keybinds.Build) && !UIBlock.InventoryOpen && !UIBlock.SkillTreeOpen && !UIBlock.ConsoleOpen) SetMenu(!menu.activeSelf);
        if (!menu.activeSelf) return;
        RefreshCosts();
        if (Input.GetKeyDown(KeyCode.Escape)) { UIBlock.EscFrame = Time.frameCount; SetMenu(false); return; }
        for (int i = 0; i < defs.Count && i < 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Select(defs[i]);
    }

    void SetMenu(bool on)
    {
        menu.SetActive(on);
        UIBlock.BuildOpen = on;
        if (on) RefreshCosts();
    }

    void Select(Buildables.Def def)
    {
        if (def.Locked)
        {
            Notice.Show(def.name + " için evin " + def.houseLevel + ". seviye olmalı. Evin kapısında [E] ile geliştir.", 3f);
            return;
        }
        if (def.unique && GameState.Placed.Exists(b => b.scene == sceneName && b.id == def.id))
        {
            Notice.Show(def.name + " zaten kurulu.", 2f);
            return;
        }
        if (!Bag.Has(def.cost))
        {
            Notice.Show("Yetersiz malzeme: " + ItemDB.CostText(def.cost, false) + " gerekli.", 2.5f);
            return;
        }
        menu.SetActive(false);
        placing = def;
        ghost.sprite = Resources.Load<Sprite>("Build/" + def.sprite);
        ghost.enabled = true;
        helper.enabled = true;
        helper.text = def.repeat
            ? "<color=#ffd25a>" + def.name + "</color>   ·   Sol tık (basılı tutup sürükle): kur   ·   ESC / B / sağ tık: bitir"
            : "<color=#ffd25a>" + def.name + "</color>   ·   Sol tık: kur (malzeme yettikçe devam)   ·   ESC / B / sağ tık: bitir";
        UIBlock.BuildOpen = true;   // yerleştirirken saldırı olmasın
        lastPlaced = new Vector2(99999f, 99999f);
    }

    void EndPlacing()
    {
        placing = null;
        ghost.enabled = false;
        helper.enabled = false;
        UIBlock.BuildOpen = false;
    }

    Vector2 Snap(Vector2 w)
    {
        if (Buildables.IsEven(placing)) return new Vector2(Mathf.Round(w.x), Mathf.Round(w.y));
        return new Vector2(Mathf.Floor(w.x) + 0.5f, Mathf.Floor(w.y) + 0.5f);
    }

    void UpdatePlacing()
    {
        Vector3 m = Input.mousePosition;
        m.z = Mathf.Abs(cam.transform.position.z);
        Vector2 w = cam.ScreenToWorldPoint(m);
        Vector2 pos = Snap(w);
        ghost.transform.position = pos;

        bool ok = Valid(pos);
        bool afford = Bag.Has(placing.cost);
        ghost.color = ok && afford ? new Color(0.6f, 1f, 0.6f, 0.65f) : new Color(1f, 0.4f, 0.4f, 0.55f);

        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(Keybinds.Build))
        {
            if (Input.GetKeyDown(KeyCode.Escape)) UIBlock.EscFrame = Time.frameCount;
            EndPlacing();
            return;
        }

        bool click = Input.GetMouseButtonDown(0) || (placing.repeat && Input.GetMouseButton(0) && (pos - lastPlaced).sqrMagnitude > 0.01f);
        if (!click || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())) return;

        if (!ok)
        {
            if (Input.GetMouseButtonDown(0))
                Notice.Show(Vector2.Distance(player.position, pos) > maxDistance ? "Çok uzak. Biraz yaklaş." : "Buraya kurulmaz, yer dolu.", 1.8f);
            return;
        }
        if (!Bag.Spend(placing.cost))
        {
            Notice.Show("Malzeme bitti: " + ItemDB.CostText(placing.cost, false) + " gerekli.", 2f);
            EndPlacing();
            return;
        }
        Buildables.Create(placing.id, pos);
        GameFx.Smoke(pos, 0.9f);
        GameState.Placed.Add(new GameState.PlacedBuild { scene = sceneName, id = placing.id, pos = pos });
        lastPlaced = pos;
        Pathfinder.Rebuild();
        var def = placing;
        // Malzeme yettikçe aynı yapıyı koymaya devam et (ESC / B / sağ tık ile çık)
        if (!Bag.Has(def.cost) || (def.unique))
        {
            if (!def.unique) Notice.Show("Malzeme bitti: " + ItemDB.CostText(def.cost, false) + " gerekli.", 2f);
            EndPlacing();
        }
        if (def.id == "campfire" && GameState.Placed.FindAll(b => b.id == "campfire").Count == 1)
            Notice.Show("İlk ateşin yandı! Yanında ısınırsın ve can dolar.", 3.5f);
    }

    bool Valid(Vector2 pos)
    {
        if (Vector2.Distance(player.position, pos) > maxDistance) return false;
        bool big = Buildables.IsEven(placing);
        // Ağaç ve kaya görselleri kendi hücrelerinden yukarı taşar: çevredeki hücreler boş olmalı
        if (decorMap != null)
        {
            var c = decorMap.WorldToCell(pos);
            int r = big ? 1 : 0;
            for (int dx = -1; dx <= r; dx++)
                for (int dy = -1; dy <= r; dy++)
                {
                    if (!big && (dx != 0 || dy != 0) && placing.repeat) continue;   // duvarlar yan yana dizilebilsin
                    if (decorMap.GetTile(new Vector3Int(c.x + dx, c.y + dy, 0)) != null) return false;
                }
        }
        // Kurulmuş başka yapılarla üst üste binmesin
        foreach (var b in GameState.Placed)
        {
            if (b.scene != sceneName) continue;
            var other = Buildables.Get(b.id);
            bool otherBig = other != null && Buildables.IsEven(other);
            float minD = (big || otherBig) ? 1.6f : 0.9f;
            if (Vector2.Distance(b.pos, pos) < minD) return false;
        }
        var size = big ? new Vector2(1.6f, 1.6f) : new Vector2(0.8f, 0.8f);
        var hits = Physics2D.OverlapBoxAll(pos, size, 0f);
        foreach (var h in hits)
        {
            if (h.isTrigger) continue;
            if (h.GetComponent<Enemy>() != null) continue;   // ayının üstüne kurulabilir (ittirir)
            return false;   // oyuncu, ev, ağaç, başka yapı
        }
        return true;
    }
}
