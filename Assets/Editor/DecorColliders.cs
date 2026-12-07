using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

// Harita törpüleme: Decor karolarının tam kare collider'ları yerine görüntüye göre küçük fizik şekilleri.
//  - Tek ağaçlar: sadece alt yarı (gövde) engel, yanlardan rahat geçilir.
//  - Orman kümesi kenarları / çitler: görünen piksellerin kutusu (1 px içeri).
//  - Ev parçaları: görünen kutu.
// Sonra *_solid karoları Sprite collider kullanır; sahnelerde Decor + Water tilemap'leri CompositeCollider ile birleşir.
public static class DecorColliders
{
    static readonly HashSet<string> SingleTrees = new HashSet<string> { "0003", "0004", "0005", "0015", "0016", "0027", "0028" };
    static readonly HashSet<string> Fences = new HashSet<string> { "0044", "0045", "0046", "0056", "0058", "0068", "0070", "0081", "0083" };
    static readonly HashSet<string> FullCell = new HashSet<string> { "0019" };

    [MenuItem("Tools/Grandfather/Decor Colliders (Harita Törpüle)")]
    public static void Run()
    {
        int sprites = FixSprites();
        int tiles = FixTiles();
        int scenes = 0;
        foreach (var s in new[] { "Assets/Scenes/SampleScene.unity", "Assets/Scenes/OpenWorld.unity", "Assets/Scenes/SnowWorld.unity" })
            if (FixScene(s)) scenes++;
        Debug.Log("[DecorColliders] sprite: " + sprites + "  karo: " + tiles + "  sahne: " + scenes);
    }

    // ---------- 1) Sprite fizik şekilleri ----------
    static int FixSprites()
    {
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        int n = 0;
        var ids = new HashSet<string>();
        foreach (var g in AssetDatabase.FindAssets("t:Tile", new[] { "Assets/Map/Tiles" }))
        {
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(AssetDatabase.GUIDToAssetPath(g));
            if (tile == null || tile.sprite == null || !tile.name.EndsWith("_solid")) continue;
            ids.Add(AssetDatabase.GetAssetPath(tile.sprite));
        }

        foreach (var path in ids)
        {
            string id = System.IO.Path.GetFileNameWithoutExtension(path).Replace("tile_", "");
            var tex = new Texture2D(2, 2);
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(path))) continue;
            int w = tex.width, h = tex.height;
            int minX = w, minY = h, maxX = -1, maxY = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (tex.GetPixel(x, y).a > 0.5f)
                    {
                        if (x < minX) minX = x; if (x > maxX) maxX = x;
                        if (y < minY) minY = y; if (y > maxY) maxY = y;
                    }
            Object.DestroyImmediate(tex);
            if (maxX < 0) continue;

            // piksel kutusu [x0,x1) x [y0,y1)
            float x0 = minX, x1 = maxX + 1, y0 = minY, y1 = maxY + 1;
            if (FullCell.Contains(id)) { x0 = 0; x1 = w; y0 = 0; y1 = h; }
            else if (SingleTrees.Contains(id))
            {
                float cx = (x0 + x1) * 0.5f;
                float half = Mathf.Max(2.5f, (x1 - x0) * 0.5f - 3f);
                x0 = cx - half; x1 = cx + half;
                y1 = y0 + Mathf.Max(4f, (y1 - y0) * 0.45f);
            }
            else if (Fences.Contains(id)) { Inset(ref x0, ref x1, w, 1f, 3f); Inset(ref y0, ref y1, h, 1f, 3f); }
            else if (int.Parse(id) >= 52) { /* ev parçaları: olduğu gibi */ }
            else { Inset(ref x0, ref x1, w, 1f, 4f); Inset(ref y0, ref y1, h, 1f, 4f); }   // orman kenarları

            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            dp.InitSpriteEditorDataProvider();
            var rects = dp.GetSpriteRects();
            if (rects.Length == 0) continue;
            var phys = dp.GetDataProvider<ISpritePhysicsOutlineDataProvider>();
            float hw = w * 0.5f, hh = h * 0.5f;   // sprite merkezine göre piksel
            var outline = new[] {
                new Vector2(x0 - hw, y0 - hh), new Vector2(x0 - hw, y1 - hh),
                new Vector2(x1 - hw, y1 - hh), new Vector2(x1 - hw, y0 - hh) };
            phys.SetOutlines(rects[0].spriteID, new List<Vector2[]> { outline });
            dp.Apply();
            imp.SaveAndReimport();
            n++;
        }
        return n;
    }

    // Karo kenarına değen taraf (komşu karoya devam eden ağaç/çit) içeri çekilmez: çentik kalmasın
    static void Inset(ref float a, ref float b, int size, float by, float minSize)
    {
        bool fa = a > 0f, fb = b < size;
        float shrink = (fa ? by : 0f) + (fb ? by : 0f);
        if (b - a - shrink < minSize) return;
        if (fa) a += by;
        if (fb) b -= by;
    }

    // ---------- 2) Karolar: Grid yerine Sprite şekli ----------
    static int FixTiles()
    {
        int n = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Tile", new[] { "Assets/Map/Tiles" }))
        {
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(AssetDatabase.GUIDToAssetPath(g));
            if (tile == null || !tile.name.EndsWith("_solid") || tile.colliderType == Tile.ColliderType.Sprite) continue;
            tile.colliderType = Tile.ColliderType.Sprite;
            EditorUtility.SetDirty(tile);
            n++;
        }
        AssetDatabase.SaveAssets();
        return n;
    }

    // ---------- 3) Sahneler: collider'ları tek parça yap ----------
    static bool FixScene(string path)
    {
        if (!System.IO.File.Exists(path)) return false;
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        foreach (var tc in Object.FindObjectsByType<TilemapCollider2D>(FindObjectsSortMode.None))
        {
            var go = tc.gameObject;
            var rb = go.GetComponent<Rigidbody2D>();
            if (rb == null) rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            var comp = go.GetComponent<CompositeCollider2D>();
            if (comp == null) comp = go.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            comp.generationType = CompositeCollider2D.GenerationType.Synchronous;
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
            tc.ProcessTilemapChanges();
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return true;
    }
}
