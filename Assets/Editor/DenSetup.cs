#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Final 3: açık dünyadaki üç açıklığa ayı yuvası yerleştirir (OpenWorldBuilder çağırır).
public static class DenSetup
{
    const string Gen = "Assets/Sprites/Generated/";

    public static void Place(Scene world)
    {
        if (AssetDatabase.LoadAssetAtPath<Sprite>(Gen + "BearDen.png") == null) DenArt.Generate();

        foreach (var r in world.GetRootGameObjects()) if (r.name == "BearDens") Object.DestroyImmediate(r);
        var root = new GameObject("BearDens");
        SceneManager.MoveGameObjectToScene(root, world);

        Den(world, root.transform, "west", "Batı yuvası", new Vector2(-26.5f, -1.2f));
        Den(world, root.transform, "north", "Kuzey yuvası", new Vector2(0.5f, 17.3f));
        Den(world, root.transform, "east", "Doğu yuvası", new Vector2(26.5f, -1.2f));

        foreach (var r in world.GetRootGameObjects())
            if (r.name == "Systems" && r.GetComponent<DenHUD>() == null) r.AddComponent<DenHUD>();
    }

    static void Den(Scene world, Transform parent, string id, string name, Vector2 pos)
    {
        var go = new GameObject("Den_" + id);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.layer = LayerMask.NameToLayer("Trees");

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Gen + "BearDen.png");
        sr.sortingOrder = 4;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(3.2f, 1.5f);
        col.offset = new Vector2(0f, 0.65f);

        var hp = go.AddComponent<Health>();
        hp.maxHealth = 300f;
        var bar = go.AddComponent<HealthBar>();
        bar.offset = new Vector2(0f, 2.65f);
        bar.width = 2.6f;
        bar.height = 0.16f;
        bar.hideWhenFull = true;

        var den = go.AddComponent<BearDen>();
        den.id = id;
        den.displayName = name;
        den.openSprite = sr.sprite;
        den.closedSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Gen + "BearDen_Closed.png");
        den.eyesSprite = AssetDatabase.LoadAssetAtPath<Sprite>(Gen + "BearDen_Eyes.png");
        den.bearPrefab = AssetDatabase.LoadAssetAtPath<Enemy>("Assets/Prefabs/Enemy.prefab");

        // Batı yuvası: içinde karlı dünya var, kalkanla korunuyor; ağzından girilir
        if (id == "west")
        {
            den.shielded = true;
            var ent = new GameObject("Entrance");
            ent.transform.SetParent(go.transform, false);
            ent.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            var eb = ent.AddComponent<BoxCollider2D>();
            eb.isTrigger = true; eb.size = new Vector2(1.4f, 0.6f);
            var se = ent.AddComponent<SceneExit>();
            se.targetScene = "SnowWorld";
            se.targetSpawn = "FromForest";
            se.requiresBoss = false;
            se.arriveMessage = "Yuvanın içi... Her yer buz tutmuş. Soğukta uzun dayanamazsın!";
            var sp = new GameObject("Spawn_FromDenWest");
            sp.transform.SetParent(parent, false);
            sp.transform.position = pos + new Vector2(0f, -2.4f);
            sp.AddComponent<SpawnPoint>().id = "FromDenWest";
        }

        // Yuvanın üstüne/önüne düşen ağaç ve süsleri temizle
        foreach (var r in world.GetRootGameObjects())
        {
            if (r.name == "Grid")
            {
                var decor = r.transform.Find("Decor");
                if (decor == null) continue;
                var tm = decor.GetComponent<Tilemap>();
                for (int x = -2; x <= 2; x++)
                    for (int y = -1; y <= 2; y++)
                    {
                        var cell = tm.WorldToCell(new Vector3(pos.x + x, pos.y + y, 0f));
                        tm.SetTile(cell, null);
                    }
            }
            if (r.name == "Props")
                for (int i = r.transform.childCount - 1; i >= 0; i--)
                {
                    var t = r.transform.GetChild(i);
                    Vector2 d = (Vector2)t.position - pos;
                    if (Mathf.Abs(d.x) < 2.2f && d.y > -1.2f && d.y < 2.8f) Object.DestroyImmediate(t.gameObject);
                }
        }
    }
}
#endif
