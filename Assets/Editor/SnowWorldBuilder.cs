#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Birinci yuvanın içindeki karlı dünya (SnowWorld.unity). Menü: Tools > Grandfather > Karlı Dünyayı Oluştur
// 220 x 170 hücre: açık dünyanın yaklaşık 10 katı alan. Güneyde yuva çıkışı, kuzeyde boss arenası,
// arada kıvrılan ana patika, yan yollarla bağlı keşif bölgeleri, donmuş göller, sık çam ormanları.
public static class SnowWorldBuilder
{
    const string CastleScenePath = "Assets/Scenes/SampleScene.unity";
    // Tema parametreleri (varsayılan: kar). BiomeWorldBuilder çöl / volkan için bunları değiştirip Build() çağırır.
    public static string ScenePath = "Assets/Scenes/SnowWorld.unity";
    public static string FloorTex = "Assets/Sprites/Snow/SnowFloor.png";
    public static string PaddedTex = "Assets/Sprites/Snow/SnowFloorPadded.png";
    public static string NatureTex = "Assets/Sprites/Snow/SnowNature.png";
    public static string TileDir = "Assets/Map/SnowTiles/";
    public static int Seed = 2077;
    public static bool SnowTheme = true;    // false: kar atmosferi/iklimi kurulmaz (tema kendi atmosferini ekler)
    public static string ExitSpawn = "FromDenWest";
    public static string ExitMessage = "Yuvadan çıktın. Batı yuvası hâlâ kalkanla korunuyor.";
    public static string[] ZoneNames = { "Buz Kapısı", "Terk Edilmiş Kamp", "Kristal Vadisi", "Ayna Göl", "Kurumuş Orman", "Sessiz Göl", "Donmuş Köy", "Buz Mağarası", "Gözetleme Tepesi", "Kar Kralının Tahtı" };

    // Yerleşim: 0 kar (orijinal), 1 çöl (açık kum düzlükleri, vahalar), 2 volkan (dar kanyonlar, lav gölleri)
    public static int Layout = 0;
    public static float ForestDensity = 0.47f;   // büyüdükçe orman/kaya duvarı azalır
    public static Color DenTint = new Color(0.85f, 0.92f, 1f);

    public static void ApplyLayout(int v)
    {
        Layout = v;
        Entrance = new Vector2Int(0, 10);
        if (v == 1)
        {
            ForestDensity = 0.56f; DenTint = new Color(1f, 0.86f, 0.62f);
            Camp = new Vector2Int(70, 30); CrystalValley = new Vector2Int(-72, 44); WestLake = new Vector2Int(30, 78);
            DeadWood = new Vector2Int(-40, 92); EastLake = new Vector2Int(-82, 128); FrozenVillage = new Vector2Int(62, 122);
            IceCave = new Vector2Int(92, 156); Lookout = new Vector2Int(-58, 156); BossArena = new Vector2Int(10, 152);
        }
        else if (v == 2)
        {
            ForestDensity = 0.43f; DenTint = new Color(0.62f, 0.46f, 0.42f);
            Camp = new Vector2Int(-40, 28); CrystalValley = new Vector2Int(50, 22); WestLake = new Vector2Int(-70, 76);
            DeadWood = new Vector2Int(70, 70); EastLake = new Vector2Int(20, 104); FrozenVillage = new Vector2Int(-30, 130);
            IceCave = new Vector2Int(-88, 150); Lookout = new Vector2Int(80, 150); BossArena = new Vector2Int(30, 153);
        }
        else
        {
            ForestDensity = 0.47f; DenTint = new Color(0.85f, 0.92f, 1f);
            Camp = new Vector2Int(-68, 24); CrystalValley = new Vector2Int(68, 38); WestLake = new Vector2Int(-55, 64);
            DeadWood = new Vector2Int(40, 64); EastLake = new Vector2Int(60, 96); FrozenVillage = new Vector2Int(-52, 118);
            IceCave = new Vector2Int(-84, 148); Lookout = new Vector2Int(86, 142); BossArena = new Vector2Int(0, 154);
        }
    }

    public static void ResetTheme()
    {
        ApplyLayout(0);
        ScenePath = "Assets/Scenes/SnowWorld.unity"; FloorTex = "Assets/Sprites/Snow/SnowFloor.png"; PaddedTex = "Assets/Sprites/Snow/SnowFloorPadded.png";
        NatureTex = "Assets/Sprites/Snow/SnowNature.png"; TileDir = "Assets/Map/SnowTiles/"; Seed = 2077; SnowTheme = true;
        ExitSpawn = "FromDenWest"; ExitMessage = "Yuvadan çıktın. Batı yuvası hâlâ kalkanla korunuyor.";
        ZoneNames = new[] { "Buz Kapısı", "Terk Edilmiş Kamp", "Kristal Vadisi", "Ayna Göl", "Kurumuş Orman", "Sessiz Göl", "Donmuş Köy", "Buz Mağarası", "Gözetleme Tepesi", "Kar Kralının Tahtı" };
        cache.Clear();
    }

    public const int MinX = -110, MaxX = 109, MinY = 0, MaxY = 169;
    const int W = MaxX - MinX + 1, H = MaxY - MinY + 1;
    const int Border = 6;

    // Bölgeler (hücre)
    public static Vector2Int Entrance = new Vector2Int(0, 10);
    public static Vector2Int BossArena = new Vector2Int(0, 154);
    public static Vector2Int Camp = new Vector2Int(-68, 24);          // terk edilmiş kamp
    public static Vector2Int CrystalValley = new Vector2Int(68, 38);  // kristal vadisi
    public static Vector2Int WestLake = new Vector2Int(-55, 64);      // büyük donmuş göl
    public static Vector2Int EastLake = new Vector2Int(60, 96);
    public static Vector2Int FrozenVillage = new Vector2Int(-52, 118);// donmuş köy
    public static Vector2Int IceCave = new Vector2Int(-84, 148);      // buz mağarası
    public static Vector2Int Lookout = new Vector2Int(86, 142);       // gözetleme tepesi
    public static Vector2Int DeadWood = new Vector2Int(40, 64);       // kurumuş orman

