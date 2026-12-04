using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// [B] inşa menüsü: yapı seç, yarı saydam önizleme fareyi takip eder, yeşilse sol tıkla kur.
// Sağ tık / ESC / B ile iptal. Kurulan yapılar sahneye dönünce yerinde durur.
public class BuildSystem : MonoBehaviour
{
    public float maxDistance = 4.5f;

    GameObject menu;
    Text[] costTexts;
    Transform player;
    Camera cam;

    Buildables.Def placing;
    UnityEngine.Tilemaps.Tilemap decorMap;
    SpriteRenderer ghost;
    Text helper;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;
        MenuUI.EnsureEventSystem();
        var dm = GameObject.Find("Grid/Decor");
        if (dm != null) decorMap = dm.GetComponent<UnityEngine.Tilemaps.Tilemap>();

        // Bu sahnede daha önce kurulanları geri koy
        string scene = SceneManager.GetActiveScene().name;
        foreach (var b in GameState.Placed)
            if (b.scene == scene) Buildables.Create(b.id, b.pos);

        BuildMenu();

        var g = new GameObject("BuildGhost");
        ghost = g.AddComponent<SpriteRenderer>();
        ghost.sortingOrder = 50;
        ghost.sharedMaterial = Mats.Unlit;
        ghost.enabled = false;

