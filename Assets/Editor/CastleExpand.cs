#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Kale haritasını büyütür: 100x80, bölgeler (taş ocağı, köy, tarlalar, kuzey nehri + yıkık köprü, güneybatı ayı ormanı).
// Tools > Grandfather > Kale Haritasını Büyüt
public static class CastleExpand
{
    public const int MinX = -50, MaxX = 49, MinY = -36, MaxY = 43;
    const int RiverBot = 30, RiverTop = 33;

    static Tilemap ground, decor, water;
    static bool[,] forest, orange;
    static System.Random rng;

    static int W { get { return MaxX - MinX + 1; } }
    static int H { get { return MaxY - MinY + 1; } }
    static bool In(int x, int y) { return x >= MinX && x <= MaxX && y >= MinY && y <= MaxY; }
    static bool F(int x, int y) { return In(x, y) && forest[x - MinX, y - MinY]; }
    static void SetF(int x, int y, bool v) { if (In(x, y)) forest[x - MinX, y - MinY] = v; }

    // Bölgeler (hücre koordinatları)
    public static readonly RectInt Quarry = new RectInt(-46, -9, 13, 17);    // x -46..-34, y -9..7
    public static readonly RectInt Village = new RectInt(33, -4, 13, 14);    // x 33..45, y -4..9
    public static readonly RectInt FarmA = new RectInt(21, -30, 11, 8);
    public static readonly RectInt FarmB = new RectInt(34, -30, 11, 8);
    public static readonly Vector2Int BearDen = new Vector2Int(-39, -25);

    static bool InRect(RectInt r, int x, int y, int pad)
    {
        return x >= r.xMin - pad && x < r.xMax + pad && y >= r.yMin - pad && y < r.yMax + pad;
    }

    static TileBase T(int idx, bool solid)
    {
        string p = "Assets/Map/Tiles/tile_" + idx.ToString("0000") + (solid ? "_solid" : "_free") + ".asset";
        var t = AssetDatabase.LoadAssetAtPath<TileBase>(p);
        if (t != null) return t;
        var nt = ScriptableObject.CreateInstance<Tile>();
        nt.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/tiles/tile_" + idx.ToString("0000") + ".png");
        nt.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        AssetDatabase.CreateAsset(nt, p);
        return nt;
    }

    static TileBase GenTile(string name)
    {
        string p = "Assets/Map/Generated/" + name + ".asset";
        var t = AssetDatabase.LoadAssetAtPath<TileBase>(p);
        if (t != null) return t;
        var nt = ScriptableObject.CreateInstance<Tile>();
        nt.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Map/Generated/" + name + ".png");
        nt.colliderType = Tile.ColliderType.Grid;
        AssetDatabase.CreateAsset(nt, p);
        return nt;
    }

    static int Idx(TileBase t)
    {
        if (t == null) return -1;
        string n = t.name;
        if (!n.StartsWith("tile_") || n.Length < 9) return -1;
        int i;
        return int.TryParse(n.Substring(5, 4), out i) ? i : -1;
    }

    static bool IsCluster(int i, out bool isOrange)
    {
        isOrange = false;
        int c = i % 12, r = i / 12;
        if (r > 2 || i < 0) return false;
        if (c >= 6 && c <= 8) return true;
        if (c >= 9 && c <= 11) { isOrange = true; return true; }
        return false;
    }

    [MenuItem("Tools/Grandfather/Kale Haritasını Büyüt")]
    public static string Build()
    {
        rng = new System.Random(4242);
        ground = GameObject.Find("Grid/Ground").GetComponent<Tilemap>();
        decor = GameObject.Find("Grid/Decor").GetComponent<Tilemap>();
        water = EnsureWater();
        forest = new bool[W, H];
        orange = new bool[W, H];

        // 1) mevcut orman kümelerini maskeye oku
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                bool o;
                if (IsCluster(Idx(decor.GetTile(new Vector3Int(x, y, 0))), out o))
                {
                    forest[x - MinX, y - MinY] = true;
                    orange[x - MinX, y - MinY] = o;
                }
                else
                {
                    // yeni hücreler için turuncu yamalar
                    float n = Mathf.PerlinNoise(x * 0.09f + 31.7f, y * 0.09f + 7.3f);
                    orange[x - MinX, y - MinY] = n > 0.62f;
                }
            }