    static System.Random rng;
    static bool[,] clear, ice, forest, taken, path;
    static Tilemap ground, detail, blockers, decor;
    static float nox, noy;

    [MenuItem("Tools/Grandfather/Karlı Dünyayı Oluştur")]
    public static void Build()
    {
        cache.Clear();
        PrepareSprites();
        rng = new System.Random(Seed);
        nox = (float)rng.NextDouble() * 1000f; noy = (float)rng.NextDouble() * 1000f;

        var castle = EditorSceneManager.OpenScene(CastleScenePath, OpenSceneMode.Single);
        var world = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var copies = OpenWorldBuilder.CopyShared(castle, world);

        BuildMap(world);
        BuildGameplay(world, copies);

        SceneManager.SetActiveScene(world);
        AtmosphereSetup.SetupWorld(world);
        if (SnowTheme) SnowAtmosphere(world);
        EditorSceneManager.SaveScene(world, ScenePath);
        EditorSceneManager.CloseScene(world, true);
        OpenWorldBuilder.AddToBuildSettings(ScenePath);
        Debug.Log("Karlı dünya oluşturuldu: " + ScenePath);
    }

    // ------------------------------------------------------------------ sprite ve karo hazırlığı

    static readonly Dictionary<string, RectInt> NatureRects = new Dictionary<string, RectInt>
    {
        { "PineGreenSnow", new RectInt(128, 304, 32, 32) },
        { "PineSnow", new RectInt(160, 304, 32, 32) },
        { "SnowBush", new RectInt(192, 304, 32, 32) },
        { "DeadTree", new RectInt(64, 304, 32, 32) },
        { "PineGroupSnow", new RectInt(128, 208, 64, 48) },
        { "PineGroupGreen", new RectInt(64, 208, 64, 48) },
        { "WhiteTree", new RectInt(96, 0, 48, 48) },
        { "SnowBushCluster", new RectInt(128, 256, 64, 48) },
        { "SnowRock", new RectInt(32, 112, 32, 32) },
        { "TealRock", new RectInt(0, 112, 32, 32) },
        { "SmallSnowRock", new RectInt(64, 128, 16, 16) },
        { "Snowball", new RectInt(80, 128, 16, 16) },
        { "IceShard", new RectInt(112, 128, 16, 16) },
        { "TealPebble", new RectInt(128, 128, 16, 16) },
        { "IceCrystals", new RectInt(144, 128, 16, 16) },
        { "FrostGrass", new RectInt(128, 112, 16, 16) },
        { "FrostSprig", new RectInt(144, 112, 16, 16) },
        { "Stump", new RectInt(192, 112, 16, 16) },
    };

    public static void PrepareSprites()
    {
        // Zemin: 16x16 ızgara, isimler F_satır_sütun (satır yukarıdan sayılır)
        var fi = (TextureImporter)AssetImporter.GetAtPath(FloorTex);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(FloorTex);
        int th = tex.height;
        var metas = new List<SpriteMetaData>();
        for (int r = 0; r < th / 16; r++)
            for (int c = 0; c < tex.width / 16; c++)
            {
                int y = th - 16 * (r + 1);
                if (y < 0) continue;
                metas.Add(new SpriteMetaData { name = "F_" + r + "_" + c, rect = new Rect(c * 16, y, 16, 16), alignment = (int)SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) });
            }
        Configure(fi, metas);

