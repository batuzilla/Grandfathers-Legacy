#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Haritaya Ninja Adventure süs objelerini (çimen öbekleri, çiçek, yaprak, çakıl, dal, kaya, kemik) dağıtır,
// kale avlusunun zeminine renk çeşitliliği ve duvar dibine gölge verir.
// Menü: Tools > Grandfather > Süsleri Dağıt (açık sahneye uygulanır, tekrar çalıştırınca eskisini silip yeniden dağıtır)
public static class PropScatter
{
    const string Nature = "Assets/Sprites/Ninja Adventure - Asset Pack/Backgrounds/Tilesets/TilesetNature.png";
    const string Detail = "Assets/Sprites/Ninja Adventure - Asset Pack/Backgrounds/Tilesets/TilesetFloorDetail.png";

    // Kategori -> sprite adları
    static readonly string[] Grass   = { "F26", "F27", "F28", "F29", "F30", "F31", "F32", "F38" };
    static readonly string[] Flowers = { "F2", "F34", "N16", "F35" };
    static readonly string[] Leaves  = { "F1", "N27", "N21", "N27" };
    static readonly string[] Pebbles = { "N33", "N34", "F18", "F23" };
    static readonly string[] Twigs   = { "F9", "F10", "F11", "F6", "F7" };
    static readonly string[] Rocks   = { "N11", "N14" };
    static readonly string[] Bones   = { "F16", "F17", "F17", "F11" };

    static Dictionary<string, Sprite> sprites;
    static System.Random rng;

    [MenuItem("Tools/Grandfather/Süsleri Dağıt")]
    public static void Run()
    {
        RunIn(EditorSceneManager.GetActiveScene());
    }

    static GameObject FindRoot(UnityEngine.SceneManagement.Scene scene, string name)
    {
        foreach (var r in scene.GetRootGameObjects()) if (r.name == name) return r;
        return null;
    }

    public static void RunIn(UnityEngine.SceneManagement.Scene scene)
    {
        Load();
        rng = new System.Random(scene.name.GetHashCode());

        var old = FindRoot(scene, "Props");
        if (old != null) Object.DestroyImmediate(old);
        var rootGo = new GameObject("Props");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(rootGo, scene);
        var root = rootGo.transform;

        var grid = FindRoot(scene, "Grid");
        var ground = grid.transform.Find("Ground").GetComponent<Tilemap>();
        var decor = grid.transform.Find("Decor").GetComponent<Tilemap>();
        var obsT = grid.transform.Find("Obstacles");
        var obstacles = obsT != null ? obsT.GetComponent<Tilemap>() : null;

        bool isCastle = scene.name == "SampleScene";
        ground.CompressBounds();
        int placed = 0;

        foreach (var c in ground.cellBounds.allPositionsWithin)
        {
            var g = ground.GetTile(c);
            if (g == null || decor.GetTile(c) != null) continue;
            if (obstacles != null && obstacles.GetTile(c) != null) continue;
            int id = TileId(g);
            Vector3 center = ground.GetCellCenterWorld(c);
            double r = rng.NextDouble();

            if (id <= 2)          // çimen
            {
                if (r < 0.14) placed += Put(root, Pick(Grass), center, -6);
                else if (r < 0.17) placed += Put(root, Pick(Leaves), center, -6);
                else if (r < 0.22) placed += Put(root, Pick(Flowers), center, -6);
                else if (r < 0.235) placed += Put(root, Pick(Pebbles), center, -6);
                else if (r < 0.245) placed += Put(root, Pick(Twigs), center, -6);
                else if (r < 0.25) placed += Put(root, Pick(Rocks), center, 1);
            }
            else if (id >= 12 && id <= 42)   // toprak yol / açıklık
            {
                if (r < 0.05) placed += Put(root, Pick(Pebbles), center, -6);
                else if (r < 0.08) placed += Put(root, Pick(Leaves), center, -6);
                else if (!isCastle && r < 0.095 && NearClearing(center)) placed += Put(root, Pick(Bones), center, -6);
            }
            else if (isCastle && id == 109 && r < 0.012)   // avluya rüzgârla gelmiş birkaç yaprak
                placed += Put(root, Pick(Leaves), center, -6);
        }

        if (isCastle) { CourtyardFloor(ground, obstacles); CourtyardProps(decor); }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Süs objeleri yerleştirildi: " + placed);
    }

