#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// 2. dünya ÇÖL (kuzey yuvası) ve 3. dünya VOLKAN (doğu yuvası).
// Kar dünyasının kurucusunu (SnowWorldBuilder) farklı tohum ve renk değiştirilmiş dokularla çalıştırır:
//   Çöl: kar -> kum, buz göller -> vaha suyu, çamlar -> kuru zeytin; harita yatayda aynalanır (yerleşim farklı olsun)
//   Volkan: kar -> bazalt, buz göller -> lav (BiomeWorlds'te yakar), ağaçlar -> yanmış kömür, kristaller -> ateş kristali
// Menü: Tools > Grandfather > Çöl Dünyasını Oluştur / Volkan Dünyasını Oluştur / Yuvaları Bağla
public static class BiomeWorldBuilder
{
    const string SnowFloor = "Assets/Sprites/Snow/SnowFloor.png";
    const string SnowPadded = "Assets/Sprites/Snow/SnowFloorPadded.png";
    const string SnowNature = "Assets/Sprites/Snow/SnowNature.png";

    [MenuItem("Tools/Grandfather/Çöl Dünyasını Oluştur")]
    public static void BuildDesert()
    {
        MakeTextures("Desert", Theme.Desert);
        SnowWorldBuilder.ApplyLayout(1);
        SnowWorldBuilder.ScenePath = "Assets/Scenes/DesertWorld.unity";
        SnowWorldBuilder.FloorTex = "Assets/Sprites/Desert/DesertFloor.png";
        SnowWorldBuilder.PaddedTex = "Assets/Sprites/Desert/DesertFloorPadded.png";
        SnowWorldBuilder.NatureTex = "Assets/Sprites/Desert/DesertNature.png";
        SnowWorldBuilder.TileDir = "Assets/Map/DesertTiles/";
        SnowWorldBuilder.Seed = 4417;
        SnowWorldBuilder.SnowTheme = false;
        SnowWorldBuilder.ExitSpawn = "FromDenNorth";
        SnowWorldBuilder.ExitMessage = "Yuvadan çıktın. Kuzey yuvası hâlâ kalkanla korunuyor.";
        SnowWorldBuilder.ZoneNames = new[] { "Kum Kapısı", "Kervan Yıkıntısı", "Altın Tepeler", "Büyük Vaha", "Kemik Vadisi", "Serap Gölü", "Kum Gömülü Köy", "Akrep İni", "Rüzgâr Kulesi", "Kum Devinin Çukuru" };
        try { SnowWorldBuilder.Build(); } finally { SnowWorldBuilder.ResetTheme(); }
        PostProcess("Assets/Scenes/DesertWorld.unity", Theme.Desert, false);   // kendi yerleşimi var, aynalama yok
        WireDens();
    }

    [MenuItem("Tools/Grandfather/Volkan Dünyasını Oluştur")]
    public static void BuildVolcano()
    {
        MakeTextures("Volcano", Theme.Volcano);
        SnowWorldBuilder.ApplyLayout(2);
        SnowWorldBuilder.ScenePath = "Assets/Scenes/VolcanoWorld.unity";
        SnowWorldBuilder.FloorTex = "Assets/Sprites/Volcano/VolcanoFloor.png";
        SnowWorldBuilder.PaddedTex = "Assets/Sprites/Volcano/VolcanoFloorPadded.png";
        SnowWorldBuilder.NatureTex = "Assets/Sprites/Volcano/VolcanoNature.png";
        SnowWorldBuilder.TileDir = "Assets/Map/VolcanoTiles/";
        SnowWorldBuilder.Seed = 9133;
        SnowWorldBuilder.SnowTheme = false;
        SnowWorldBuilder.ExitSpawn = "FromDenEast";
        SnowWorldBuilder.ExitMessage = "Yuvadan çıktın. Doğu yuvası hâlâ kalkanla korunuyor.";
        SnowWorldBuilder.ZoneNames = new[] { "Kül Kapısı", "Yanık Karakol", "Ateş Kristalleri", "Lav Gölü", "Kömür Ormanı", "Kızıl Göl", "Gömülü Tapınak", "Magma Mağarası", "Duman Tepesi", "Alev Lordunun Kraterı" };
        try { SnowWorldBuilder.Build(); } finally { SnowWorldBuilder.ResetTheme(); }
        PostProcess("Assets/Scenes/VolcanoWorld.unity", Theme.Volcano, false);
        WireDens();
    }

