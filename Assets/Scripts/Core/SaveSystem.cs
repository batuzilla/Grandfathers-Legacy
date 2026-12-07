using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Diske kayıt: 3 yuva (persistentDataPath/save1..3.json).
// Otomatik kayıt: her gün başında, sahne geçişinde, giriş bitince ve ana menüye dönerken.
// Oyun durumu GameState / Bag / Coin / Progression içinde statik tutulur; burası onları JSON'a çevirir.
public static class SaveSystem
{
    public const int Slots = 3;
    public static int CurrentSlot = -1;     // oynanan oyunun yuvası (-1: kayıt yok, ör. editörde doğrudan sahneden Play)

    static SaveData pending;                // yüklenen kayıt: sahne açılınca oyuncu konumu/canı uygulanacak

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { CurrentSlot = -1; pending = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SaveRunner.Ensure();
    }

    // ---------------- Dosyalar ----------------

    static string FilePath(int slot) { return Path.Combine(Application.persistentDataPath, "save" + (slot + 1) + ".json"); }

    public static bool Exists(int slot) { return slot >= 0 && slot < Slots && File.Exists(FilePath(slot)); }

    public static bool AnyExists { get { return LatestSlot() >= 0; } }

    public static SaveData Peek(int slot)
    {
        if (!Exists(slot)) return null;
        try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath(slot))); }
        catch (Exception e) { Debug.LogWarning("Kayıt okunamadı (yuva " + (slot + 1) + "): " + e.Message); return null; }
    }

    public static int LatestSlot()
    {
        int best = -1; long bestTicks = long.MinValue;
        for (int i = 0; i < Slots; i++)
        {
            var d = Peek(i);
            if (d != null && d.savedTicks > bestTicks) { bestTicks = d.savedTicks; best = i; }
        }
        return best;
    }

    public static void Delete(int slot)
    {
        if (Exists(slot)) File.Delete(FilePath(slot));
    }

    // Yeni oyun bu yuvada başlar (eski kayıt silinir)
    public static void BeginNew(int slot)
    {
        Delete(slot);
        CurrentSlot = slot;
    }

    // ---------------- Kaydet ----------------

    static bool IsGameScene(string scene) { return scene != "MainMenu" && scene != "Splash"; }

    public static bool Save()
    {
        if (CurrentSlot < 0) return false;
        if (GameOverUI.IsOver) return false;   // ölünce / ev yıkılınca kayıt bozulmasın
        string scene = SceneManager.GetActiveScene().name;
        if (!IsGameScene(scene)) return false;

        try
        {
            var d = Capture(scene);
            string path = FilePath(CurrentSlot);
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(d, true));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
            SaveRunner.ShowSaved();
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Kayıt yazılamadı: " + e.Message);
            return false;
        }
    }

    static SaveData Capture(string scene)
    {
        // Kale sahnesindeysek kalenin anlık durumunu GameState'e yaz
        var castle = UnityEngine.Object.FindFirstObjectByType<CastleState>();
        if (castle != null) castle.Save();
        GameState.SavePlayer();

        var d = new SaveData();
        d.savedTicks = DateTime.Now.Ticks;
        d.playSeconds = GameState.PlaySeconds;
        d.scene = scene;
        d.classId = PlayerClass.Current != null ? PlayerClass.Current.id : "";
        d.difficulty = (int)Difficulty.Level;

        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { d.hasPos = true; d.playerPos = p.transform.position; }
        d.playerHealth = GameState.PlayerHealth;

        // Gelişim
        d.level = Progression.Level; d.xp = Progression.Xp; d.skillPoints = Progression.SkillPoints;
        Progression.Export(d.skillIds, d.skillRanks, d.bosses);

        // Altın, çanta, el çantası (hotbar)
        d.gold = Coin.Total;
        foreach (var id in Bag.Items) { d.bagIds.Add(id); d.bagCounts.Add(Bag.Count(id)); }
        var inv = InventoryController.Instance;
        if (GameState.Inventory != null)
        {
            for (int i = 0; i < GameState.Inventory.Length; i++)
            {
                var s = GameState.Inventory[i];
                string key = "";
                if (s != null) key = inv != null && s == inv.bowSprite ? "bow" : inv != null && s == inv.arrowSprite ? "arrow" : s.name;
                d.invKeys.Add(key);
                d.invCounts.Add(GameState.InventoryCounts != null && i < GameState.InventoryCounts.Length ? GameState.InventoryCounts[i] : 0);
            }
        }
        else if (GameState.InventoryKeys != null)
        {
            d.invKeys.AddRange(GameState.InventoryKeys);
            if (GameState.InventoryCounts != null) d.invCounts.AddRange(GameState.InventoryCounts);
        }
        d.invSelected = GameState.InventorySelected;

        // Hikâye
        d.introDone = GameState.IntroDone; d.bossDefeated = GameState.BossDefeated; d.endingDone = GameState.EndingDone;
        d.closedDens.AddRange(GameState.ClosedDens);
        d.clearedWorlds.AddRange(GameState.ClearedWorlds);

        // Kale
        d.castleSaved = GameState.CastleSaved;
        d.awaySeconds = GameState.CastleSaved ? Mathf.Max(0f, Time.time - GameState.LeftCastleAt) : 0f;
        d.waveNumber = GameState.WaveNumber;
        d.houseHealth = GameState.HouseHealth;
        foreach (var kv in GameState.WallHealth) { d.wallX.Add(kv.Key.x); d.wallY.Add(kv.Key.y); d.wallHp.Add(kv.Value); }
        d.archerPosts.AddRange(GameState.ArcherPosts);
        d.guardPosts.AddRange(GameState.GuardPosts);
        d.soldiersUnlocked = SoldierManager.Unlocked;

        foreach (var b in GameState.Placed) d.placed.Add(new PlacedEntry { scene = b.scene, id = b.id, pos = b.pos });
        foreach (var kv in GameState.RemovedTiles)
            foreach (var c in kv.Value) d.removedTiles.Add(new TileEntry { scene = kv.Key, x = c.x, y = c.y, z = c.z });

        d.checkpointScene = GameState.CheckpointScene; d.checkpointPos = GameState.CheckpointPos;
        d.starterKit = GameState.StarterKitGiven;
        d.merchantArrived = GameState.MerchantArrived; d.merchantPos = GameState.MerchantPos;
        d.bridgeRepaired = GameState.BridgeRepaired; d.smithArrived = GameState.SmithArrived;
        d.weaponTier = GameState.WeaponTier;

        // Gün / Kanlı Ay. Kanlı Ay sürerken kaydedilirse yüklemede gece baştan başlasın (boss atlanmasın)
        d.day = GameState.Day;
        d.armor = GameState.Armor;
        d.dayTime = DayNight.BloodMoonActive ? 0.74f : GameState.DayTime;
        d.bloodMoons = GameState.BloodMoons;
        d.houseLevel = GameState.HouseLevel;

        d.journal.AddRange(GameState.JournalPages);
        d.quests.AddRange(GameState.QuestsDone);
        d.villagers.AddRange(GameState.Villagers);
        d.tips.AddRange(GameState.TipsShown);
        foreach (var kv in GameState.FarmPlantedAt) { d.farmPlots.Add(kv.Key); d.farmAges.Add(Mathf.Max(0f, Time.time - kv.Value)); }
        d.harvests = GameState.Harvests;
        return d;
    }

    // ---------------- Yükle ----------------

    public static bool Load(int slot)
    {
        var d = Peek(slot);
        if (d == null || string.IsNullOrEmpty(d.scene)) return false;
        CurrentSlot = slot;
        Apply(d);
        Time.timeScale = 1f;
        SceneManager.LoadScene(d.scene);
        return true;
    }

    static void Apply(SaveData d)
    {
        GameState.NewGame();
        if (!string.IsNullOrEmpty(d.classId)) PlayerClass.Select(d.classId);
        Difficulty.Level = (DifficultyLevel)Mathf.Clamp(d.difficulty, 0, 2);
        GameState.PlaySeconds = d.playSeconds;

        Progression.Import(d.level, d.xp, d.skillPoints, d.skillIds, d.skillRanks, d.bosses);
        Coin.Add(d.gold);
        for (int i = 0; i < d.bagIds.Count && i < d.bagCounts.Count; i++) Bag.Add(d.bagIds[i], d.bagCounts[i]);

        GameState.Inventory = null;
        GameState.InventoryKeys = d.invKeys.Count > 0 ? d.invKeys.ToArray() : null;
        GameState.InventoryCounts = d.invCounts.Count > 0 ? d.invCounts.ToArray() : null;
        GameState.InventorySelected = d.invSelected;

        GameState.IntroDone = d.introDone; GameState.BossDefeated = d.bossDefeated; GameState.EndingDone = d.endingDone;
        foreach (var s in d.closedDens) GameState.ClosedDens.Add(s);
        foreach (var s in d.clearedWorlds) GameState.ClearedWorlds.Add(s);

        GameState.CastleSaved = d.castleSaved;
        GameState.LeftCastleAt = Time.time - d.awaySeconds;
        GameState.WaveNumber = d.waveNumber;
        GameState.HouseHealth = d.houseHealth;
        for (int i = 0; i < d.wallHp.Count && i < d.wallX.Count && i < d.wallY.Count; i++)
            GameState.WallHealth[new Vector2Int(d.wallX[i], d.wallY[i])] = d.wallHp[i];
        GameState.ArcherPosts.AddRange(d.archerPosts);
        GameState.GuardPosts.AddRange(d.guardPosts);
        SoldierManager.SetUnlocked(d.soldiersUnlocked);

        foreach (var b in d.placed) GameState.Placed.Add(new GameState.PlacedBuild { scene = b.scene, id = b.id, pos = b.pos });
        foreach (var t in d.removedTiles)
        {
            HashSet<Vector3Int> set;
            if (!GameState.RemovedTiles.TryGetValue(t.scene, out set)) { set = new HashSet<Vector3Int>(); GameState.RemovedTiles[t.scene] = set; }
            set.Add(new Vector3Int(t.x, t.y, t.z));
        }

        GameState.CheckpointScene = d.checkpointScene ?? ""; GameState.CheckpointPos = d.checkpointPos;
        GameState.StarterKitGiven = d.starterKit;
        GameState.MerchantArrived = d.merchantArrived; GameState.MerchantPos = d.merchantPos;
        GameState.BridgeRepaired = d.bridgeRepaired; GameState.SmithArrived = d.smithArrived;
        GameState.WeaponTier = d.weaponTier;
        GameState.Armor = d.armor ?? ""; GameState.Day = Mathf.Max(1, d.day); GameState.DayTime = d.dayTime; GameState.BloodMoons = d.bloodMoons;
        GameState.HouseLevel = Mathf.Max(1, d.houseLevel);
        foreach (var i in d.journal) GameState.JournalPages.Add(i);
        foreach (var s in d.quests) GameState.QuestsDone.Add(s);
        foreach (var s in d.villagers) GameState.Villagers.Add(s);
        foreach (var s in d.tips) GameState.TipsShown.Add(s);
        for (int i = 0; i < d.farmPlots.Count && i < d.farmAges.Count; i++) GameState.FarmPlantedAt[d.farmPlots[i]] = Time.time - d.farmAges[i];
        GameState.Harvests = d.harvests;

        GameState.PlayerHealth = d.playerHealth;
        GameState.SpawnId = "";
        pending = d;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (pending == null || s.name != pending.scene) return;
        var d = pending;
        pending = null;
        SaveRunner.Ensure().StartCoroutine(PlacePlayer(d));
    }

    // Oyuncuyu kaydedildiği yere koy ve canını geri ver (sınıf/yetenekler Start'ta canı ayarladıktan sonra)
    static IEnumerator PlacePlayer(SaveData d)
    {
        yield return null;
        yield return null;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) yield break;
        if (d.hasPos && d.introDone)
        {
            p.transform.position = new Vector3(d.playerPos.x, d.playerPos.y, p.transform.position.z);
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = d.playerPos; rb.linearVelocity = Vector2.zero; }
        }
        var h = p.GetComponent<Health>();
        if (h != null && d.playerHealth > 0f) h.Revive(Mathf.Min(d.playerHealth, h.maxHealth));
        Notice.Show("Kayıt yüklendi  ·  Gün " + d.day, 3f);
    }

    // ---------------- Menü için özet ----------------

    public static string SceneLabel(string scene)
    {
        switch (scene)
        {
            case "SampleScene": return "Kale";
            case "OpenWorld": return "Orman";
            case "SnowWorld": return "Kar Diyarı";
            case "DesertWorld": return "Çöl";
            case "VolcanoWorld": return "Volkan";
            default: return scene;
        }
    }

    public static string Summary(SaveData d)
    {
        if (d == null) return "<color=#999999>Boş yuva</color>";
        string hero = d.classId, title = "";
        foreach (var c in PlayerClass.All) if (c.id == d.classId) { hero = c.heroName; title = c.title; }
        int mins = Mathf.FloorToInt(d.playSeconds / 60f);
        string time = mins >= 60 ? (mins / 60) + " sa " + (mins % 60).ToString("00") + " dk" : mins + " dk";
        var when = new DateTime(d.savedTicks);
        return "<color=#ffd25a>" + hero + "</color>  ·  " + title + "  ·  Seviye " + d.level + "\n" +
               "<color=#cccccc>Gün " + d.day + "  ·  " + Difficulty.Name((DifficultyLevel)Mathf.Clamp(d.difficulty, 0, 2)) +
               "  ·  " + SceneLabel(d.scene) + "  ·  " + time + "  ·  " + when.ToString("dd.MM.yyyy HH:mm") + "</color>";
    }
}