        // 2) eski halkada geçitler aç (batı, doğu) ve kuzey/güney geçidini genişlet
        for (int y = -4; y <= 5; y++) { for (int x = -31; x <= -26; x++) ClearCell(x, y); for (int x = 25; x <= 30; x++) ClearCell(x, y); }
        for (int x = -5; x <= 3; x++) { for (int y = 18; y <= 22; y++) ClearCell(x, y); for (int y = -23; y <= -18; y++) ClearCell(x, y); }

        // 3) yeni ormanlar
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                bool oldArea = x >= -30 && x <= 29 && y >= -22 && y <= 21;
                if (oldArea) continue;
                float n = Mathf.PerlinNoise(x * 0.14f + 100f, y * 0.14f + 50f);
                bool f = false;
                if (x <= MinX + 2 || x >= MaxX - 2 || y <= MinY + 2 || y >= MaxY - 2) f = true;               // dış duvar
                else if (y >= RiverTop + 1) f = n > 0.38f;                                                     // nehrin kuzeyi: sık orman
                else if (x <= -30 && y <= -14) f = n > 0.40f;                                                  // güneybatı ayı ormanı
                else if (y <= -24 && x < 18) f = n > 0.48f;                                                    // güney kuşağı
                else f = n > 0.70f;                                                                            // serpiştirilmiş korular
                if (f) SetF(x, y, true);
            }

        // 4) boş kalması gereken yerler
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                bool clear = false;
                if (y >= RiverBot - 1 && y <= RiverTop + 1 && x > MinX + 2 && x < MaxX - 2) clear = true;     // nehir ve kıyılar
                if (x >= -4 && x <= 3 && y >= 18) clear = true;                                                  // kuzey yolu
                if (y >= RiverTop + 1 && y <= RiverTop + 4 && x >= -8 && x <= 7) clear = true;                  // köprünün kuzey ağzı
                if (InRect(Quarry, x, y, 2) || InRect(Village, x, y, 2)) clear = true;
                if (InRect(FarmA, x, y, 2) || InRect(FarmB, x, y, 2)) clear = true;
                if ((new Vector2(x, y) - (Vector2)BearDen).sqrMagnitude < 30f) clear = true;
                if (x >= -5 && x <= 3 && y <= -18) clear = true;                                                 // güney patikası
                if (y >= -5 && y <= 6 && (x <= -26 && x >= -33 || x >= 25 && x <= 32)) clear = true;            // batı/doğu geçitleri
                if (clear) SetF(x, y, false);
            }
        // ince (tek sıra) ormanları temizle
        for (int pass = 0; pass < 6; pass++)
        {
            bool changed = false;
            for (int x = MinX; x <= MaxX; x++)
                for (int y = MinY; y <= MaxY; y++)
                {
                    if (!F(x, y)) continue;
                    bool edgeX = x == MinX || x == MaxX, edgeY = y == MinY || y == MaxY;
                    bool vert = F(x, y + 1) || F(x, y - 1) || edgeY;
                    bool horz = F(x + 1, y) || F(x - 1, y) || edgeX;
                    bool thinV = !(F(x, y + 1) || edgeY && y == MaxY) && !(F(x, y - 1) || edgeY && y == MinY);
                    bool thinH = !(F(x + 1, y) || edgeX && x == MaxX) && !(F(x - 1, y) || edgeX && x == MinX);
                    if (!vert || !horz || thinV || thinH) { SetF(x, y, false); changed = true; }
                }
            if (!changed) break;
        }

        // 5) zemin
        var grass = T(0, false); var grass2 = T(1, false);
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                var c = new Vector3Int(x, y, 0);
                if (ground.GetTile(c) == null) ground.SetTile(c, rng.NextDouble() < 0.18 ? grass2 : grass);
            }
        DirtRect(Quarry); DirtRect(Village); DirtRect(FarmA); DirtRect(FarmB);
        // kuzey yolu: x -1..1
        for (int y = 18; y <= MaxY; y++)
        {
            if (y >= RiverBot && y <= RiverTop) continue;
            ground.SetTile(new Vector3Int(-1, y, 0), T(24, false));
            ground.SetTile(new Vector3Int(0, y, 0), T(25, false));
            ground.SetTile(new Vector3Int(1, y, 0), T(26, false));
        }

        // 6) nehir
        var wa = GenTile("water_a"); var wb = GenTile("water_b"); var bt = GenTile("bank_top"); var bb = GenTile("bank_bot");
        water.ClearAllTiles();
        for (int x = MinX; x <= MaxX; x++)
        {
            for (int y = RiverBot; y <= RiverTop; y++)
            {
                TileBase t = y == RiverBot ? bb : y == RiverTop ? bt : (rng.NextDouble() < 0.5 ? wa : wb);
                var c = new Vector3Int(x, y, 0);
                if (x >= -1 && x <= 1) { ground.SetTile(c, VisualOnly(t)); water.SetTile(c, null); }
                else { water.SetTile(c, t); ground.SetTile(c, grass); }
                decor.SetTile(c, null);
            }
        }

        // 7) dekor: önce tüm küme karolarını kaldır, sonra maskeden otomatik döşe
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                var c = new Vector3Int(x, y, 0);
                bool o;
                var cur = decor.GetTile(c);
                if (IsCluster(Idx(cur), out o)) decor.SetTile(c, null);
                if (F(x, y)) decor.SetTile(c, T(AutoIdx(x, y), true));
                else if (cur != null && !IsCluster(Idx(cur), out o) && ShouldBeEmpty(x, y)) decor.SetTile(c, null);
            }
        Fences(FarmA); Fences(FarmB);
        ScatterDecor();
        decor.SetTile(new Vector3Int(Village.xMin - 1, Village.yMax, 0), T(83, true));
        decor.SetTile(new Vector3Int(Quarry.xMax, Quarry.yMax, 0), T(83, true));

        // 8) sahne nesneleri
        string log = PlaceObjects();
        ground.CompressBounds(); decor.CompressBounds(); water.CompressBounds();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(ground.gameObject.scene);
        return "ok " + log;
    }

    static bool ShouldBeEmpty(int x, int y)
    {
        if (y >= RiverBot && y <= RiverTop) return true;
        if (x >= -2 && x <= 2 && y >= 18) return true;
        if (InRect(Quarry, x, y, 0) || InRect(Village, x, y, 0) || InRect(FarmA, x, y, 0) || InRect(FarmB, x, y, 0)) return true;
        if (y >= -4 && y <= 5 && (x <= -26 && x >= -31 || x >= 25 && x <= 30)) return true;
        return false;
    }

    static void ClearCell(int x, int y)
    {
        SetF(x, y, false);
        decor.SetTile(new Vector3Int(x, y, 0), null);
    }

    static readonly Dictionary<TileBase, TileBase> visual = new Dictionary<TileBase, TileBase>();
    static TileBase VisualOnly(TileBase t)
    {
        TileBase v;
        if (visual.TryGetValue(t, out v) && v != null) return v;
        string p = "Assets/Map/Generated/" + t.name + "_free.asset";
        v = AssetDatabase.LoadAssetAtPath<TileBase>(p);
        if (v == null)
        {
            var nt = ScriptableObject.CreateInstance<Tile>();
            nt.sprite = ((Tile)t).sprite;
            nt.colliderType = Tile.ColliderType.None;
            AssetDatabase.CreateAsset(nt, p);
            v = nt;
        }
        visual[t] = v;
        return v;
    }

    static int AutoIdx(int x, int y)
    {
        bool up = F(x, y + 1) || y == MaxY, dn = F(x, y - 1) || y == MinY;
        bool lf = F(x - 1, y) || x == MinX, rt = F(x + 1, y) || x == MaxX;
        int row = !up ? 0 : !dn ? 2 : 1;
        int col = !lf ? 0 : !rt ? 2 : 1;
        int ix = x, iy = y;
        if (!up && F(x, y - 1)) iy = y - 1; else if (!dn && F(x, y + 1)) iy = y + 1;
        if (!lf && F(x + 1, y)) ix = x + 1; else if (!rt && F(x - 1, y)) ix = x - 1;
        if (!F(ix, iy)) { ix = x; iy = y; }
        int baseCol = orange[ix - MinX, iy - MinY] ? 9 : 6;
        return row * 12 + baseCol + col;
    }

    static void DirtRect(RectInt r)
    {
        for (int x = r.xMin; x < r.xMax; x++)
            for (int y = r.yMin; y < r.yMax; y++)
            {
                int row = y == r.yMax - 1 ? 1 : y == r.yMin ? 3 : 2;
                int col = x == r.xMin ? 0 : x == r.xMax - 1 ? 2 : 1;
                ground.SetTile(new Vector3Int(x, y, 0), T(row * 12 + col, false));
            }
    }

    static void Fences(RectInt r)
    {
        int x0 = r.xMin - 1, x1 = r.xMax, y0 = r.yMin - 1, y1 = r.yMax;
        int gate = (x0 + x1) / 2;
        for (int x = x0; x <= x1; x++)
        {
            decor.SetTile(new Vector3Int(x, y1, 0), T(x == x0 ? 44 : x == x1 ? 46 : 45, true));
            if (x == gate || x == gate + 1) decor.SetTile(new Vector3Int(x, y0, 0), null);
            else decor.SetTile(new Vector3Int(x, y0, 0), T(x == x0 ? 68 : x == x1 ? 70 : 45, true));
        }
        for (int y = y0 + 1; y < y1; y++)
        {
            decor.SetTile(new Vector3Int(x0, y, 0), T(56, true));
            decor.SetTile(new Vector3Int(x1, y, 0), T(58, true));
        }
    }

    static Tilemap EnsureWater()
    {
        var gt = GameObject.Find("Grid/Water");
        if (gt == null)
        {
            gt = new GameObject("Water");
            gt.transform.SetParent(GameObject.Find("Grid").transform, false);
            gt.AddComponent<Tilemap>();
            var r = gt.AddComponent<TilemapRenderer>();
            var gr = GameObject.Find("Grid/Ground").GetComponent<TilemapRenderer>();
            r.sortingLayerID = gr.sortingLayerID;
            r.sortingOrder = -9;
            r.sharedMaterial = gr.sharedMaterial;
            gt.AddComponent<TilemapCollider2D>();
        }
        var g = GameObject.Find("Grid/Ground").transform;
        gt.transform.localPosition = g.localPosition;
        gt.layer = LayerMask.NameToLayer("Trees");
        var tm = gt.GetComponent<Tilemap>();
        tm.tileAnchor = g.GetComponent<Tilemap>().tileAnchor;
        return tm;
    }

    static Vector3 CellCenter(int x, int y) { return ground.GetCellCenterWorld(new Vector3Int(x, y, 0)); }

    static string PlaceObjects()
    {
        string log = "";
        // köprü
        var br = GameObject.Find("Bridge");
        if (br == null) br = new GameObject("Bridge");
        br.transform.position = (CellCenter(0, RiverBot) + CellCenter(0, RiverTop)) * 0.5f;
        var sr = br.GetComponent<SpriteRenderer>(); if (sr == null) sr = br.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Map/bridge_broken.png");
        sr.sortingLayerID = ground.GetComponent<TilemapRenderer>().sortingLayerID;
        sr.sortingOrder = -8;
        var blockGo = br.transform.Find("Blocker") != null ? br.transform.Find("Blocker").gameObject : new GameObject("Blocker");
        blockGo.transform.SetParent(br.transform, false);
        blockGo.transform.localPosition = new Vector3(0f, -0.1f, 0f);
        blockGo.layer = LayerMask.NameToLayer("Trees");
        var bc = blockGo.GetComponent<BoxCollider2D>(); if (bc == null) bc = blockGo.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(3.2f, 1.6f);
        var bb = br.GetComponent<BrokenBridge>(); if (bb == null) bb = br.AddComponent<BrokenBridge>();
        bb.blocker = bc;

        // çıkış ve dönüş noktası
        var exit = GameObject.Find("ExitToForest");
        if (exit != null) exit.transform.position = new Vector3(CellCenter(0, 0).x, CellCenter(0, MaxY).y + 0.2f, 0f);
        var back = GameObject.Find("Spawn_FromWorld");
        if (back != null) back.transform.position = new Vector3(CellCenter(0, 0).x, CellCenter(0, MaxY - 3).y, 0f);

        // düşman doğma noktaları
        var sp = GameObject.Find("SpawnPoints").transform;
        Vector2Int[] cells = { new Vector2Int(-37, 1), new Vector2Int(36, 1), new Vector2Int(-1, -31), new Vector2Int(0, 26) };
        for (int i = 0; i < sp.childCount && i < cells.Length; i++) sp.GetChild(i).position = CellCenter(cells[i].x, cells[i].y);

        // yol bulucu
        var pf = Object.FindFirstObjectByType<Pathfinder>();
        if (pf != null)
        {
            var so = new SerializedObject(pf);
            so.FindProperty("min").vector2IntValue = new Vector2Int(MinX, MinY);
            so.FindProperty("max").vector2IntValue = new Vector2Int(MaxX + 1, MaxY + 1);
            var arr = so.FindProperty("solidTilemaps");
            bool has = false;
            for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == water) has = true;
            if (!has) { arr.arraySize++; arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = water; }
            so.ApplyModifiedProperties();
        }

        // kamera sınırı
        var cb = GameObject.Find("CameraBounds").GetComponent<PolygonCollider2D>();
        Vector3 lo = CellCenter(MinX, MinY) - new Vector3(0.5f, 0.5f, 0f), hi = CellCenter(MaxX, MaxY) + new Vector3(0.5f, 0.5f, 0f);
        Undo.RecordObject(cb, "bounds");
        cb.points = new[] { new Vector2(lo.x, lo.y), new Vector2(hi.x, lo.y), new Vector2(hi.x, hi.y), new Vector2(lo.x, hi.y) };

        // kaynaklar
        var rn = GameObject.Find("ResourceNodes").transform;
        // önceki çalıştırmadan kalanları sil
        for (int i = rn.childCount - 1; i >= 0; i--) if (rn.GetChild(i).name.StartsWith("X_")) Object.DestroyImmediate(rn.GetChild(i).gameObject);
        GameObject tree = null, rock = null, bush = null, pebble = null;
        foreach (Transform c in rn)
        {
            if (tree == null && c.name == "Res_tree") tree = c.gameObject;
            if (rock == null && c.name == "Res_rock") rock = c.gameObject;
            if (bush == null && c.name == "Res_bush") bush = c.gameObject;
            if (pebble == null && c.name == "Res_pebble") pebble = c.gameObject;
        }
        var used = new List<Vector2Int>();
        foreach (Transform c in rn) used.Add(new Vector2Int(Mathf.FloorToInt(c.position.x + 0.97f), Mathf.FloorToInt(c.position.y - 0.55f)));

        int n = 0;
        n += Scatter(rock, "X_iron", new RectInt(Quarry.xMin + 1, Quarry.yMin + 1, Quarry.width - 2, Quarry.height - 2), 7, used, true);
        n += Scatter(rock, "X_rock", new RectInt(Quarry.xMin + 1, Quarry.yMin + 1, Quarry.width - 2, Quarry.height - 2), 7, used, false);
        n += Scatter(pebble, "X_pebble", new RectInt(Quarry.xMin - 2, Quarry.yMin - 2, Quarry.width + 4, Quarry.height + 4), 6, used, false);
        n += Scatter(tree, "X_tree", new RectInt(-28, 22, 56, 7), 12, used, false);
        n += Scatter(bush, "X_bush", new RectInt(-28, 22, 56, 7), 5, used, false);
        n += Scatter(tree, "X_tree", new RectInt(-12, 34, 24, 6), 6, used, false);
        n += Scatter(tree, "X_tree", new RectInt(31, -10, 16, 24), 6, used, false);
        n += Scatter(bush, "X_bush", new RectInt(31, -10, 16, 24), 4, used, false);
        n += Scatter(tree, "X_tree", new RectInt(18, -34, 30, 16), 5, used, false);
        n += Scatter(bush, "X_bush", new RectInt(-46, -32, 16, 16), 5, used, false);
        n += Scatter(tree, "X_tree", new RectInt(-46, -32, 16, 16), 4, used, false);
        n += Scatter(pebble, "X_pebble", new RectInt(-28, -34, 46, 10), 4, used, false);
        log += "nodes " + n;
        return log;
    }

    static bool Free(int x, int y)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (F(x + dx, y + dy)) return false;
                if (decor.GetTile(new Vector3Int(x + dx, y + dy, 0)) != null) return false;
                if (water.GetTile(new Vector3Int(x + dx, y + dy, 0)) != null) return false;
                if (y + dy >= RiverBot && y + dy <= RiverTop) return false;
            }
        if (x >= -3 && x <= 2 && y >= 18) return false;
        return true;
    }

    static int Scatter(GameObject tpl, string name, RectInt area, int count, List<Vector2Int> used, bool iron)
    {
        if (tpl == null) return 0;
        int placed = 0;
        for (int tries = 0; tries < 400 && placed < count; tries++)
        {
            int x = area.xMin + rng.Next(area.width), y = area.yMin + rng.Next(area.height);
            if (!In(x, y) || !Free(x, y)) continue;
            if (!iron && (InRect(Village, x, y, 1) || InRect(FarmA, x, y, 1) || InRect(FarmB, x, y, 1))) continue;
            bool near = false;
            foreach (var u in used) if ((u - new Vector2Int(x, y)).sqrMagnitude < 6) { near = true; break; }
            if (near) continue;
            used.Add(new Vector2Int(x, y));
            var go = Object.Instantiate(tpl, tpl.transform.parent);
            go.name = name;
            go.transform.position = CellCenter(x, y);
            if (iron)
            {
                var node = go.GetComponent<ResourceNode>();
                node.item = "iron"; node.amount = 1; node.time = 3.5f; node.tool = "pickaxe"; node.respawn = 150f; node.small = false;
                node.depletedSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Map/ore_small_dep.png");
                go.GetComponent<SpriteRenderer>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Map/ore_big.png");
                var bc = go.GetComponent<BoxCollider2D>();
                if (bc != null) { bc.size = new Vector2(1.2f, 0.5f); bc.offset = new Vector2(0f, -0.45f); }
            }
            placed++;
        }
        return placed;
    }