    // ------------------------------------------------------------------ dokular

    enum Theme { Desert, Volcano }

    static void MakeTextures(string folder, Theme theme)
    {
        string dir = "Assets/Sprites/" + folder;
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Sprites", folder);
        // Paketin gerçek çöl/volkan parçalarından birleştirilir (BiomeArt); sprite bölümleri kar dokusundan kopyalanır
        bool desert = theme == Theme.Desert;
        string floor = dir + "/" + folder + "Floor.png", padded = dir + "/" + folder + "FloorPadded.png", nature = dir + "/" + folder + "Nature.png";
        if (!System.IO.File.Exists(floor)) AssetDatabase.CopyAsset(SnowFloor, floor);
        if (!System.IO.File.Exists(padded)) AssetDatabase.CopyAsset(SnowPadded, padded);
        if (!System.IO.File.Exists(nature)) AssetDatabase.CopyAsset(SnowNature, nature);
        BiomeArt.Floor(floor, desert);
        BiomeArt.Pad(floor, padded);
        BiomeArt.Nature(nature, desert);
        foreach (var f in new[] { floor, padded, nature }) AssetDatabase.ImportAsset(f, ImportAssetOptions.ForceUpdate);
        AssetDatabase.Refresh();
    }

    // cell > 0: zemin dokusu (satır 21-23 = göl karoları); cell 0: doğa dokusu
    static void Recolor(string src, string dst, Theme theme, int cell, int pad)
    {
        if (!System.IO.File.Exists(dst)) AssetDatabase.CopyAsset(src, dst);   // sprite bölümleri (meta) korunur
        var tex = new Texture2D(2, 2);
        tex.LoadImage(System.IO.File.ReadAllBytes(src));
        int h = tex.height;
        var px = tex.GetPixels();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < tex.width; x++)
            {
                int i = y * tex.width + x;
                var c = px[i];
                if (c.a < 0.01f) continue;
                bool lake = false;
                if (cell > 0)
                {
                    int row = (h - 1 - y) / cell;
                    lake = row >= 21 && row <= 23;
                }
                px[i] = Map(c, theme, lake, cell == 0);
            }
        tex.SetPixels(px);
        tex.Apply();
        System.IO.File.WriteAllBytes(dst, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate);
    }

    static Color Ramp(Color dark, Color light, float t) { return Color.Lerp(dark, light, Mathf.Clamp01(t)); }

    static Color Map(Color c, Theme theme, bool lake, bool nature)
    {
        float hh, s, v;
        Color.RGBToHSV(c, out hh, out s, out v);
        float lum = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
        Color o;
        if (theme == Theme.Desert)
        {
            if (lake) o = Ramp(new Color(0.05f, 0.35f, 0.45f), new Color(0.45f, 0.9f, 0.95f), lum);             // vaha suyu
            else if (s < 0.22f || (hh > 0.45f && hh < 0.75f)) o = Ramp(new Color(0.42f, 0.28f, 0.16f), new Color(0.99f, 0.89f, 0.64f), lum * 1.05f);   // kar/gölge -> kum
            else if (hh > 0.18f && hh < 0.45f) o = Ramp(new Color(0.22f, 0.24f, 0.08f), new Color(0.7f, 0.72f, 0.32f), lum * 1.3f);  // çam yeşili -> kuru zeytin
            else o = c;   // gövde kahveleri olduğu gibi
        }
        else
        {
            if (lake) o = Ramp(new Color(0.5f, 0.06f, 0.02f), new Color(1f, 0.55f, 0.12f), lum);           // lav
            else if (nature && hh > 0.4f && hh < 0.6f && s > 0.25f) o = Ramp(new Color(0.5f, 0.12f, 0.02f), new Color(1f, 0.6f, 0.2f), lum * 1.2f); // turkuaz kristal -> ateş kristali
            else if (s < 0.22f || (hh > 0.45f && hh < 0.75f)) o = Ramp(new Color(0.06f, 0.05f, 0.06f), new Color(0.36f, 0.3f, 0.31f), lum);  // kar -> bazalt / kül
            else if (hh > 0.18f && hh < 0.45f) o = Ramp(new Color(0.05f, 0.04f, 0.04f), new Color(0.32f, 0.16f, 0.1f), lum);  // yeşil -> yanmış
            else o = Ramp(new Color(0.08f, 0.05f, 0.04f), new Color(0.35f, 0.2f, 0.15f), lum);   // gövdeler kömürleşmiş
        }
        o.a = c.a;
        return o;
    }

    // ------------------------------------------------------------------ sahne son işlemleri

    static void PostProcess(string path, Theme theme, bool mirror)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        if (mirror) Mirror(scene);

        foreach (var r in scene.GetRootGameObjects())
        {
            var atm = r.GetComponent<Atmosphere>();
            if (atm != null)
            {
                if (theme == Theme.Desert)
                {
                    atm.forestNight = 0.02f;
                    atm.dayColor = new Color(1f, 0.93f, 0.78f);
                    atm.dayIntensity = 1.05f;
                    atm.nightColor = new Color(0.9f, 0.7f, 0.55f);
                }
                else
                {
                    atm.forestNight = 0.55f;
                    atm.dayColor = new Color(1f, 0.75f, 0.6f);
                    atm.nightColor = new Color(0.85f, 0.4f, 0.32f);
                    atm.nightIntensity = 0.5f;
                }
                var ap = r.GetComponentInChildren<AmbientParticles>();
                if (ap != null) { ap.leafSheet = null; ap.snow = false; ap.fireflies = false; }
                var co = r.GetComponentInChildren<CameraOverlay>();
                if (co != null)
                {
                    co.fog = true;
                    co.fogAlpha = theme == Theme.Desert ? 0.08f : 0.16f;
                    co.fogColor = theme == Theme.Desert ? new Color(1f, 0.9f, 0.7f) : new Color(0.35f, 0.3f, 0.3f);
                }
            }
            if (theme == Theme.Volcano && r.name == "DeerHerds") Object.DestroyImmediate(r);
        }

        // Zemin/duvar collider'ları birleşik olsun (harita törpüleme ile aynı)
        foreach (var tc in Object.FindObjectsByType<TilemapCollider2D>(FindObjectsSortMode.None))
        {
            var rb = tc.GetComponent<Rigidbody2D>();
            if (rb == null) rb = tc.gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            var comp = tc.GetComponent<CompositeCollider2D>();
            if (comp == null) comp = tc.gameObject.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            tc.compositeOperation = Collider2D.CompositeOperation.Merge;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // Haritayı yatayda aynala: karolar x -> -1-x, nesneler x -> -x
    static void Mirror(Scene scene)
    {
        foreach (var tm in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
        {
            tm.CompressBounds();
            var b = tm.cellBounds;
            var pos = new List<Vector3Int>();
            var tiles = new List<TileBase>();
            foreach (var p in b.allPositionsWithin)
            {
                var t = tm.GetTile(p);
                if (t == null) continue;
                pos.Add(p); tiles.Add(t);
            }
            tm.ClearAllTiles();
            for (int i = 0; i < pos.Count; i++) tm.SetTile(new Vector3Int(-1 - pos[i].x, pos[i].y, pos[i].z), tiles[i]);
        }
        foreach (var r in scene.GetRootGameObjects())
        {
            if (r.GetComponent<Grid>() != null || r.GetComponent<Camera>() != null) continue;
            if (r.name.Contains("Canvas") || r.name.Contains("EventSystem") || r.name.Contains("Light") || r.name.Contains("Volume")) continue;
            MirrorTree(r.transform);
            // bileşen alanlarında tutulan dünya konumları (ör. geyik sürüsü merkezleri)
            foreach (var mb in r.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || mb is Transform) continue;
                string tn = mb.GetType().Name;
                if (tn != "DeerHerds" && tn != "WorldBearSpawner") continue;
                var so = new SerializedObject(mb);
                var it = so.GetIterator();
                while (it.Next(true))
                    if (it.propertyType == SerializedPropertyType.Vector2 && (it.name == "center" || it.name == "pos" || it.name == "position"))
                        it.vector2Value = new Vector2(-it.vector2Value.x, it.vector2Value.y);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    static void MirrorTree(Transform t)
    {
        // kökler ve dünyaya yerleştirilmiş çocuklar (bölgeler, sürüler) aynalanır
        var p = t.position;
        t.position = new Vector3(-p.x, p.y, p.z);
        var poly = t.GetComponent<PolygonCollider2D>();
        if (poly != null)
            for (int i = 0; i < poly.pathCount; i++)
            {
                var pts = poly.GetPath(i);
                for (int k = 0; k < pts.Length; k++) pts[k].x = -pts[k].x;
                System.Array.Reverse(pts);
                poly.SetPath(i, pts);
            }
        foreach (Transform c in t) if (c.localPosition.x != 0f) c.localPosition = new Vector3(-c.localPosition.x, c.localPosition.y, c.localPosition.z);
    }

    // ------------------------------------------------------------------ açık dünyada yuvalara giriş

    [MenuItem("Tools/Grandfather/Yuvaları Bağla (Çöl, Volkan)")]
    public static void WireDens()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/OpenWorld.unity", OpenSceneMode.Single);
        Wire("north", "DesertWorld", "FromDenNorth", "Kuzey yuvasının içi... Kavurucu bir çöl! Gölgede kalmaya bak.");
        Wire("east", "VolcanoWorld", "FromDenEast", "Doğu yuvasının içi... Toprak yanıyor! Lavlara basma.");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        foreach (var s in new[] { "Assets/Scenes/DesertWorld.unity", "Assets/Scenes/VolcanoWorld.unity" })
            if (System.IO.File.Exists(s)) OpenWorldBuilder.AddToBuildSettings(s);
    }

    static void Wire(string id, string target, string spawnId, string msg)
    {
        var den = GameObject.Find("Den_" + id);
        if (den == null) { Debug.LogWarning("Yuva yok: " + id); return; }
        var bd = den.GetComponent<BearDen>();
        if (bd != null) bd.shielded = true;
        if (den.transform.Find("Entrance") == null)
        {
            var ent = new GameObject("Entrance");
            ent.transform.SetParent(den.transform, false);
            ent.transform.localPosition = new Vector3(0f, -0.35f, 0f);
            var eb = ent.AddComponent<BoxCollider2D>();
            eb.isTrigger = true; eb.size = new Vector2(1.4f, 0.6f);
            ent.AddComponent<SceneExit>();
        }
        var se = den.transform.Find("Entrance").GetComponent<SceneExit>();
        se.targetScene = target;
        se.targetSpawn = "FromForest";
        se.requiresBoss = false;
        se.arriveMessage = msg;
        if (GameObject.Find("Spawn_" + spawnId) == null)
        {
            var sp = new GameObject("Spawn_" + spawnId);
            sp.transform.SetParent(den.transform.parent, false);
            sp.transform.position = (Vector2)den.transform.position + new Vector2(0f, -2.4f);
            sp.AddComponent<SpawnPoint>().id = spawnId;
        }
    }
}
#endif