[Serializable]
public class SaveData
{
    public int version = 1;
    public long savedTicks;
    public float playSeconds;
    public string scene;
    public bool hasPos;
    public Vector2 playerPos;
    public float playerHealth = -1f;
    public string classId;
    public int difficulty = 1;

    public int level = 1, xp, skillPoints;
    public List<string> skillIds = new List<string>();
    public List<int> skillRanks = new List<int>();
    public List<string> bosses = new List<string>();

    public int gold;
    public List<string> bagIds = new List<string>();
    public List<int> bagCounts = new List<int>();
    public List<string> invKeys = new List<string>();
    public List<int> invCounts = new List<int>();
    public int invSelected;

    public bool introDone, bossDefeated, endingDone;
    public List<string> closedDens = new List<string>();
    public List<string> clearedWorlds = new List<string>();

    public bool castleSaved;
    public float awaySeconds;
    public int waveNumber;
    public float houseHealth;
    public List<int> wallX = new List<int>(), wallY = new List<int>();
    public List<float> wallHp = new List<float>();
    public List<int> archerPosts = new List<int>(), guardPosts = new List<int>();
    public bool soldiersUnlocked;
    public List<PlacedEntry> placed = new List<PlacedEntry>();
    public List<TileEntry> removedTiles = new List<TileEntry>();