    static bool NearClearing(Vector3 p)
    {
        Vector2[] dens = { OpenWorldBuilder.WestClearing, OpenWorldBuilder.NorthClearing, OpenWorldBuilder.EastClearing };
        foreach (var d in dens) if (Vector2.Distance(p, d + new Vector2(0.5f, 0.5f)) < 4.5f) return true;
        return false;
    }

    static int TileId(TileBase t)
    {
        int id;
        return t.name.Length >= 9 && int.TryParse(t.name.Substring(5, 4), out id) ? id : -1;
    }

    static string Pick(string[] list) { return list[rng.Next(list.Length)]; }

    static int Put(Transform root, string key, Vector3 cellCenter, int order)
    {
        Sprite sp;
        if (!sprites.TryGetValue(key, out sp)) return 0;
        var go = new GameObject(key);
        go.transform.SetParent(root, false);
        // Hücre içinde rastgele kaydır, piksel ızgarasına oturt
        float ox = Snap((float)(rng.NextDouble() - 0.5) * 0.6f), oy = Snap((float)(rng.NextDouble() - 0.5) * 0.6f);
        go.transform.position = cellCenter + new Vector3(ox, oy, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = order;
        sr.flipX = rng.NextDouble() < 0.5;
        return 1;
    }

    static float Snap(float v) { return Mathf.Round(v * 16f) / 16f; }

    // Zemine hafif ton farkı + duvar dibine gölge (ambient occlusion hissi)
    static void CourtyardFloor(Tilemap ground, Tilemap obstacles)
    {
        foreach (var c in ground.cellBounds.allPositionsWithin)
        {
            var t = ground.GetTile(c);
            if (t == null) continue;
            int id = TileId(t);
            if (id != 109 && id != 126) continue;
            ground.SetTileFlags(c, TileFlags.None);
            float v = 0.985f + (float)rng.NextDouble() * 0.025f;
            if (obstacles != null && NearWall(obstacles, c)) v *= 0.82f;
            ground.SetColor(c, new Color(v, v, v * 1.01f, 1f));
        }
    }

    static bool NearWall(Tilemap obstacles, Vector3Int c)
    {
        // WallBuilder duvarları oyunda objeye çevirir; editörde hâlâ tilemap'te durur
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (obstacles.GetTile(new Vector3Int(c.x + dx, c.y + dy, 0)) != null) return true;
        return false;
    }

    // Avluya köy hayatı: el arabası, arı kovanı, tırmık, çapa, kova, odun
    static void CourtyardProps(Tilemap decor)
    {
        Place(decor, -9, -2, "0057");    // el arabası (sol bahçe yanı)
        Place(decor, -6, -2, "0130");    // çapa
        Place(decor, 8, 1, "0094");      // arı kovanı (sağ bahçe yanı)
        Place(decor, 8, -2, "0116");     // tırmık
        Place(decor, 3, 4, "0107");      // çömlek (ev yanında)
        Place(decor, -4, 4, "0106");     // odun
    }

    static void Place(Tilemap decor, int x, int y, string id)
    {
        var c = new Vector3Int(x, y, 0);
        if (decor.GetTile(c) != null) return;
        var t = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Map/Tiles/tile_" + id + "_solid.asset");
        if (t == null) t = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Map/Tiles/tile_" + id + "_free.asset");
        if (t != null) decor.SetTile(c, t);
    }

    static void Load()
    {
        sprites = new Dictionary<string, Sprite>();
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Nature)) { var s = o as Sprite; if (s) sprites["N" + s.name.Replace("TilesetNature_", "")] = s; }
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Detail)) { var s = o as Sprite; if (s) sprites["F" + s.name.Replace("TilesetFloorDetail_", "")] = s; }
    }
}
#endif
