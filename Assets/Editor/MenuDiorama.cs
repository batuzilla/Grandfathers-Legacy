#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Ana menünün arkasına canlı bir kale dioraması kurar: kale sahnesinin görsel kısmı kopyalanır
// (oyun mantığı çıkarılır), kamera üzerinde yavaşça gezinir, gece-gündüz döner, karakterler dolaşır.
// Menü: Tools > Grandfather > Ana Menü Dioramasını Kur
public static class MenuDiorama
{
    const string Menu = "Assets/Scenes/MainMenu.unity";
    const string Castle = "Assets/Scenes/SampleScene.unity";
    const string Chars = "Assets/Sprites/Ninja Adventure - Asset Pack/Actor/Character/";

    static readonly HashSet<string> Keep = new HashSet<string> {
        "Transform", "Grid", "Tilemap", "TilemapRenderer", "SpriteRenderer", "SheetAnimator",
        "DirectionalSheetAnimator", "ButterflyFlutter", "WanderAnimal", "SmokeEmitter",
        "Light2D", "Volume", "TorchLight", "Atmosphere", "AmbientParticles", "CameraOverlay",
        "ParticleSystem", "ParticleSystemRenderer"
    };

    [MenuItem("Tools/Grandfather/Ana Menü Dioramasını Kur")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var menu = EditorSceneManager.OpenScene(Menu, OpenSceneMode.Single);
        var castle = EditorSceneManager.OpenScene(Castle, OpenSceneMode.Additive);

        foreach (var r in menu.GetRootGameObjects())
            if (r.name == "MenuDiorama" || r.name == "Main Camera" || r.name == "Global Light 2D" || r.name == "GlobalVolume")
                Object.DestroyImmediate(r);

        var root = new GameObject("MenuDiorama");
        SceneManager.MoveGameObjectToScene(root, menu);

        foreach (var name in new[] { "Grid", "Props", "WorldLife", "Market", "Atmosphere" })
        {
            var src = Find(castle, name);
            if (src == null) continue;
            var copy = Object.Instantiate(src, root.transform);
            copy.name = name;
            Strip(copy);
        }

        foreach (var name in new[] { "Main Camera", "Global Light 2D", "GlobalVolume" })
        {
            var src = Find(castle, name);
            if (src == null) continue;
            var copy = Object.Instantiate(src);
            copy.name = name;
            SceneManager.MoveGameObjectToScene(copy, menu);
            if (name == "Main Camera")
            {
                foreach (var c in copy.GetComponents<MonoBehaviour>())
                    if (c.GetType().Name == "CinemachineBrain") Object.DestroyImmediate(c);
                copy.AddComponent<MenuCamera>();
                copy.tag = "MainCamera";
            }
        }

        EditorSceneManager.CloseScene(castle, true);

        // Menüde gece-gündüz kendiliğinden döner
        var atm = root.GetComponentInChildren<Atmosphere>();
        if (atm != null) { atm.mode = Atmosphere.Mode.Cycle; atm.cycleSeconds = 50f; atm.blendTime = 0.5f; }

        // Dolaşan karakterler
        var people = new GameObject("People").transform;
        people.SetParent(root.transform, false);
        Walker(people, "Dede", "Master", 0.9f, new Vector2(-0.5f, 2.2f), new Vector2(-0.5f, -0.5f), new Vector2(-3f, -0.8f), new Vector2(-3.2f, 1.2f));
        Walker(people, "Okcu", "CamouflageGreen", 1.2f, new Vector2(-8.5f, 6.9f), new Vector2(-2f, 6.9f), new Vector2(6.5f, 6.9f));
        Walker(people, "Muhafiz", "SamuraiBlue", 1.1f, new Vector2(-3f, -5.6f), new Vector2(-0.5f, -5.4f), new Vector2(2f, -5.6f));
        Walker(people, "Sovalye", "Knight", 1.5f, new Vector2(4f, 0f), new Vector2(0.5f, -2.2f), new Vector2(-2.6f, -2.8f));
        Walker(people, "Koylu", "Villager", 0.8f, new Vector2(5.2f, -1.2f), new Vector2(5.2f, 3.6f), new Vector2(3.4f, 3.8f));
        Walker(people, "Okcu2", "CamouflageGreen", 1.2f, new Vector2(7.4f, 6f), new Vector2(7.4f, -5f));

        EditorSceneManager.MarkSceneDirty(menu);
        EditorSceneManager.SaveScene(menu);
        Debug.Log("Ana menü dioraması kuruldu.");
    }

    static GameObject Find(Scene s, string name)
    {
        foreach (var r in s.GetRootGameObjects()) if (r.name == name) return r;
        return null;
    }

    static void Strip(GameObject go)
    {
        // Önce oyun mantığı (MonoBehaviour), sonra fizik bileşenleri; görsel olanlar kalır
        for (int pass = 0; pass < 3; pass++)
            foreach (var c in go.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                string n = c.GetType().Name;
                if (Keep.Contains(n)) continue;
                if (pass == 0 && !(c is MonoBehaviour)) continue;
                Object.DestroyImmediate(c);
            }
    }

    static void Walker(Transform parent, string name, string character, float speed, params Vector2[] pts)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = pts[0];
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 3;
        var w = go.AddComponent<MenuWalker>();
        w.sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(Chars + character + "/SpriteSheet.png");
        w.points = pts;
        w.speed = speed;
    }
}
#endif