    public string checkpointScene;
    public Vector2 checkpointPos;
    public bool starterKit, merchantArrived, bridgeRepaired, smithArrived;
    public Vector2 merchantPos;
    public int weaponTier;
    public int day = 1;
    public float dayTime = 0f;
    public string armor = "";
    public int bloodMoons;
    public int houseLevel = 1;
    public List<int> journal = new List<int>();
    public List<string> quests = new List<string>();
    public List<string> villagers = new List<string>();
    public List<string> tips = new List<string>();
    public List<int> farmPlots = new List<int>();
    public List<float> farmAges = new List<float>();
    public int harvests;
}

[Serializable] public class PlacedEntry { public string scene, id; public Vector2 pos; }
[Serializable] public class TileEntry { public string scene; public int x, y, z; }

// Sahneler arası yaşayan yardımcı: oynama süresini sayar, "Kaydedildi" yazısını gösterir, coroutine çalıştırır.
public class SaveRunner : MonoBehaviour
{
    static SaveRunner inst;
    Text label;
    float showUntil;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { inst = null; }

    public static SaveRunner Ensure()
    {
        if (inst != null) return inst;
        var go = new GameObject("SaveRunner");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<SaveRunner>();
        inst.Build();
        return inst;
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var go = new GameObject("Saved");
        go.transform.SetParent(transform, false);
        label = go.AddComponent<Text>();
        label.font = UIBuild.ReadableFont;
        label.fontSize = 26;
        label.alignment = TextAnchor.LowerRight;
        label.raycastTarget = false;
        label.text = "Oyun kaydedildi";
        go.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        var rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-28f, 290f);   // mini haritanın üstünde
        rt.sizeDelta = new Vector2(500f, 40f);
        label.color = new Color(1f, 0.9f, 0.6f, 0f);
    }

    public static void ShowSaved() { Ensure().showUntil = Time.unscaledTime + 2f; }

    void Update()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (scene != "MainMenu" && scene != "Splash" && Time.timeScale > 0f) GameState.PlaySeconds += Time.unscaledDeltaTime;

        if (label == null) return;
        float left = showUntil - Time.unscaledTime;
        float a = left > 0f ? Mathf.Clamp01(left / 0.5f) : 0f;
        a *= 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
        label.color = new Color(1f, 0.9f, 0.6f, a);
    }
}
