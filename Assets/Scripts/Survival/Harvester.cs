using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Toplama sistemi:
// - Yerdeki çalı çırpı / çakıl: [E]'ye bir kez bas, toplanır.
// - Kar çalısı: elle, [E] basılı tut.
// - Ağaç: Taş Balta, kaya: Taş Kazma gerekir. [E] basılı tuttukça alet sallanır, ağaç/kaya sarsılır;
//   bar dolunca ağaç devrilir (yerinde kütük kalır), kaya ufalanır. Kesilenler sahneye dönünce de yok.
public class Harvester : MonoBehaviour
{
    class Kind { public string item; public int amount; public float time; public bool tree; public string tool; public bool pickup; }

    static readonly Dictionary<string, Kind> table = new Dictionary<string, Kind>
    {
        { "PineSnow",      new Kind { item = "wood",  amount = 2, time = 1.2f, tree = true, tool = "axe" } },
        { "PineGreenSnow", new Kind { item = "wood",  amount = 2, time = 1.2f, tree = true, tool = "axe" } },
        { "DeadTree",      new Kind { item = "wood",  amount = 3, time = 1.4f, tree = true, tool = "axe" } },
        { "SnowBush",      new Kind { item = "stick", amount = 2, time = 0.7f, tree = true } },
        { "SnowRock",      new Kind { item = "stone", amount = 2, time = 1.5f, tree = false, tool = "pickaxe" } },
        { "TealRock",      new Kind { item = "stone", amount = 3, time = 1.8f, tree = false, tool = "pickaxe" } },
    };

    // Çöl ve volkanda orman duvarı (PineSnow karosu) kaya: kazmayla taş verir
    static readonly Kind biomeRock = new Kind { item = "stone", amount = 2, time = 1.5f, tree = false, tool = "pickaxe" };
    static bool TryKind(string name, out Kind k)
    {
        string s = SceneManager.GetActiveScene().name;
        if (name == "PineSnow" && (s == "DesertWorld" || s == "VolcanoWorld")) { k = biomeRock; return true; }
        return table.TryGetValue(name, out k);
    }

    static readonly Dictionary<string, Kind> pickups = new Dictionary<string, Kind>
    {
        { "FrostSprig",    new Kind { item = "stick",  amount = 1, pickup = true } },
        { "SmallSnowRock", new Kind { item = "pebble", amount = 1, pickup = true } },
        { "TealPebble",    new Kind { item = "pebble", amount = 1, pickup = true } },
    };

    public float reach = 1.7f;
    public float swingPeriod = 0.3f;

    Tilemap decor, blockers, detail;
    Transform player;
    ToolSwing swing;
    Camera cam;
    Text prompt;
    RectTransform barBg;
    Image barFill;
    Tile stumpTile;

    Vector3Int target;
    float progress, swingTimer, nextToolNotice;

    // sarsılan karo
    Vector3Int shakeCell;
    Matrix4x4 shakeBase;
    float shakeT;
    bool shaking;

    void Start()
    {
        var grid = GameObject.Find("Grid");
        if (grid != null)
        {
            var d = grid.transform.Find("Decor");
            var b = grid.transform.Find("Blockers");
            var g = grid.transform.Find("GroundDetail");
            if (d != null) decor = d.GetComponent<Tilemap>();
            if (b != null) blockers = b.GetComponent<Tilemap>();
            if (g != null) detail = g.GetComponent<Tilemap>();
        }
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            player = p.transform;
            swing = p.GetComponent<ToolSwing>();
            if (swing == null) swing = p.AddComponent<ToolSwing>();
            swing.period = swingPeriod;
        }
        cam = Camera.main;
        if (decor == null || player == null) { enabled = false; return; }

        var stumpSprite = Resources.Load<Sprite>("Build/Stump");
        if (stumpSprite != null) { stumpTile = ScriptableObject.CreateInstance<Tile>(); stumpTile.sprite = stumpSprite; }

        HashSet<Vector3Int> done;
        if (GameState.RemovedTiles.TryGetValue(SceneManager.GetActiveScene().name, out done))
            foreach (var c in done)
            {
                var cell = new Vector3Int(c.x, c.y, 0);
                if (c.z == 2) { if (detail != null) detail.SetTile(cell, null); }
                else { Remove(cell, c.z == 1); if (c.z == 0) PlaceStump(cell); }
            }

