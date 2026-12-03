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
        PropScatter.RunIn(world);
        AtmosphereSetup.SetupWorld(world);
        AtmosphereSetup.WorldLights(world, new[] { CellCenter(new Vector2Int(-17, -12)), CellCenter(new Vector2Int(-11, -12)) });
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
        var lens = cm.Lens; lens.OrthographicSize = 8f; cm.Lens = lens;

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

        // 1) Kıvrımlı yollar (düz çizgi yerine hafif yılan gibi kıvrılır)
        Vector2 cross = new Vector2(0.5f, -2.5f);
        Road(new Vector2(0.5f, MinY - 1), cross, 1.45f, 11);          // güney girişten kavşağa
        Blob(cross, 3.3f, 0.22f, 5, dirt);                           // kavşak meydanı
        Road(cross, NorthClearing, 1.35f, 17);                       // kuzey yolu
        Road(cross, WestClearing, 1.35f, 23);                        // batı yolu
        Road(cross, EastClearing, 1.35f, 29);                        // doğu yolu
        Road(new Vector2(0.5f, -12f), new Vector2(-12f, -14f), 1.15f, 31);   // köye giden patika
        Blob(Hamlet, 4.6f, 0.18f, 37, dirt);                         // köy avlusu

        // 2) Açıklıklar (gelecekteki ayı yuvaları) - düzensiz şekilli
        Blob(WestClearing, ClearingRadius + 0.3f, 0.3f, 41, dirt);
        Blob(NorthClearing, ClearingRadius + 0.3f, 0.3f, 43, dirt);
        Blob(EastClearing, ClearingRadius + 0.3f, 0.3f, 47, dirt);

        foreach (var d in dirt) { keepClear.Add(d); foreach (var n in Neighbors8(d)) keepClear.Add(n); }

        // 3) Orman sınırı (güney girişi açık) - iç kenarı girintili çıkıntılı
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                int dl = Border + Wobble(y, 1), dr = Border + Wobble(y, 2), db = Border + Wobble(x, 3), dt = Border + Wobble(x, 4);
                bool edge = x < MinX + dl || x > MaxX - dr || y < MinY + db || y > MaxY - dt;
                if (keepClear.Contains(new Vector2Int(x, y)) && !(x < MinX + Border || x > MaxX - Border || y < MinY + Border || y > MaxY - Border)) edge = false;
                if (!edge) continue;
                if (y < MinY + Border && x >= -2 && x <= 2) continue;   // güney giriş boşluğu
                forest.Add(new Vector2Int(x, y));
            }

        // 4) İç orman adacıkları - organik, yuvarlak-düzensiz şekiller
        float[,] patches =
        {
            { -27, 8.5f, 3.4f }, { -15.5f, 12, 3.2f }, { 11.5f, 14, 3.6f }, { 20.5f, 10.5f, 3f },
            { -27.5f, -17, 3.3f }, { 15.5f, -17, 3.4f }, { 7, -11.5f, 2.3f }, { -6.5f, 5.5f, 2.2f },
            { 27.5f, -16, 3.2f }, { -4.5f, 18.5f, 2.3f }, { 28, 7, 2.6f }, { 14.5f, -8, 1.9f },
            { -20, 3, 2f }, { 9, 4, 2.2f },
        };
        for (int i = 0; i < patches.GetLength(0); i++)
        {
            var blob = new HashSet<Vector2Int>();
            Blob(new Vector2(patches[i, 0], patches[i, 1]), patches[i, 2], 0.2f, 100 + i, blob);
            foreach (var p in blob)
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

    // İki nokta arasında kıvrımlı yol: düz hat + sinüs sapması (uçlarda sıfır), her adımda daire damgası
    static void Road(Vector2 a, Vector2 b, float radius, int seed, HashSet<Vector2Int> set = null)
    {
        if (set == null) set = dirt;
        Vector2 d = b - a;
        float len = d.magnitude;
        Vector2 perp = new Vector2(-d.y, d.x).normalized;
        float amp = Mathf.Min(2.6f, len * 0.09f);
        float freq = 0.8f + (seed % 5) * 0.12f;
        int steps = Mathf.CeilToInt(len * 2f);
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float wave = Mathf.Sin(t * Mathf.PI * 2f * freq + seed) * amp * Mathf.Sin(t * Mathf.PI);
            Vector2 p = a + d * t + perp * wave;
            Disc(p, radius, set);
        }
    }

    static void Disc(Vector2 c, float r, HashSet<Vector2Int> set)
    {
        int ri = Mathf.CeilToInt(r);
        for (int x = -ri; x <= ri; x++)
            for (int y = -ri; y <= ri; y++)
            {
                var cell = new Vector2Int(Mathf.FloorToInt(c.x) + x, Mathf.FloorToInt(c.y) + y);
                if (Vector2.Distance(new Vector2(cell.x + 0.5f, cell.y + 0.5f), c) <= r) set.Add(cell);
            }
    }

    // Düzensiz yuvarlak alan: yarıçap açıya göre birkaç sinüsle dalgalanır
    static void Blob(Vector2 c, float r, float rough, int seed, HashSet<Vector2Int> set)
    {
        int ri = Mathf.CeilToInt(r * (1f + rough)) + 1;
        for (int x = -ri; x <= ri; x++)
            for (int y = -ri; y <= ri; y++)
            {
                var cell = new Vector2Int(Mathf.FloorToInt(c.x) + x, Mathf.FloorToInt(c.y) + y);
                Vector2 v = new Vector2(cell.x + 0.5f, cell.y + 0.5f) - c;
                float ang = Mathf.Atan2(v.y, v.x);
                float rr = r * (1f + rough * (0.6f * Mathf.Sin(ang * 3f + seed) + 0.4f * Mathf.Sin(ang * 5f + seed * 1.7f)));
                if (v.magnitude <= rr) set.Add(cell);
            }
    }

    static void Blob(Vector2Int c, float r, float rough, int seed, HashSet<Vector2Int> set)
    {
        Blob(new Vector2(c.x + 0.5f, c.y + 0.5f), r, rough, seed, set);
    }

    // Orman kenarı için 0-2 arası dalgalı ek kalınlık
    static int Wobble(int along, int side)
    {
        float n = Mathf.PerlinNoise(along * 0.18f + side * 13.1f, side * 7.3f);
        return Mathf.FloorToInt(n * 3f);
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
                // Ağaçlar kümeler hâlinde: gürültü yüksek yerlerde sık, düşük yerlerde seyrek
                float dens = Mathf.PerlinNoise(x * 0.13f + 3.1f, y * 0.13f + 7.7f);
                r /= Mathf.Lerp(0.25f, 2.2f, dens * dens);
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
