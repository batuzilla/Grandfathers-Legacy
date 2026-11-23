#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Açık dünya sahnesini (OpenWorld.unity) kodla kurar.
// Menü: Tools > Grandfather > Açık Dünyayı Oluştur
// Harita Kenney Tiny Town karolarıyla çizilir: orman sınırı, yollar, kavşak, 3 açıklık (gelecekteki ayı yuvaları),
// terk edilmiş köy, rastgele ağaçlar. Kamera, UI, oyuncu gibi ortak objeler kale sahnesinden kopyalanır.
public static class OpenWorldBuilder
{
    const string CastleScenePath = "Assets/Scenes/SampleScene.unity";
    const string WorldScenePath = "Assets/Scenes/OpenWorld.unity";
    const string TileDir = "Assets/Map/Tiles/";
    const string SpriteDir = "Assets/Sprites/tiles/";

    // Harita sınırları (hücre)
    const int MinX = -35, MaxX = 34, MinY = -25, MaxY = 24;
    const int Border = 3;

    static System.Random rng;
    static Tilemap ground, decor;
    static HashSet<Vector2Int> dirt, forest, keepClear, used;
    static Dictionary<Vector2Int, bool> forestOrange;

    // Önemli noktalar (hücre)
    public static readonly Vector2Int WestClearing = new Vector2Int(-25, -3);
    public static readonly Vector2Int NorthClearing = new Vector2Int(0, 15);
    public static readonly Vector2Int EastClearing = new Vector2Int(24, -3);
    public static readonly Vector2Int Hamlet = new Vector2Int(-14, -15);
    const int ClearingRadius = 4;

    [MenuItem("Tools/Grandfather/Açık Dünyayı Oluştur")]
    public static void Build()
    {
        rng = new System.Random(1907);
        EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        var castle = EditorSceneManager.OpenScene(CastleScenePath, OpenSceneMode.Single);
        var world = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

        var copies = CopyShared(castle, world);
        BuildMap(world);
        BuildGameplay(world, copies);

        SceneManager.SetActiveScene(world);
        EditorSceneManager.SaveScene(world, WorldScenePath);
        EditorSceneManager.CloseScene(world, true);
        AddToBuildSettings(WorldScenePath);
        Debug.Log("Açık dünya oluşturuldu: " + WorldScenePath);
    }

    // ------------------------------------------------------------------ ortak objeler

    class Copies { public GameObject player, canvas, cmCam; }

    static Copies CopyShared(Scene castle, Scene world)
    {
        var c = new Copies();
        string[] names = { "Main Camera", "Global Light 2D", "CinemachineCamera", "Canvas", "EventSystem", "GameFx", "GlobalVolume" };
        foreach (var r in castle.GetRootGameObjects())
        {
            if (System.Array.IndexOf(names, r.name) < 0) continue;
            var copy = Object.Instantiate(r);
            copy.name = r.name;
            SceneManager.MoveGameObjectToScene(copy, world);
            if (r.name == "Canvas") c.canvas = copy;
            if (r.name == "CinemachineCamera") c.cmCam = copy;
        }

        // Oyuncu: prefab örneği
        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
        c.player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, world);

        // Kamera oyuncuyu takip etsin
        var cm = c.cmCam.GetComponent<CinemachineCamera>();
        cm.Follow = c.player.transform;
        var lens = cm.Lens; lens.OrthographicSize = 9f; cm.Lens = lens;

        // Envanter: eldeki silah oyuncunun çocuğu
        var inv = c.canvas.GetComponent<InventoryController>();
        if (inv != null) inv.weaponPivot = c.player.transform.Find("WeaponPivot").gameObject;