        // Doğa: elle seçilmiş dikdörtgenler; ağaç/kaya pivotu gövdenin olduğu alt hücrede
        var ni = (TextureImporter)AssetImporter.GetAtPath(NatureTex);
        metas = new List<SpriteMetaData>();
        foreach (var kv in NatureRects)
        {
            var rc = kv.Value;
            Vector2 pivot = rc.height <= 16 ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 8f / rc.height);
            metas.Add(new SpriteMetaData { name = kv.Key, rect = new Rect(rc.x, rc.y, rc.width, rc.height), alignment = (int)SpriteAlignment.Custom, pivot = pivot });
        }
        Configure(ni, metas);
        string dir = TileDir.TrimEnd('/');
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Map", System.IO.Path.GetFileName(dir));
    }

    static void Configure(TextureImporter imp, List<SpriteMetaData> metas)
    {
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Multiple;
        imp.spritePixelsPerUnit = 16;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
#pragma warning disable 618
        imp.spritesheet = metas.ToArray();
#pragma warning restore 618
        imp.SaveAndReimport();
    }

    static readonly Dictionary<string, TileBase> cache = new Dictionary<string, TileBase>();
    static Sprite FindSprite(string texPath, string name)
    {
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(texPath))
            if (o is Sprite && o.name == name) return (Sprite)o;
        return null;
    }

    // F_r_c -> zemin karosu, diğerleri doğa sprite'ı. solid: hücre çarpışmalı
    public static TileBase T(string key, bool solid = false)
    {
        string name = key + (solid ? "_solid" : "");
        TileBase t;
        if (cache.TryGetValue(name, out t)) return t;
        t = AssetDatabase.LoadAssetAtPath<TileBase>(TileDir + name + ".asset");
        if (t == null)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = FindSprite(key.StartsWith("F_") ? PaddedTex : NatureTex, key);
            tile.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, TileDir + name + ".asset");
            t = tile;
        }
        cache[name] = t;
        return t;
    }

    // Görünmez engel karosu (orman içi, harita sınırı)
    static TileBase Blocker()
    {
        TileBase t;
        if (cache.TryGetValue("__blocker", out t)) return t;
        t = AssetDatabase.LoadAssetAtPath<TileBase>(TileDir + "Blocker.asset");
        if (t == null)
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = FindSprite(FloorTex, "F_19_0");   // çarpışma şekli için; renderer kapalı
            tile.color = new Color(1, 1, 1, 0);
            tile.colliderType = Tile.ColliderType.Grid;
            AssetDatabase.CreateAsset(tile, TileDir + "Blocker.asset");
            t = tile;
        }
        cache["__blocker"] = t;
        return t;
    }

    // ------------------------------------------------------------------ harita

    static bool In(int x, int y) { return x >= MinX && x <= MaxX && y >= MinY && y <= MaxY; }
    static int IX(int x) { return x - MinX; }
    static int IY(int y) { return y - MinY; }
    static bool Get(bool[,] a, int x, int y) { return In(x, y) && a[IX(x), IY(y)]; }
    static void Set(bool[,] a, int x, int y, bool v) { if (In(x, y)) a[IX(x), IY(y)] = v; }
    static float Rand() { return (float)rng.NextDouble(); }
    static float Hash(int x, int y, int s)
    {
        int h = x * 374761393 + y * 668265263 + s * 982451653;
        h = (h ^ (h >> 13)) * 1274126177;
        return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
    }

    static Tilemap MakeTilemap(GameObject grid, string name, int order, bool collider, int layer, bool visible = true)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(grid.transform, false);
        go.layer = layer;
        var tr = go.GetComponent<TilemapRenderer>();
        tr.sortingOrder = order;
        tr.enabled = visible;
        if (collider) go.AddComponent<TilemapCollider2D>();
        return go.GetComponent<Tilemap>();
    }

    static void BuildMap(Scene world)
    {
        clear = new bool[W, H]; ice = new bool[W, H]; forest = new bool[W, H]; taken = new bool[W, H]; path = new bool[W, H];

        var grid = new GameObject("Grid", typeof(Grid));
        SceneManager.MoveGameObjectToScene(grid, world);
        int trees = LayerMask.NameToLayer("Trees");
        ground = MakeTilemap(grid, "Ground", -10, false, 0);
        detail = MakeTilemap(grid, "GroundDetail", -9, false, 0);
        blockers = MakeTilemap(grid, "Blockers", 0, true, trees, false);
        decor = MakeTilemap(grid, "Decor", 2, false, trees);
        // Ağaçlar/kayalar oyuncuyla aynı katmanda, Y'ye göre sıralansın (önündeysen önde, arkasındaysan arkada)
        decor.GetComponent<TilemapRenderer>().mode = TilemapRenderer.Mode.Individual;

        // 1) Ana patika: yuvadan boss arenasına kıvrılarak çıkar
        if (Layout == 1) DesertRoads();
        else if (Layout == 2) VolcanoRoads();
        else
        {
        Vector2[] trail = { V(Entrance), new Vector2(6, 22), new Vector2(-8, 42), new Vector2(4, 62), new Vector2(-12, 84),
                            new Vector2(6, 104), new Vector2(-6, 124), new Vector2(2, 140), V(BossArena) };
        for (int i = 0; i < trail.Length - 1; i++) Road(trail[i], trail[i + 1], 2.6f, 10 + i);

        // 2) Yan yollar: bölgelere
        Road(new Vector2(6, 22), V(Camp), 2f, 30);
        Road(new Vector2(6, 22), V(CrystalValley), 2f, 31);
        Road(new Vector2(-8, 42), V(WestLake) + new Vector2(14, -6), 2f, 32);
        Road(new Vector2(4, 62), V(DeadWood), 2f, 33);
        Road(new Vector2(6, 104), V(EastLake) + new Vector2(-12, 0), 2f, 34);
        Road(new Vector2(-6, 124), V(FrozenVillage), 2f, 35);
        Road(V(FrozenVillage), V(IceCave), 1.8f, 36);
        Road(new Vector2(2, 140), V(Lookout), 1.8f, 37);
        Road(V(CrystalValley), V(EastLake) + new Vector2(4, -12), 1.8f, 38);
        Road(V(Camp), V(WestLake) + new Vector2(-4, -14), 1.8f, 39);
        }

        // 3) Açıklıklar
        Blob(V(Entrance) + new Vector2(0, 3), 6f, 0.2f, 1, clear);
        Blob(V(BossArena), 15f, 0.12f, 2, clear);
        Blob(V(BossArena), 10f, 0.1f, 2, path);
        Blob(V(Camp), 6f, 0.25f, 3, path);
        Blob(V(FrozenVillage), 7f, 0.25f, 5, path);
        Blob(V(Entrance) + new Vector2(0, 3), 4f, 0.2f, 1, path);
        Blob(V(Camp), 10f, 0.25f, 3, clear);
        Blob(V(CrystalValley), 12f, 0.3f, 4, clear);
        Blob(V(FrozenVillage), 11f, 0.25f, 5, clear);
        Blob(V(IceCave), 8f, 0.25f, 6, clear);
        Blob(V(Lookout), 8f, 0.25f, 7, clear);
        Blob(V(DeadWood), 10f, 0.3f, 8, clear);
        for (int i = 0; i < 14; i++)   // küçük rastgele açıklıklar (keşif cepleri)
        {
            var c = new Vector2(Mathf.Lerp(MinX + 16, MaxX - 16, Rand()), Mathf.Lerp(MinY + 20, MaxY - 24, Rand()));
            Blob(c, 4f + Rand() * 4f, 0.3f, 50 + i, clear);
        }

        // 4) Donmuş göller (buz da yürünebilir zemin)
        if (Layout == 1)
        {
            // vahalar: az ve küçük, büyük vaha ortada
            Blob(V(WestLake), 13f, 0.3f, 60, ice);
            Blob(V(EastLake), 9f, 0.35f, 61, ice);
            Blob(new Vector2(70, 60), 5f, 0.3f, 62, ice);
            Blob(new Vector2(-30, 122), 5f, 0.3f, 63, ice);
            Blob(new Vector2(92, 100), 4f, 0.3f, 64, ice);
        }
        else if (Layout == 2)
        {
            // lav gölleri: çok ve dağınık
            Blob(V(WestLake), 15f, 0.35f, 60, ice);
            Blob(V(EastLake), 10f, 0.35f, 61, ice);
            Blob(new Vector2(62, 110), 6f, 0.35f, 62, ice);
            Blob(new Vector2(-62, 40), 5f, 0.35f, 63, ice);
            Blob(new Vector2(-52, 104), 6f, 0.35f, 64, ice);
            Blob(new Vector2(92, 40), 5f, 0.35f, 65, ice);
            Blob(new Vector2(50, 132), 5f, 0.35f, 66, ice);
            Blob(new Vector2(-8, 66), 4f, 0.35f, 67, ice);
        }
        else
        {
        Blob(V(WestLake), 16f, 0.25f, 60, ice);
        Blob(V(EastLake), 13f, 0.25f, 61, ice);
        Blob(new Vector2(28, 128), 7f, 0.3f, 62, ice);
        Blob(new Vector2(-24, 30), 6f, 0.3f, 63, ice);
        Blob(new Vector2(80, 12), 6f, 0.3f, 64, ice);
        Blob(new Vector2(-88, 100), 8f, 0.3f, 65, ice);
        Blob(new Vector2(-30, 150), 6f, 0.3f, 66, ice);
        }
        for (int k = 0; k < 4; k++) CleanIce();

        // 5) Orman: gürültüye göre sık ve seyrek bölgeler + kalın sınır
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                int edge = Mathf.Min(Mathf.Min(x - MinX, MaxX - x), Mathf.Min(y - MinY, MaxY - y));
                int wob = Mathf.RoundToInt(Mathf.PerlinNoise(x * 0.12f + nox, y * 0.12f + noy) * 4f);
                if (edge < Border + wob && !Get(clear, x, y)) { Set(forest, x, y, true); continue; }
                if (edge < 2) { Set(forest, x, y, true); continue; }
                if (Get(clear, x, y) || Get(ice, x, y)) continue;
                float n = Mathf.PerlinNoise(x * 0.045f + nox, y * 0.045f + noy) * 0.75f
                        + Mathf.PerlinNoise(x * 0.13f + noy, y * 0.13f + nox) * 0.25f;
                if (n > ForestDensity) Set(forest, x, y, true);
            }
        // Göl kıyıları ve patikalar açık kalsın
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
                if (Get(forest, x, y) && NearAny(ice, x, y, 1)) Set(forest, x, y, false);

        // 6) Zemin
        for (int k = 0; k < 3; k++) Clean(path);
        for (int x = MinX; x <= MaxX; x++) for (int y = MinY; y <= MaxY; y++) if (Get(ice, x, y)) Set(path, x, y, false);
        var positions = new List<Vector3Int>(); var tiles = new List<TileBase>();
        for (int x = MinX - 8; x <= MaxX + 8; x++)
            for (int y = MinY - 8; y <= MaxY + 8; y++)
            {
                positions.Add(new Vector3Int(x, y, 0));
                string key;
                if (Get(ice, x, y)) key = IceKey(x, y);
                else if (Get(path, x, y)) key = PathKey(x, y);
                else { float h = Hash(x, y, 1); key = h < 0.9f ? "F_19_0" : (h < 0.93f ? "F_19_1" : h < 0.96f ? "F_19_2" : h < 0.98f ? "F_19_3" : "F_19_4"); }
                tiles.Add(T(key));
            }
        ground.SetTiles(positions.ToArray(), tiles.ToArray());

        // 7) Ağaçlar
        PlaceForest();

        // 8) Bölge süsleri
        DecorateEntrance();
        DecorateBossArena();
        DecorateCrystalValley();
        DecorateDeadWood();
        DecorateClearing(Camp, 10);
        DecorateClearing(FrozenVillage, 11);
        DecorateClearing(IceCave, 8);
        DecorateClearing(Lookout, 8);

        // 9) Açık alanlara serpiştirme: tek ağaçlar, kayalar, kar topakları, buzlu otlar
        Scatter();
    }

    static Vector2 V(Vector2Int c) { return new Vector2(c.x, c.y); }

    // Çöl: geniş kıvrımlı ana yol, bölgeler arası uzun kervan yolları
    static void DesertRoads()
    {
        Vector2[] trail = { V(Entrance), new Vector2(-14, 26), new Vector2(-24, 50), new Vector2(-6, 70), new Vector2(12, 96),
                            new Vector2(26, 118), new Vector2(14, 138), V(BossArena) };
        for (int i = 0; i < trail.Length - 1; i++) Road(trail[i], trail[i + 1], 3.2f, 110 + i);
        Road(new Vector2(-14, 26), V(CrystalValley), 2.2f, 130);
        Road(new Vector2(0, 16), V(Camp), 2.2f, 131);
        Road(new Vector2(-6, 70), V(WestLake) + new Vector2(-14, 0), 2.2f, 132);
        Road(new Vector2(-24, 50), V(DeadWood), 2.2f, 133);
        Road(V(DeadWood), V(EastLake) + new Vector2(10, -8), 2f, 134);
        Road(new Vector2(26, 118), V(FrozenVillage), 2.2f, 135);
        Road(V(FrozenVillage), V(IceCave), 2f, 136);
        Road(new Vector2(14, 138), V(Lookout), 2f, 137);
        Road(V(Camp), V(WestLake) + new Vector2(8, -12), 2f, 138);
        Road(V(CrystalValley), V(DeadWood), 2f, 139);
    }

    // Volkan: dar, zikzak kanyon yolu; yan yollar da dar
    static void VolcanoRoads()
    {
        Vector2[] trail = { V(Entrance), new Vector2(20, 24), new Vector2(-14, 44), new Vector2(24, 60), new Vector2(-18, 80),
                            new Vector2(-2, 98), new Vector2(-6, 116), new Vector2(14, 134), V(BossArena) };
        for (int i = 0; i < trail.Length - 1; i++) Road(trail[i], trail[i + 1], 2.1f, 210 + i);
        Road(new Vector2(20, 24), V(CrystalValley), 1.7f, 230);
        Road(new Vector2(-14, 44), V(Camp), 1.7f, 231);
        Road(new Vector2(-18, 80), V(WestLake) + new Vector2(17, 0), 1.7f, 232);
        Road(new Vector2(24, 60), V(DeadWood), 1.7f, 233);
        Road(new Vector2(-6, 116), V(FrozenVillage), 1.7f, 234);
        Road(V(FrozenVillage), V(IceCave), 1.6f, 235);
        Road(new Vector2(14, 134), V(Lookout), 1.6f, 236);
        Road(V(Camp), V(WestLake) + new Vector2(0, -17), 1.6f, 237);
        Road(V(DeadWood), V(EastLake) + new Vector2(13, -6), 1.6f, 238);
    }

    static void Road(Vector2 a, Vector2 b, float radius, int seed)
    {
        float len = Vector2.Distance(a, b);
        Vector2 dir = (b - a).normalized, side = new Vector2(-dir.y, dir.x);
        float amp = Mathf.Min(6f, len * 0.12f);
        for (float t = 0; t <= len; t += 0.5f)
        {
            float k = t / len;
            float off = Mathf.Sin(k * Mathf.PI * 2f + seed) * amp * Mathf.Sin(k * Mathf.PI);
            Vector2 p = a + dir * t + side * off;
            Disc(p, radius + Mathf.PerlinNoise(t * 0.2f, seed) * 0.8f, clear);
            Disc(p, Mathf.Max(1.1f, radius * 0.5f), path);
        }
    }

    static void Disc(Vector2 c, float r, bool[,] set)
    {
        int r0 = Mathf.CeilToInt(r);
        for (int x = -r0; x <= r0; x++)
            for (int y = -r0; y <= r0; y++)
                if (x * x + y * y <= r * r) Set(set, Mathf.RoundToInt(c.x) + x, Mathf.RoundToInt(c.y) + y, true);
    }

    static void Blob(Vector2 c, float r, float rough, int seed, bool[,] set)
    {
        int r0 = Mathf.CeilToInt(r * (1f + rough));
        for (int x = -r0; x <= r0; x++)
            for (int y = -r0; y <= r0; y++)
            {
                float ang = Mathf.Atan2(y, x);
                float rr = r * (1f + rough * (Mathf.PerlinNoise(Mathf.Cos(ang) * 1.5f + seed, Mathf.Sin(ang) * 1.5f + seed * 0.7f) - 0.5f) * 2f);
                if (x * x + y * y <= rr * rr) Set(set, Mathf.RoundToInt(c.x) + x, Mathf.RoundToInt(c.y) + y, true);
            }
    }

    static bool NearAny(bool[,] a, int x, int y, int d)
    {
        for (int dx = -d; dx <= d; dx++) for (int dy = -d; dy <= d; dy++) if (Get(a, x + dx, y + dy)) return true;
        return false;
    }

    // İnce buz çıkıntılarını temizle, tek boşlukları doldur (kenar karoları düzgün otursun)
    static void CleanIce() { Clean(ice); }

    static void Clean(bool[,] set)
    {
        var ice = set;
        var copy = (bool[,])ice.Clone();
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                bool n = Get(copy, x, y + 1), s = Get(copy, x, y - 1), e = Get(copy, x + 1, y), w = Get(copy, x - 1, y);
                if (Get(copy, x, y))
                {
                    if ((!n && !s) || (!e && !w)) Set(ice, x, y, false);
                }
                else
                {
                    int c = (n ? 1 : 0) + (s ? 1 : 0) + (e ? 1 : 0) + (w ? 1 : 0);
                    if (c >= 3) Set(ice, x, y, true);
                }
            }
        // köşegen tek dokunuşları kaldır
        copy = (bool[,])ice.Clone();
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                if (!Get(copy, x, y)) continue;
                bool n = Get(copy, x, y + 1), s = Get(copy, x, y - 1), e = Get(copy, x + 1, y), w = Get(copy, x - 1, y);
                int c = (n ? 1 : 0) + (s ? 1 : 0) + (e ? 1 : 0) + (w ? 1 : 0);
                if (c <= 1) Set(ice, x, y, false);
            }
    }

    static string PathKey(int x, int y)
    {
        bool n = Get(path, x, y + 1), s = Get(path, x, y - 1), e = Get(path, x + 1, y), w = Get(path, x - 1, y);
        if (n && s && e && w)
        {
            if (!Get(path, x + 1, y + 1)) return "F_16_5";
            if (!Get(path, x - 1, y + 1)) return "F_16_6";
            if (!Get(path, x + 1, y - 1)) return "F_15_5";
            if (!Get(path, x - 1, y - 1)) return "F_15_6";
            return "F_15_1";
        }
        if (!n && !w) return "F_14_0";
        if (!n && !e) return "F_14_2";
        if (!s && !w) return "F_16_0";
        if (!s && !e) return "F_16_2";
        if (!n) return "F_14_1";
        if (!s) return "F_16_1";
        if (!w) return "F_15_0";
        if (!e) return "F_15_2";
        return "F_15_1";
    }

    static string IceKey(int x, int y)
    {
        bool n = Get(ice, x, y + 1), s = Get(ice, x, y - 1), e = Get(ice, x + 1, y), w = Get(ice, x - 1, y);
        if (n && s && e && w)
        {
            if (!Get(ice, x + 1, y + 1)) return "F_23_5";
            if (!Get(ice, x - 1, y + 1)) return "F_23_6";
            if (!Get(ice, x + 1, y - 1)) return "F_22_5";
            if (!Get(ice, x - 1, y - 1)) return "F_22_6";
            return "F_22_1";
        }
        if (!n && !w) return "F_21_0";
        if (!n && !e) return "F_21_2";
        if (!s && !w) return "F_23_0";
        if (!s && !e) return "F_23_2";
        if (!n) return "F_21_1";
        if (!s) return "F_23_1";
        if (!w) return "F_22_0";
        if (!e) return "F_22_2";
        return "F_22_1";
    }

    static void Mark(int x, int y, int w, int h)
    {
        for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) Set(taken, x + i, y + j, true);
    }

    static bool Free(int x, int y, int w, int h)
    {
        for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) if (Get(taken, x + i, y + j)) return false;
        return true;
    }

    static void PlaceForest()
    {
        var bpos = new List<Vector3Int>(); var btiles = new List<TileBase>();
        var blk = Blocker();
        for (int x = MinX - 8; x <= MaxX + 8; x++)
            for (int y = MinY - 8; y <= MaxY + 8; y++)
            {
                bool f = !In(x, y) || Get(forest, x, y);
                if (!f) continue;
                bpos.Add(new Vector3Int(x, y, 0)); btiles.Add(blk);
            }
        blockers.SetTiles(bpos.ToArray(), btiles.ToArray());

        // Ağaç görselleri: kaydırmalı 2'li ızgara, bazen 3'lü grup ve büyük beyaz ağaç
        for (int y = MinY - 6; y <= MaxY + 6; y += 2)
        {
            int shift = ((y / 2) & 1);
            for (int x = MinX - 6 + shift; x <= MaxX + 6; x += 2)
            {
                bool f = !In(x, y) || Get(forest, x, y);
                if (!f || Get(taken, x, y)) continue;
                float h = Hash(x, y, 7);
                bool dead = Vector2.Distance(new Vector2(x, y), V(DeadWood)) < 22f;
                string key;
                if (dead) key = h < 0.55f ? "DeadTree" : (h < 0.8f ? "PineGreenSnow" : "PineSnow");
                else if (h < 0.06f && Free(x - 2, y, 4, 3) && AllForest(x - 2, y, 4, 3)) { key = "PineGroupSnow"; Mark(x - 2, y, 4, 3); }
                else if (h < 0.09f && Free(x - 1, y, 3, 3) && AllForest(x - 1, y, 3, 3)) { key = "WhiteTree"; Mark(x - 1, y, 3, 3); }
                else if (h < 0.12f && Free(x - 2, y, 4, 3) && AllForest(x - 2, y, 4, 3)) { key = "PineGroupGreen"; Mark(x - 2, y, 4, 3); }
                else key = h < 0.62f ? "PineSnow" : (h < 0.9f ? "PineGreenSnow" : "SnowBush");
                var cell = new Vector3Int(x, y, 0);
                decor.SetTile(cell, T(key));
                if (!key.StartsWith("PineGroup") && key != "WhiteTree")
                {
                    float jx = (Hash(x, y, 11) - 0.5f) * 0.7f, jy = (Hash(x, y, 12) - 0.5f) * 0.5f;
                    float fx = Hash(x, y, 13) < 0.5f ? -1f : 1f;
                    decor.SetTileFlags(cell, TileFlags.None);
                    decor.SetTransformMatrix(cell, Matrix4x4.TRS(new Vector3(jx, jy, 0f), Quaternion.identity, new Vector3(fx, 1f, 1f)));
                }
                Set(taken, x, y, true);
            }
        }

        // Orman kenarına yumuşak geçiş: kar çalıları
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                if (!Get(forest, x, y) || Get(taken, x, y)) continue;
                bool edge = !Get(forest, x, y - 1) || !Get(forest, x + 1, y) || !Get(forest, x - 1, y);
                if (edge && Hash(x, y, 9) < 0.35f) { decor.SetTile(new Vector3Int(x, y, 0), T("SnowBush")); Set(taken, x, y, true); }
            }
    }

    static bool AllForest(int x, int y, int w, int h)
    {
        for (int i = 0; i < w; i++) for (int j = 0; j < h; j++) if (In(x + i, y + j) && !Get(forest, x + i, y + j)) return false;
        return true;
    }

    // Engelli süs (kaya, kristal): görsel + çarpışma
    static void Solid(int x, int y, string key)
    {
        if (!In(x, y) || Get(taken, x, y) || Get(ice, x, y)) return;
        decor.SetTile(new Vector3Int(x, y, 0), T(key));
        blockers.SetTile(new Vector3Int(x, y, 0), Blocker());
        Set(taken, x, y, true);
    }

    static void Detail(int x, int y, string key)
    {
        if (!In(x, y) || Get(taken, x, y)) return;
        detail.SetTile(new Vector3Int(x, y, 0), T(key));
    }

    static bool OnTrail(int x, int y)
    {
        return Get(clear, x, y) && !Get(forest, x, y);
    }

    static void DecorateEntrance()
    {
        // Mağara çıkışının iki yanında kaya ve kristaller
        int ex = Entrance.x, ey = Entrance.y;
        Solid(ex - 4, ey, "SnowRock"); Solid(ex + 4, ey, "SnowRock");
        Detail(ex - 3, ey + 2, "IceCrystals"); Detail(ex + 3, ey + 2, "IceCrystals");
        Detail(ex - 5, ey + 3, "Snowball");
        // İlk aletler için başlangıç malzemesi: girişin çevresine çalı çırpı ve çakıl
        int[,] sp = { { -3, 4 }, { 3, 5 }, { -2, 7 }, { 4, 8 }, { -5, 6 }, { 1, 9 }, { -1, 3 }, { 5, 3 }, { -4, 9 }, { 2, 6 } };
        for (int i = 0; i < sp.GetLength(0); i++) Detail(ex + sp[i, 0], ey + sp[i, 1], i % 2 == 0 ? "FrostSprig" : "SmallSnowRock");
        Detail(ex + 6, ey + 6, "SmallSnowRock"); Detail(ex - 6, ey + 5, "FrostSprig");
    }

    static void DecorateBossArena()
    {
        // Arenanın çevresinde kristal ve kaya halkası; güneyde giriş boşluğu
        int r = 13;
        for (int a = 0; a < 360; a += 6)
        {
            float rad = a * Mathf.Deg2Rad;
            int x = BossArena.x + Mathf.RoundToInt(Mathf.Cos(rad) * r);
            int y = BossArena.y + Mathf.RoundToInt(Mathf.Sin(rad) * r);
            if (y < BossArena.y - 8 && Mathf.Abs(x - BossArena.x) <= 4) continue;   // giriş
            Solid(x, y, (a / 6) % 3 == 0 ? "TealRock" : "SnowRock");
            Detail(x + 1, y + 1, "IceCrystals");
        }
        // Ortada buz zemin halkası
        for (int x = -5; x <= 5; x++) for (int y = -5; y <= 5; y++)
            if (x * x + y * y <= 20) Detail(BossArena.x + x, BossArena.y + y, (x + y) % 2 == 0 ? "IceShard" : "TealPebble");
    }

    static void DecorateCrystalValley()
    {
        for (int i = 0; i < 90; i++)
        {
            float ang = Rand() * Mathf.PI * 2f, d = Mathf.Sqrt(Rand()) * 11f;
            int x = CrystalValley.x + Mathf.RoundToInt(Mathf.Cos(ang) * d), y = CrystalValley.y + Mathf.RoundToInt(Mathf.Sin(ang) * d);
            if (Rand() < 0.1f && Free(x - 1, y - 1, 3, 3)) { Solid(x, y, "TealRock"); Mark(x - 1, y - 1, 3, 3); }
            else Detail(x, y, Rand() < 0.6f ? "IceCrystals" : "IceShard");
        }
    }

    static void DecorateDeadWood()
    {
        for (int i = 0; i < 30; i++)
        {
            float ang = Rand() * Mathf.PI * 2f, d = Mathf.Sqrt(Rand()) * 9f;
            int x = DeadWood.x + Mathf.RoundToInt(Mathf.Cos(ang) * d), y = DeadWood.y + Mathf.RoundToInt(Mathf.Sin(ang) * d);
            if (Rand() < 0.3f) Solid(x, y, "DeadTree");
            else Detail(x, y, Rand() < 0.5f ? "FrostSprig" : "SmallSnowRock");
        }
    }

    static void DecorateClearing(Vector2Int c, int r)
    {
        for (int i = 0; i < r * 3; i++)
        {
            float ang = Rand() * Mathf.PI * 2f, d = Mathf.Sqrt(Rand()) * (r - 2);
            int x = c.x + Mathf.RoundToInt(Mathf.Cos(ang) * d), y = c.y + Mathf.RoundToInt(Mathf.Sin(ang) * d);
            float k = Rand();
            if (k < 0.12f) Solid(x, y, "SnowRock");
            else if (k < 0.5f) Detail(x, y, "FrostGrass");
            else if (k < 0.75f) Detail(x, y, "Snowball");
            else Detail(x, y, "FrostSprig");
        }
    }

    static void Scatter()
    {
        for (int x = MinX; x <= MaxX; x++)
            for (int y = MinY; y <= MaxY; y++)
            {
                if (Get(forest, x, y) || Get(taken, x, y)) continue;
                bool onIce = Get(ice, x, y);
                float h = Hash(x, y, 21);
                bool trail = Get(clear, x, y);
                if (onIce) { if (h < 0.015f) Detail(x, y, "IceShard"); continue; }
                if (!trail && h < 0.012f && !NearAny(ice, x, y, 1)) { Solid(x, y, Hash(x, y, 3) < 0.7f ? "PineSnow" : "PineGreenSnow"); continue; }
                if (!trail && h < 0.018f) { Solid(x, y, "SnowRock"); continue; }
                if (h < 0.05f) Detail(x, y, "FrostGrass");
                else if (h < 0.07f) Detail(x, y, "FrostSprig");
                else if (h < 0.08f) Detail(x, y, "Snowball");
                else if (h < 0.096f) Detail(x, y, "SmallSnowRock");
            }
    }

    // ------------------------------------------------------------------ oynanış objeleri

    static Vector3 Cell(Vector2Int c) { return ground.GetCellCenterWorld(new Vector3Int(c.x, c.y, 0)); }

    static void BuildGameplay(Scene world, OpenWorldBuilder.Copies copies)
    {
        // Yuva çıkışı: içeri girdiğin mağara ağzı (geri dönüş)
        var cave = new GameObject("DenExit");
        SceneManager.MoveGameObjectToScene(cave, world);
        cave.transform.position = Cell(Entrance) + new Vector3(0f, -0.4f, 0f);
        var sr = cave.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Generated/BearDen.png");
        sr.sortingOrder = 4;
        sr.color = DenTint;
        var col = cave.AddComponent<BoxCollider2D>();
        col.size = new Vector2(3.2f, 1.5f); col.offset = new Vector2(0f, 0.65f);
        cave.layer = LayerMask.NameToLayer("Trees");

        var exit = new GameObject("ExitToForest");
        SceneManager.MoveGameObjectToScene(exit, world);
        exit.transform.position = cave.transform.position + new Vector3(0f, -0.45f, 0f);
        var box = exit.AddComponent<BoxCollider2D>();
        box.isTrigger = true; box.size = new Vector2(1.4f, 0.6f);
        var se = exit.AddComponent<SceneExit>();
        se.targetScene = "OpenWorld";
        se.targetSpawn = ExitSpawn;
        se.requiresBoss = false;
        se.arriveMessage = ExitMessage;

        var spawn = new GameObject("Spawn_FromForest");
        SceneManager.MoveGameObjectToScene(spawn, world);
        spawn.transform.position = Cell(Entrance + new Vector2Int(0, 4));
        spawn.AddComponent<SpawnPoint>().id = "FromForest";
        copies.player.transform.position = spawn.transform.position;

        CameraBounds.Setup(copies.cmCam, world, new Rect(MinX, MinY, W, H));

        var pfGo = new GameObject("Pathfinder");
        SceneManager.MoveGameObjectToScene(pfGo, world);
        var pf = pfGo.AddComponent<Pathfinder>();
        pf.alignTo = ground;
        pf.blockedMask = 1 << LayerMask.NameToLayer("Trees");
        pf.min = new Vector2Int(MinX - 1, MinY - 1);
        pf.max = new Vector2Int(MaxX + 2, MaxY + 2);

        // Geyik sürüleri: girişe yakın otlaklar ve göl kıyıları
        var deerGo = new GameObject("DeerHerds");
        SceneManager.MoveGameObjectToScene(deerGo, world);
        var herds = deerGo.AddComponent<DeerHerds>();
        herds.herds = new[]
        {
            Herd(new Vector2Int(-18, 22), 7f, 3),
            Herd(new Vector2Int(22, 26), 7f, 3),
            Herd(new Vector2Int(-36, 52), 8f, 4),
            Herd(new Vector2Int(34, 82), 8f, 3),
            Herd(new Vector2Int(-30, 96), 8f, 3),
        };

        // Bölge isimleri: oyuncu yaklaşınca ekranda yazar
        var zones = new GameObject("Zones");
        SceneManager.MoveGameObjectToScene(zones, world);
        Zone(zones, ZoneNames[0], Entrance + new Vector2Int(0, 6), 8f);
        Zone(zones, ZoneNames[1], Camp, 11f);
        Zone(zones, ZoneNames[2], CrystalValley, 12f);
        Zone(zones, ZoneNames[3], WestLake, 18f);
        Zone(zones, ZoneNames[4], DeadWood, 12f);
        Zone(zones, ZoneNames[5], EastLake, 15f);
        Zone(zones, ZoneNames[6], FrozenVillage, 12f);
        Zone(zones, ZoneNames[7], IceCave, 9f);
        Zone(zones, ZoneNames[8], Lookout, 9f);
        Zone(zones, ZoneNames[9], BossArena, 15f);
    }

    static DeerHerds.Herd Herd(Vector2Int c, float r, int size)
    {
        // merkez açık alanda olsun: en yakın açık hücreyi bul
        Vector2Int best = c; float bd = float.MaxValue;
        for (int dx = -12; dx <= 12; dx++)
            for (int dy = -12; dy <= 12; dy++)
            {
                int x = c.x + dx, y = c.y + dy;
                if (Get(forest, x, y) || Get(ice, x, y) || Get(taken, x, y)) continue;
                float d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = new Vector2Int(x, y); }
            }
        return new DeerHerds.Herd { center = Cell(best), radius = r, size = size };
    }

    static void Zone(GameObject parent, string name, Vector2Int c, float r)
    {
        var go = new GameObject("Zone_" + name);
        go.transform.SetParent(parent.transform, false);
        go.transform.position = Cell(c);
        var z = go.AddComponent<ZoneName>();
        z.zoneName = name;
        z.radius = r;
    }

    // ------------------------------------------------------------------ atmosfer

    static void SnowAtmosphere(Scene world)
    {
        var climate = new GameObject("Climate");
        SceneManager.MoveGameObjectToScene(climate, world);
        climate.AddComponent<ColdClimate>();

        foreach (var r in world.GetRootGameObjects())
        {
            var atm = r.GetComponent<Atmosphere>();
            if (atm == null) continue;
            atm.forestNight = 0.2f;
            atm.dayColor = new Color(0.88f, 0.93f, 1f);
            atm.nightColor = new Color(0.55f, 0.65f, 0.95f);
            var ap = r.GetComponentInChildren<AmbientParticles>();
            if (ap != null) { ap.leafSheet = null; ap.snow = true; ap.fireflies = false; }
            var co = r.GetComponentInChildren<CameraOverlay>();
            if (co != null) { co.fog = true; co.fogAlpha = 0.18f; co.fogColor = new Color(0.95f, 0.97f, 1f); }
        }
    }
}
#endif
