#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Sahnelere atmosferi kurar: gün-gece ışığı, meşaleler, yaprak/ateş böceği parçacıkları, sis/güneş huzmesi, renk ayarı.
// Menü: Tools > Grandfather > Atmosferi Kur (Kale). Açık dünya için OpenWorldBuilder bunu otomatik çağırır.
public static class AtmosphereSetup
{
    const string FX = "Assets/Sprites/Ninja Adventure - Asset Pack/FX/";

    [MenuItem("Tools/Grandfather/Atmosferi Kur (Kale)")]
    public static void SetupCastleMenu()
    {
        var scene = EditorSceneManager.GetActiveScene();
        SetupCastle(scene);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    static GameObject Root(Scene scene, string name)
    {
        foreach (var r in scene.GetRootGameObjects()) if (r.name == name) return r;
        return null;
    }

    static GameObject Fresh(Scene scene, string name)
    {
        var old = Root(scene, name);
        if (old != null) Object.DestroyImmediate(old);
        var go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, scene);
        return go;
    }

    static Texture2D Tex(string path) { return AssetDatabase.LoadAssetAtPath<Texture2D>(FX + path); }

    public static void SetupCastle(Scene scene)
    {
        var atm = Fresh(scene, "Atmosphere");
        var a = atm.AddComponent<Atmosphere>();
        a.mode = Atmosphere.Mode.CastleWaves;

        var parts = new GameObject("AmbientParticles");
        parts.transform.SetParent(atm.transform, false);
        var ap = parts.AddComponent<AmbientParticles>();
        ap.leafSheet = Tex("Particle/Leaf.png");
        ap.leavesPerSecond = 2f;

        var ov = new GameObject("CameraOverlay");
        ov.transform.SetParent(atm.transform, false);
        var co = ov.AddComponent<CameraOverlay>();
        co.rayTexture = Tex("Environment/Raylight.png");

        // Meşaleler: 4 köşe kulesi, kapının iki yanı, ev pencereleri, market
        var grid = Root(scene, "Grid");
        var obs = grid.transform.Find("Obstacles").GetComponent<Tilemap>();
        var torches = new GameObject("Torches").transform;
        torches.SetParent(atm.transform, false);
        Vector3Int[] corners = { new Vector3Int(-10, 7, 0), new Vector3Int(9, 7, 0), new Vector3Int(-10, -8, 0), new Vector3Int(9, -8, 0) };
        foreach (var c in corners) Torch(torches, obs.GetCellCenterWorld(c) + new Vector3(0f, 0.45f, 0f), 4.5f, 1.3f, true);
        Torch(torches, obs.GetCellCenterWorld(new Vector3Int(-2, -8, 0)) + new Vector3(0f, 0.6f, 0f), 3.5f, 1.1f, true);
        Torch(torches, obs.GetCellCenterWorld(new Vector3Int(2, -8, 0)) + new Vector3(0f, 0.6f, 0f), 3.5f, 1.1f, true);
        // Ev pencereleri: sıcak, alevsiz ışık
        Torch(torches, obs.GetCellCenterWorld(new Vector3Int(-1, 3, 0)), 2.2f, 0.9f, false, new Color(1f, 0.78f, 0.45f));
        Torch(torches, obs.GetCellCenterWorld(new Vector3Int(1, 3, 0)), 2.2f, 0.9f, false, new Color(1f, 0.78f, 0.45f));
        var market = Root(scene, "Market");
        if (market != null) Torch(torches, market.transform.position + new Vector3(0f, 0.2f, 0f), 3f, 0.9f, false, new Color(1f, 0.7f, 0.4f));

        SetProfile(scene, "Assets/Settings/GameVolumeProfile.asset", 0.35f, 0.24f, 12f, 8f, new Color(1f, 0.97f, 0.92f));
    }

    public static void SetupWorld(Scene scene)
    {
        var atm = Fresh(scene, "Atmosphere");
        var a = atm.AddComponent<Atmosphere>();
        a.mode = Atmosphere.Mode.ForestDusk;
        a.forestNight = 0.6f;

        var parts = new GameObject("AmbientParticles");
        parts.transform.SetParent(atm.transform, false);
        var ap = parts.AddComponent<AmbientParticles>();
        ap.leafSheet = Tex("Particle/Leaf.png");
        ap.leavesPerSecond = 6f;
        ap.firefliesAtNight = 22f;

        var ov = new GameObject("CameraOverlay");
        ov.transform.SetParent(atm.transform, false);
        var co = ov.AddComponent<CameraOverlay>();
        co.fog = true;
        co.fogAlpha = 0.14f;

        SetProfile(scene, "Assets/Settings/WorldVolumeProfile.asset", 0.45f, 0.34f, 4f, 10f, new Color(0.92f, 0.97f, 1f));
    }

    // Köy evleri için pencere ışıkları (OpenWorldBuilder çağırır)
    public static void WorldLights(Scene scene, Vector3[] windowPositions)
    {
        var atm = Root(scene, "Atmosphere");
        if (atm == null) return;
        var t = new GameObject("Lights").transform;
        t.SetParent(atm.transform, false);
        foreach (var p in windowPositions) Torch(t, p, 2.4f, 1f, false, new Color(1f, 0.75f, 0.4f));
    }

    static void Torch(Transform parent, Vector3 pos, float radius, float intensity, bool flame, Color? color = null)
    {
        var go = new GameObject(flame ? "Torch" : "Window");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        var t = go.AddComponent<TorchLight>();
        t.radius = radius;
        t.intensity = intensity;
        t.showFlame = flame;
        t.flameSheet = Tex("Particle/Fire.png");
        if (color.HasValue) t.color = color.Value;
    }

    static void SetProfile(Scene scene, string path, float bloom, float vignette, float saturation, float contrast, Color filter)
    {
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (prof == null)
        {
            prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, path);
        }
        Bloom b; if (!prof.TryGet(out b)) { b = prof.Add<Bloom>(true); AssetDatabase.AddObjectToAsset(b, prof); }
        b.threshold.Override(0.75f); b.intensity.Override(bloom); b.scatter.Override(0.6f);
        Vignette v; if (!prof.TryGet(out v)) { v = prof.Add<Vignette>(true); AssetDatabase.AddObjectToAsset(v, prof); }
        v.intensity.Override(vignette); v.smoothness.Override(0.45f);
        ColorAdjustments ca; if (!prof.TryGet(out ca)) { ca = prof.Add<ColorAdjustments>(true); AssetDatabase.AddObjectToAsset(ca, prof); }
        ca.saturation.Override(saturation); ca.contrast.Override(contrast); ca.colorFilter.Override(filter);
        EditorUtility.SetDirty(prof);
        AssetDatabase.SaveAssets();

        var volGo = Root(scene, "GlobalVolume");
        if (volGo != null)
        {
            var vol = volGo.GetComponent<Volume>();
            if (vol != null) vol.sharedProfile = prof;
        }
    }
}
#endif