        var canvas = UIBuild.GetCanvas();
        prompt = UIBuild.BodyText("HarvestPrompt", canvas.transform, 24, Color.white, TextAnchor.MiddleCenter);
        prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
        prompt.gameObject.AddComponent<Outline>().effectColor = Color.black;
        prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        prompt.rectTransform.sizeDelta = new Vector2(400f, 40f);

        var bg = UIBuild.Image("HarvestBar", canvas.transform, new Color(0.08f, 0.06f, 0.08f, 0.9f));
        barBg = bg.rectTransform;
        barBg.anchorMin = barBg.anchorMax = new Vector2(0.5f, 0.5f);
        barBg.sizeDelta = new Vector2(96f, 14f);
        barFill = UIBuild.Image("Fill", bg.transform, new Color(1f, 0.8f, 0.35f));
        var frt = barFill.rectTransform;
        frt.anchorMin = new Vector2(0f, 0f); frt.anchorMax = new Vector2(0f, 1f); frt.pivot = new Vector2(0f, 0.5f);
        frt.offsetMin = new Vector2(3f, 3f); frt.offsetMax = new Vector2(3f, -3f);
        Show(false, false);
    }

    void Update()
    {
        UpdateShake();

        if (Time.timeScale == 0f || UIBlock.Active || SceneTravel.Busy) { Stop(); Show(false, false); return; }

        Vector3Int cell; Kind kind; bool onDetail;
        bool found = FindTarget(out cell, out kind, out onDetail);
        if (!found || cell != target) { progress = 0f; swingTimer = 0f; }
        target = cell;
        if (!found) { Stop(); Show(false, false); return; }

        if (kind.pickup)
        {
            Stop();
            if (Input.GetKeyDown(Keybinds.Interact)) Pickup(cell, kind);
            Place(cell, kind, false, true);
            return;
        }

        bool missingTool = !string.IsNullOrEmpty(kind.tool) && !InventoryController.Holding(kind.tool);
        if (missingTool)
        {
            Stop();
            if (Input.GetKeyDown(Keybinds.Interact) && Time.time > nextToolNotice)
            {
                nextToolNotice = Time.time + 2.5f;
                Notice.Show(Bag.Count(kind.tool) > 0 ? ItemDB.Name(kind.tool) + " elinde değil! Çantayı [I] aç, aleti alttaki bir slota sürükle ve o slotu seç." : ItemDB.Name(kind.tool) + " gerekli! Yerden çalı çırpı ve çakıl topla, çantadan [I] üret.", 3.5f);
            }
            Place(cell, kind, false, false);
            return;
        }

        bool holding = Input.GetKey(Keybinds.Interact);
        if (holding)
        {
            Vector3 center = decor.GetCellCenterWorld(cell);
            if (!string.IsNullOrEmpty(kind.tool)) swing.Begin(InventoryController.HeldTool != "" ? InventoryController.HeldTool : kind.tool, center.x - player.position.x);

            progress += Time.deltaTime / (kind.time * Consumables.ToolTimeMul(kind.tool));
            swingTimer += Time.deltaTime;
            // vuruş anı: aletin inişinin sonu
            if (swingTimer >= swingPeriod)
            {
                swingTimer -= swingPeriod;
                Hit(cell, kind);
            }
            if (progress >= 1f)
            {
                Harvest(cell, kind);
                progress = 0f;
                swingTimer = 0f;
                swing.End();
            }
        }
        else { progress = 0f; swingTimer = 0f; swing.End(); }

        Place(cell, kind, holding, false);
    }

    void Stop()
    {
        progress = 0f;
        swingTimer = 0f;
        if (swing != null) swing.End();
    }

    bool FindTarget(out Vector3Int best, out Kind bestKind, out bool onDetail)
    {
        best = Vector3Int.zero; bestKind = null; onDetail = false;
        Vector3 pp = player.position;
        var pc = decor.WorldToCell(pp);
        float bestD = reach;
        for (int dx = -2; dx <= 2; dx++)
            for (int dy = -2; dy <= 2; dy++)
            {
                var c = new Vector3Int(pc.x + dx, pc.y + dy, 0);
                var sp = decor.GetSprite(c);
                if (sp == null) continue;
                Kind k;
                if (!TryKind(sp.name, out k)) continue;
                float d = Vector2.Distance(pp, decor.GetCellCenterWorld(c) + new Vector3(0f, k.tree ? 0.2f : 0f, 0f));
                if (d < bestD) { bestD = d; best = c; bestKind = k; onDetail = false; }
            }
        if (detail != null)
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    var c = new Vector3Int(pc.x + dx, pc.y + dy, 0);
                    var sp = detail.GetSprite(c);
                    if (sp == null) continue;
                    Kind k;
                    if (!pickups.TryGetValue(sp.name, out k)) continue;
                    float d = Vector2.Distance(pp, detail.GetCellCenterWorld(c)) - 0.4f;
                    if (d < bestD) { bestD = d; best = c; bestKind = k; onDetail = true; }
                }
        return bestKind != null;
    }

    // ---- vuruş: karo sarsılır, kıvılcım / kar tozu, ses
    void Hit(Vector3Int cell, Kind kind)
    {
        StartShake(cell);
        Vector2 c = decor.GetCellCenterWorld(cell);
        if (kind.tree)
        {
            GameFx.HitSpark(c + new Vector2(Random.Range(-0.2f, 0.2f), 0.25f), 0.3f);
            // dallardan kar dökülür
            Debris.Burst(Resources.Load<Sprite>("Items/pebble"), c + new Vector2(Random.Range(-0.5f, 0.5f), 1.3f), 3, 0.6f, new Color(1f, 1f, 1f, 0.9f));
        }
        else
        {
            GameFx.HitSpark(c + new Vector2(Random.Range(-0.25f, 0.25f), 0.2f), 0.4f);
            Debris.Burst(ItemDB.Icon("pebble"), c + Vector2.up * 0.2f, 2, 1.2f, new Color(0.75f, 0.8f, 0.85f));
        }
        GameAudio.EnemyHit();
        GameFx.Shake(0.03f);
    }

    void StartShake(Vector3Int cell)
    {
        if (shaking && shakeCell != cell) EndShake();
        if (!shaking)
        {
            decor.SetTileFlags(cell, TileFlags.None);
            shakeBase = decor.GetTransformMatrix(cell);
            shakeCell = cell;
            shaking = true;
        }
        shakeT = 0.22f;
    }

    void UpdateShake()
    {
        if (!shaking) return;
        if (decor.GetTile(shakeCell) == null) { shaking = false; return; }
        shakeT -= Time.deltaTime;
        if (shakeT <= 0f) { EndShake(); return; }
        float k = shakeT / 0.22f;
        float off = Mathf.Sin(shakeT * 70f) * 0.06f * k;
        float rot = Mathf.Sin(shakeT * 55f) * 4f * k;
        var m = Matrix4x4.TRS(new Vector3(off, 0f, 0f), Quaternion.Euler(0f, 0f, rot), Vector3.one);
        decor.SetTransformMatrix(shakeCell, shakeBase * m);
    }

    void EndShake()
    {
        if (shaking && decor.GetTile(shakeCell) != null) decor.SetTransformMatrix(shakeCell, shakeBase);
        shaking = false;
    }

    // ---- toplama
    void Harvest(Vector3Int cell, Kind kind)
    {
        EndShake();
        Vector2 c = decor.GetCellCenterWorld(cell);
        var sprite = decor.GetSprite(cell);
        var matrix = decor.GetTransformMatrix(cell);
        bool isBush = kind.item == "stick";

        if (kind.tree && !isBush && sprite != null)
        {
            // devrilen ağaç: karonun görüntüsünü bir objeye taşı ve oyuncunun tersine devir
            var go = new GameObject("FallingTree");
            go.transform.position = (Vector3)c + new Vector3(matrix.m03, matrix.m13, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 2;
            sr.flipX = matrix.m00 < 0f;
            var ft = go.AddComponent<FallingTree>();
            ft.dir = c.x >= player.position.x ? 1f : -1f;
        }
        else if (!kind.tree)
        {
            // kaya ufalanır
            GameFx.Smoke(c + Vector2.up * 0.2f, 0.8f);
            Debris.Burst(ItemDB.Icon("pebble"), c + Vector2.up * 0.2f, 7, 2f, new Color(0.8f, 0.85f, 0.9f));
            GameFx.Shake(0.1f);
        }
        else
        {
            GameFx.Smoke(c + Vector2.up * 0.3f, 0.6f);
            Debris.Burst(ItemDB.Icon("stick"), c + Vector2.up * 0.3f, 4, 1.2f, Color.white);
        }

        Remove(cell, !kind.tree);
        bool stump = kind.tree && !isBush;
        if (stump) PlaceStump(cell);

        Bag.Add(kind.item, kind.amount);
        FloatingText.Spawn(c + Vector2.up * 0.9f, "+" + kind.amount + " " + ItemDB.Name(kind.item), new Color(1f, 0.9f, 0.6f), 60);

        string scene = SceneManager.GetActiveScene().name;
        HashSet<Vector3Int> set;
        if (!GameState.RemovedTiles.TryGetValue(scene, out set)) { set = new HashSet<Vector3Int>(); GameState.RemovedTiles[scene] = set; }
        set.Add(new Vector3Int(cell.x, cell.y, stump ? 0 : (kind.tree ? 3 : 1)));
    }

    void PlaceStump(Vector3Int cell)
    {
        if (detail != null && stumpTile != null) detail.SetTile(cell, stumpTile);
    }

    void Pickup(Vector3Int cell, Kind kind)
    {
        Vector2 c = detail.GetCellCenterWorld(cell);
        var sp = detail.GetSprite(cell);
        detail.SetTile(cell, null);
        Bag.Add(kind.item, kind.amount);
        // küçük zıplayarak çantaya gitme efekti
        if (sp != null) Debris.Burst(sp, c, 1, 0.2f, Color.white);
        FloatingText.Spawn(c + Vector2.up * 0.5f, "+" + kind.amount + " " + ItemDB.Name(kind.item), new Color(1f, 0.9f, 0.6f), 60);
        string scene = SceneManager.GetActiveScene().name;
        HashSet<Vector3Int> set;
        if (!GameState.RemovedTiles.TryGetValue(scene, out set)) { set = new HashSet<Vector3Int>(); GameState.RemovedTiles[scene] = set; }
        set.Add(new Vector3Int(cell.x, cell.y, 2));
    }

    // Ağaç 2x2, kaya 1x1 hücre yer kaplar
    void Remove(Vector3Int cell, bool rock)
    {
        decor.SetTile(cell, null);
        if (blockers == null) return;
        if (rock) { blockers.SetTile(cell, null); return; }
        for (int x = 0; x <= 1; x++)
            for (int y = 0; y <= 1; y++)
            {
                var b = new Vector3Int(cell.x + x, cell.y + y, 0);
                if (x == 0 && y == 0) { blockers.SetTile(b, null); continue; }
                if (decor.GetTile(b) == null) blockers.SetTile(b, null);
            }
    }

    void Place(Vector3Int cell, Kind kind, bool holding, bool onDetail)
    {
        var map = onDetail ? detail : decor;
        Vector3 world = map.GetCellCenterWorld(cell) + new Vector3(0f, kind.pickup ? 0.7f : (kind.tree ? 1.7f : 1f), 0f);
        Vector2 screen = cam.WorldToScreenPoint(world);
        var canvasRt = (RectTransform)prompt.rectTransform.parent;
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screen, null, out local);
        prompt.rectTransform.anchoredPosition = local;
        barBg.anchoredPosition = local + new Vector2(0f, -28f);
        if (kind.pickup) prompt.text = "[E] topla: " + ItemDB.Name(kind.item);
        else if (!string.IsNullOrEmpty(kind.tool) && !InventoryController.Holding(kind.tool)) prompt.text = "<color=#ff9a8a>" + ItemDB.Name(kind.tool) + (Bag.Count(kind.tool) > 0 ? " eline al" : " gerekli") + "</color>";
        else prompt.text = holding ? "" : (kind.item == "stick" ? "[E] basılı tut: topla" : kind.tree ? "[E] basılı tut: kes" : "[E] basılı tut: kır");
        barFill.rectTransform.sizeDelta = new Vector2((barBg.sizeDelta.x - 6f) * Mathf.Clamp01(progress), barFill.rectTransform.sizeDelta.y);
        Show(true, holding && !kind.pickup);
    }

    void Show(bool label, bool bar)
    {
        if (prompt != null) prompt.enabled = label;
        if (barBg != null) barBg.gameObject.SetActive(bar);
    }
}