static void ScatterDecor()
    {
        int[] trees = { 3, 4, 15, 16 };
        var g2 = T(2, false);
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                bool oldArea = x >= -30 && x <= 29 && y >= -22 && y <= 21;
                if (oldArea) continue;
                var c = new Vector3Int(x, y, 0);
                int cur = Idx(decor.GetTile(c));
                if (cur == 3 || cur == 4 || cur == 15 || cur == 16 || cur == 29) decor.SetTile(c, null);
                if (F(x, y) || decor.GetTile(c) != null || water.GetTile(c) != null) continue;
                if (y >= RiverBot - 1 && y <= RiverTop + 1) continue;
                if (x >= -3 && x <= 2 && y >= 17) continue;
                if (InRect(Quarry, x, y, 1) || InRect(Village, x, y, 2) || InRect(FarmA, x, y, 2) || InRect(FarmB, x, y, 2)) continue;
                if (y >= -5 && y <= 6 && (x <= -26 && x >= -33 || x >= 25 && x <= 32)) continue;
                double r = rng.NextDouble();
                var up = new Vector3Int(x, y + 1, 0);
                if (r < 0.022)
                {
                    if (F(x, y + 1) || decor.GetTile(up) != null || y + 1 > MaxY || (y + 1 >= RiverBot - 1 && y + 1 <= RiverTop + 1)) continue;
                    bool org = rng.NextDouble() < 0.4;
                    decor.SetTile(c, T(org ? 15 : 16, true));
                    decor.SetTile(up, T(org ? 3 : 4, false));
                }
                else if (r < 0.03) decor.SetTile(c, T(29, false));
                else if (r < 0.09 && Idx(ground.GetTile(c)) <= 1) ground.SetTile(c, g2);
            }
    }
}
#endif