        // Ses, duraklatma, diyalog: kale Story objesinden kopyala (kaleye özgü referanslar boşaltılır)
        var castleStory = GameObject.Find("Story");
        var systems = new GameObject("Systems");
        SceneManager.MoveGameObjectToScene(systems, world);
        CopyComponent<GameAudio>(castleStory, systems);
        CopyComponent<PauseMenu>(castleStory, systems);
        CopyComponent<DialogueUI>(castleStory, systems);
        var ga = systems.GetComponent<GameAudio>();
        ga.spawner = null; ga.house = null; ga.player = null;
        systems.AddComponent<WorldDeath>();
        return c;
    }

    static T CopyComponent<T>(GameObject from, GameObject to) where T : Component
    {
        var src = from.GetComponent<T>();
        var dst = to.AddComponent<T>();
        if (src != null) EditorUtility.CopySerialized(src, dst);
        return dst;
    }

    // ------------------------------------------------------------------ harita

    static void BuildMap(Scene world)
    {
        var gridGo = new GameObject("Grid", typeof(Grid));
        SceneManager.MoveGameObjectToScene(gridGo, world);
        ground = MakeTilemap(gridGo, "Ground", -10, false, 0);
        decor = MakeTilemap(gridGo, "Decor", 5, true, LayerMask.NameToLayer("Trees"));

        dirt = new HashSet<Vector2Int>();
        forest = new HashSet<Vector2Int>();
        keepClear = new HashSet<Vector2Int>();
        used = new HashSet<Vector2Int>();
        forestOrange = new Dictionary<Vector2Int, bool>();

        // 1) Yollar (3 karo genişliğinde)
        Rect(-1, MinY, 1, -4, dirt);                 // güney girişten kavşağa
        Rect(-3, -6, 3, 0, dirt);                    // kavşak meydanı
        Rect(-1, 0, 1, NorthClearing.y - 3, dirt);   // kuzey yolu
        Rect(WestClearing.x + 3, -4, -3, -2, dirt);  // batı yolu
        Rect(3, -4, EastClearing.x - 3, -2, dirt);   // doğu yolu
        Rect(-11, -15, -2, -13, dirt);               // köye giden patika (güney yolundan batıya)
        Rect(-19, -19, -9, -11, dirt);               // köy avlusu

        // 2) Açıklıklar (gelecekteki ayı yuvaları)
        Circle(WestClearing, ClearingRadius, dirt);
        Circle(NorthClearing, ClearingRadius, dirt);
        Circle(EastClearing, ClearingRadius, dirt);

        foreach (var d in dirt) { keepClear.Add(d); foreach (var n in Neighbors8(d)) keepClear.Add(n); }

        // 3) Orman sınırı (güney girişi açık)
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                bool edge = x < MinX + Border || x > MaxX - Border || y < MinY + Border || y > MaxY - Border;
                if (!edge) continue;
                if (y < MinY + Border && x >= -2 && x <= 2) continue;   // güney giriş boşluğu
                forest.Add(new Vector2Int(x, y));
            }

        // 4) İç orman adacıkları
        int[,] patches =
        {
            { -30, 6, -24, 11 }, { -19, 10, -12, 14 }, { 8, 12, 15, 16 }, { 18, 8, 23, 13 },
            { -30, -20, -25, -14 }, { 12, -19, 19, -15 }, { 5, -13, 9, -10 }, { -8, 4, -5, 7 },
            { 25, -19, 30, -13 }, { -6, 17, -3, 20 }, { 26, 5, 30, 9 }, { 13, -9, 16, -7 },
        };
        for (int i = 0; i < patches.GetLength(0); i++)
            for (int x = patches[i, 0]; x <= patches[i, 2]; x++)
                for (int y = patches[i, 1]; y <= patches[i, 3]; y++)
                {
                    var p = new Vector2Int(x, y);
                    if (!keepClear.Contains(p)) { forest.Add(p); forestOrange[p] = (i % 3 == 1); }   // her adacık tek renk
                }

        // Sınır ormanı: büyük renk blokları (küçük parçalar yarım ağaç gibi görünür)
        foreach (var p in forest)
        {
            if (forestOrange.ContainsKey(p)) continue;
            int bx = Mathf.FloorToInt((p.x + 101) / 11f), by = Mathf.FloorToInt((p.y + 102) / 11f);   // blok sınırları kenar ormanını bölmesin
            forestOrange[p] = ((bx * 31 + by * 17) % 3) == 0;
        }

        // 5) Zemin
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                var p = new Vector2Int(x, y);
                if (dirt.Contains(p)) continue;
                double r = rng.NextDouble();
                ground.SetTile(V(p), T(r < 0.03 ? 2 : r < 0.18 ? 1 : 0, false));
            }
        foreach (var p in dirt) ground.SetTile(V(p), T(DirtTile(p), false));

        // 6) Orman karoları (kenar/köşe parçaları komşulara göre seçilir)
        foreach (var p in forest) { decor.SetTile(V(p), T(ForestTile(p), true)); used.Add(p); }

        // 7) Terk edilmiş köy
        BuildHamlet();

        // 8) Açıklık süsleri ve tabelalar
        DecorateClearing(WestClearing);
        DecorateClearing(NorthClearing);
        DecorateClearing(EastClearing);
        Place(new Vector2Int(4, 1), 83, true);       // kavşak tabelası
        Place(new Vector2Int(2, -22), 83, true);     // giriş tabelası

        // 9) Rastgele ağaçlar, mantarlar, filizler
        Scatter();
    }

    static Tilemap MakeTilemap(GameObject grid, string name, int order, bool collider, int layer)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(grid.transform, false);
        go.layer = layer;
        go.GetComponent<TilemapRenderer>().sortingOrder = order;
        if (collider) go.AddComponent<TilemapCollider2D>();
        return go.GetComponent<Tilemap>();
    }

    static void Rect(int x0, int y0, int x1, int y1, HashSet<Vector2Int> set)
    {
        for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
            for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                set.Add(new Vector2Int(x, y));
    }

    static void Circle(Vector2Int c, int r, HashSet<Vector2Int> set)
    {
        for (int x = -r; x <= r; x++)
            for (int y = -r; y <= r; y++)
                if (x * x + y * y <= r * r + r * 0.6f) set.Add(new Vector2Int(c.x + x, c.y + y));
    }

    static IEnumerable<Vector2Int> Neighbors8(Vector2Int p)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (dx != 0 || dy != 0) yield return new Vector2Int(p.x + dx, p.y + dy);
    }

    // Toprak karosu: kenarı çimen olan taraflara göre kenar/köşe parçası
    static int DirtTile(Vector2Int p)
    {
        bool n = dirt.Contains(p + Vector2Int.up) || p.y == MaxY;
        bool s = dirt.Contains(p + Vector2Int.down) || p.y == MinY;
        bool w = dirt.Contains(p + Vector2Int.left);
        bool e = dirt.Contains(p + Vector2Int.right);
        if (!n && !w) return 12; if (!n && !e) return 14; if (!s && !w) return 36; if (!s && !e) return 38;
        if (!n) return 13; if (!s) return 37; if (!w) return 24; if (!e) return 26;
        return rng.NextDouble() < 0.06 ? 41 : 25;
    }

    // Orman karosu: Tiny Town ağaç kümesi parçaları (üst/orta/alt x sol/orta/sağ)
    static int ForestTile(Vector2Int p)
    {
        bool o = forestOrange[p];
        bool n = Same(p + Vector2Int.up, o) || p.y == MaxY;
        bool s = Same(p + Vector2Int.down, o) || p.y == MinY;
        bool w = Same(p + Vector2Int.left, o) || p.x == MinX;
        bool e = Same(p + Vector2Int.right, o) || p.x == MaxX;
        int row = !n ? 0 : !s ? 2 : 1;          // 0 üst, 1 orta, 2 alt
        int col = !w ? 0 : !e ? 2 : 1;          // 0 sol, 1 orta, 2 sağ
        int baseId = o ? 9 : 6;
        return baseId + row * 12 + col;
    }

    static bool Same(Vector2Int p, bool orange)
    {
        bool f;
        return forestOrange.TryGetValue(p, out f) && f == orange && forest.Contains(p);
    }

    static void BuildHamlet()
    {
        // Kırmızı çatılı ev
        House(new Vector2Int(-18, -12), false);
        // Gri çatılı (eski) ev
        House(new Vector2Int(-12, -12), true);
        // Kuyu, kütük, fıçılar
        Place(new Vector2Int(-15, -17), 104, true);
        Place(new Vector2Int(-10, -18), 106, true);
        Place(new Vector2Int(-19, -18), 107, true);
        Place(new Vector2Int(-18, -18), 131, true);
        // Yarım kalmış çit (yıkık köy havası)
        for (int x = -21; x <= -7; x++)
        {
            if (x % 4 == 0) continue;
            Place(new Vector2Int(x, -21), 81, true);
        }
        Place(new Vector2Int(-22, -21), 68, true);
        Place(new Vector2Int(-6, -21), 70, true);
    }

    static void House(Vector2Int bottomLeft, bool gray)
    {
        int roofTop = gray ? 48 : 52, roofBottom = gray ? 60 : 64;
        int wallL = gray ? 76 : 72, door = gray ? 89 : 85, wallR = gray ? 79 : 75;
        var b = bottomLeft;
        Place(b + new Vector2Int(0, 2), roofTop, true); Place(b + new Vector2Int(1, 2), roofTop + 1, true); Place(b + new Vector2Int(2, 2), roofTop + 2, true);
        Place(b + new Vector2Int(0, 1), roofBottom, true); Place(b + new Vector2Int(1, 1), roofBottom + 1, true); Place(b + new Vector2Int(2, 1), roofBottom + 2, true);
        Place(b, wallL, true); Place(b + new Vector2Int(1, 0), door, true); Place(b + new Vector2Int(2, 0), wallR, true);
    }

    static void DecorateClearing(Vector2Int c)
    {
        // Kenarlarda mantar ve kütük; ortası boş (Final 3'te yuva gelecek)
        Place(c + new Vector2Int(-ClearingRadius - 1, 1), 29, false);
        Place(c + new Vector2Int(ClearingRadius + 1, -2), 29, false);
        Place(c + new Vector2Int(2, ClearingRadius + 1), 106, true);
    }

    static void Scatter()
    {
        for (int x = MinX + Border; x <= MaxX - Border; x++)
            for (int y = MinY + Border; y <= MaxY - Border; y++)
            {
                var p = new Vector2Int(x, y);
                if (keepClear.Contains(p) || used.Contains(p) || forest.Contains(p)) continue;
                double r = rng.NextDouble();
                bool orange = rng.NextDouble() < 0.4;
                if (r < 0.035)
                {
                    // uzun ağaç: üst parça + gövde (iki hücre de boş olmalı)
                    var up = p + Vector2Int.up;
                    if (!keepClear.Contains(up) && !used.Contains(up) && !forest.Contains(up))
                    {
                        Place(up, orange ? 3 : 4, true);
                        Place(p, orange ? 15 : 16, true);
                    }
                }
                else if (r < 0.07) Place(p, orange ? 27 : 28, true);
                else if (r < 0.08) Place(p, 29, false);   // mantar
                else if (r < 0.085) Place(p, 5, true);    // çalı
            }
    }

    static void Place(Vector2Int p, int id, bool solid)
    {
        decor.SetTile(V(p), T(id, solid));
        used.Add(p);
    }

    static Vector3Int V(Vector2Int p) { return new Vector3Int(p.x, p.y, 0); }

    // Karo varlığını bulur, yoksa sprite'tan oluşturur.
    static readonly Dictionary<string, TileBase> cache = new Dictionary<string, TileBase>();
    static TileBase T(int id, bool solid)
    {
        string name = "tile_" + id.ToString("0000") + (solid ? "_solid" : "_free");
        TileBase t;
        if (cache.TryGetValue(name, out t)) return t;
        t = AssetDatabase.LoadAssetAtPath<TileBase>(TileDir + name + ".asset");
        if (t == null)
        {
            // Aynı karonun diğer çeşidi varsa onu kullan
            string other = "tile_" + id.ToString("0000") + (solid ? "_free" : "_solid");
            t = AssetDatabase.LoadAssetAtPath<TileBase>(TileDir + other + ".asset");
        }
        if (t == null)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteDir + "tile_" + id.ToString("0000") + ".png");
            tile.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, TileDir + name + ".asset");
            t = tile;
        }
        cache[name] = t;
        return t;
    }

    // ------------------------------------------------------------------ oynanış objeleri

    static Vector3 CellCenter(Vector2Int c) { return ground.GetCellCenterWorld(V(c)); }

    static void BuildGameplay(Scene world, Copies copies)
    {
        // Giriş/dönüş
        var spawn = new GameObject("Spawn_FromCastle");
        SceneManager.MoveGameObjectToScene(spawn, world);
        spawn.transform.position = CellCenter(new Vector2Int(0, MinY + 4));
        spawn.AddComponent<SpawnPoint>().id = "FromCastle";
        copies.player.transform.position = spawn.transform.position;

        var exit = new GameObject("ExitToCastle");
        SceneManager.MoveGameObjectToScene(exit, world);
        exit.transform.position = CellCenter(new Vector2Int(0, MinY)) + new Vector3(0f, -0.1f, 0f);
        var box = exit.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(3f, 0.9f);
        var se = exit.AddComponent<SceneExit>();
        se.targetScene = "SampleScene";
        se.targetSpawn = "FromWorld";
        se.requiresBoss = false;
        se.arriveMessage = "Kaleye döndün.";

        // Kamera harita dışını göstermesin
        CameraBounds.Setup(copies.cmCam, world, new Rect(MinX, MinY, MaxX - MinX + 1, MaxY - MinY + 1));

        // Yol bulma (ayılar için)
        var pfGo = new GameObject("Pathfinder");
        SceneManager.MoveGameObjectToScene(pfGo, world);
        var pf = pfGo.AddComponent<Pathfinder>();
        pf.alignTo = ground;
        pf.blockedMask = 1 << LayerMask.NameToLayer("Trees");
        pf.min = new Vector2Int(MinX - 1, MinY - 1);
        pf.max = new Vector2Int(MaxX + 2, MaxY + 2);

        // Dolaşan ayılar
        var bearsGo = new GameObject("WorldBears");
        SceneManager.MoveGameObjectToScene(bearsGo, world);
        var wb = bearsGo.AddComponent<WorldBearSpawner>();
        wb.bearPrefab = AssetDatabase.LoadAssetAtPath<Enemy>("Assets/Prefabs/Enemy.prefab");
        wb.zones = new[]
        {
            Zone("Batı açıklığı", WestClearing, 4f, 3),
            Zone("Kuzey açıklığı", NorthClearing, 4f, 3),
            Zone("Doğu açıklığı", EastClearing, 4f, 3),
            Zone("Terk edilmiş köy", Hamlet, 4f, 2),
            Zone("Orman yolu", new Vector2Int(14, 3), 4f, 2),
        };

        // Kelebekler (kaleden birkaç süs kopyala)
        var life = GameObject.Find("WorldLife");
        if (life != null)
        {
            var lifeCopy = new GameObject("WorldLife");
            SceneManager.MoveGameObjectToScene(lifeCopy, world);
            int k = 0;
            foreach (Transform t in life.transform)
            {
                if (t.name != "butterfly") continue;
                var b = Object.Instantiate(t.gameObject, lifeCopy.transform);
                b.name = "butterfly";
                b.transform.position = CellCenter(new Vector2Int(-20 + k * 9, (k % 2 == 0) ? 6 : -9));
                k++;
            }
        }
    }

    static WorldBearSpawner.Zone Zone(string name, Vector2Int c, float r, int count)
    {
        return new WorldBearSpawner.Zone { name = name, center = CellCenter(c), radius = r, count = count, respawnDelay = 35f };
    }

    static void AddToBuildSettings(string path)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var s in list) if (s.path == path) return;
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
#endif