        var canvas = UIBuild.GetCanvas();
        helper = UIBuild.BodyText("BuildHelp", canvas.transform, 22, new Color(1f, 0.95f, 0.8f), TextAnchor.MiddleCenter);
        helper.gameObject.AddComponent<Outline>().effectColor = Color.black;
        var hrt = helper.rectTransform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0f);
        hrt.pivot = new Vector2(0.5f, 0f);
        hrt.sizeDelta = new Vector2(1200f, 36f);
        hrt.anchoredPosition = new Vector2(0f, 110f);
        helper.text = "Sol tık: kur   ·   Sağ tık / ESC: vazgeç";
        helper.enabled = false;
    }

    void OnDestroy() { UIBlock.BuildOpen = false; }

    void BuildMenu()
    {
        var canvas = UIBuild.GetCanvas();
        var defs = Buildables.All;
        float rowH = 96f, w = 720f, h = defs.Length * (rowH + 10f) + 150f;
        var win = UIBuild.Panel("BuildMenu", canvas.transform, "nine_path_bg");
        menu = win.gameObject;
        var rt = win.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(0f, 20f);

        var title = UIBuild.Text("Title", win.transform, null, 40, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
        title.text = "İNŞA ET";
        title.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0f, 1f);
        var trt = title.rectTransform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.sizeDelta = new Vector2(w, 60f);
        trt.anchoredPosition = new Vector2(0f, -28f);

        costTexts = new Text[defs.Length];
        for (int i = 0; i < defs.Length; i++)
        {
            var def = defs[i];
            var row = UIBuild.Panel("Row_" + def.id, win.transform, "nine_path_panel_interior");
            row.raycastTarget = true;
            var rrt = row.rectTransform;
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 1f);
            rrt.pivot = new Vector2(0.5f, 1f);
            rrt.sizeDelta = new Vector2(w - 60f, rowH);
            rrt.anchoredPosition = new Vector2(0f, -100f - i * (rowH + 10f));
            var btn = row.gameObject.AddComponent<Button>();
            btn.targetGraphic = row;
            var captured = def;
            btn.onClick.AddListener(() => Select(captured));

            var frame = UIBuild.Panel("IconFrame", row.transform, "inventory_cell");
            var frt = frame.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f);
            frt.pivot = new Vector2(0f, 0.5f);
            frt.sizeDelta = new Vector2(76f, 76f);
            frt.anchoredPosition = new Vector2(12f, 0f);
            var icon = UIBuild.Image("Icon", frame.transform, Color.white);
            icon.sprite = Resources.Load<Sprite>("Build/" + def.sprite);
            icon.preserveAspect = true;
            UIBuild.Stretch(icon.rectTransform, new Vector2(10f, 10f), new Vector2(-10f, -10f));

            var name = UIBuild.Text("Name", row.transform, null, 24, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.UpperLeft);
            name.text = (i + 1) + ". " + def.name;
            UIBuild.Stretch(name.rectTransform, new Vector2(104f, 48f), new Vector2(-16f, -12f));

            var desc = UIBuild.BodyText("Desc", row.transform, 20, new Color(0.9f, 0.88f, 0.82f), TextAnchor.LowerLeft);
            desc.supportRichText = true;
            UIBuild.Stretch(desc.rectTransform, new Vector2(104f, 10f), new Vector2(-16f, -44f));
            costTexts[i] = desc;
        }

        var hint = UIBuild.BodyText("Hint", win.transform, 20, new Color(0.95f, 0.9f, 0.8f), TextAnchor.MiddleCenter);
        var hr = hint.rectTransform;
        hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0f);
        hr.pivot = new Vector2(0.5f, 0f);
        hr.sizeDelta = new Vector2(w - 40f, 34f);
        hr.anchoredPosition = new Vector2(0f, 22f);
        hint.text = "Tıkla ya da 1-" + defs.Length + " tuşuyla seç   ·   [B] kapat";

        menu.SetActive(false);
    }

    void RefreshCosts()
    {
        var defs = Buildables.All;
        for (int i = 0; i < defs.Length; i++)
            costTexts[i].text = defs[i].desc + "\n" + ItemDB.CostText(defs[i].cost, true);
    }

    void Update()
    {
        if (player == null || SceneTravel.Busy) return;
        if (Time.timeScale == 0f && !UIBlock.BuildOpen) return;

        if (placing != null) { UpdatePlacing(); return; }

        if (Input.GetKeyDown(KeyCode.B) && !UIBlock.InventoryOpen) SetMenu(!menu.activeSelf);
        if (!menu.activeSelf) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { UIBlock.EscFrame = Time.frameCount; SetMenu(false); return; }
        for (int i = 0; i < Buildables.All.Length && i < 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Select(Buildables.All[i]);
    }

    void SetMenu(bool on)
    {
        menu.SetActive(on);
        UIBlock.BuildOpen = on;
        if (on) RefreshCosts();
    }

    void Select(Buildables.Def def)
    {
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
        UIBlock.BuildOpen = true;   // yerleştirirken ok atılmasın
    }

    void EndPlacing()
    {
        placing = null;
        ghost.enabled = false;
        helper.enabled = false;
        UIBlock.BuildOpen = false;
    }

    void UpdatePlacing()
    {
        Vector3 m = Input.mousePosition;
        m.z = Mathf.Abs(cam.transform.position.z);
        Vector2 w = cam.ScreenToWorldPoint(m);
        Vector2 pos = new Vector2(Mathf.Floor(w.x) + 0.5f, Mathf.Floor(w.y) + 0.5f);
        ghost.transform.position = pos;

        bool ok = Valid(pos);
        ghost.color = ok ? new Color(0.6f, 1f, 0.6f, 0.65f) : new Color(1f, 0.4f, 0.4f, 0.55f);

        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.B))
        {
            if (Input.GetKeyDown(KeyCode.Escape)) UIBlock.EscFrame = Time.frameCount;
            EndPlacing();
            return;
        }
        if (Input.GetMouseButtonDown(0) && !(EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
        {
            if (!ok) { Notice.Show(Vector2.Distance(player.position, pos) > maxDistance ? "Çok uzak. Biraz yaklaş." : "Buraya kurulmaz, yer dolu.", 1.8f); return; }
            if (!Bag.Spend(placing.cost)) { Notice.Show("Malzeme yetmiyor.", 2f); EndPlacing(); return; }
            Buildables.Create(placing.id, pos);
            GameFx.Smoke(pos, 0.9f);
            GameState.Placed.Add(new GameState.PlacedBuild { scene = SceneManager.GetActiveScene().name, id = placing.id, pos = pos });
            var def = placing;
            EndPlacing();
            if (def.id == "campfire" && GameState.Placed.FindAll(b => b.id == "campfire").Count == 1)
                Notice.Show("İlk ateşin yandı! Yanında ısınırsın ve can dolar.", 3.5f);
        }
    }

    bool Valid(Vector2 pos)
    {
        if (Vector2.Distance(player.position, pos) > maxDistance) return false;
        // Ağaç ve kaya görselleri kendi hücrelerinden yukarı taşar: çevredeki hücreler boş olmalı
        if (decorMap != null)
        {
            var c = decorMap.WorldToCell(pos);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (decorMap.GetTile(new Vector3Int(c.x + dx, c.y + dy, 0)) != null) return false;
        }
        // Kurulmuş başka yapılarla üst üste binmesin
        foreach (var b in GameState.Placed)
            if (b.scene == SceneManager.GetActiveScene().name && Vector2.Distance(b.pos, pos) < 1.5f) return false;
        var hits = Physics2D.OverlapBoxAll(pos + new Vector2(0f, placing.footprint.y * 0.3f), placing.footprint * 0.8f, 0f);
        foreach (var h in hits)
        {
            if (h.isTrigger) continue;
            if (h.transform == player || h.transform.IsChildOf(player)) return false;   // oyuncunun üstüne kurma
            return false;
        }
        return true;
    }
}
