using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// ===================================================================================
// Tuş atama: oyunun etkileşim tuşları buradan okunur (PlayerPrefs'te saklanır).
// ===================================================================================
public static class Keybinds
{
    public static readonly string[] Actions = { "Interact", "Inventory", "Build", "Skills", "Map", "Journal", "Heal", "Tonic", "Bomb", "Trap" };
    static readonly KeyCode[] Defaults = { KeyCode.E, KeyCode.I, KeyCode.B, KeyCode.K, KeyCode.M, KeyCode.J, KeyCode.H, KeyCode.Y, KeyCode.Z, KeyCode.T };
    static readonly Dictionary<string, KeyCode> cache = new Dictionary<string, KeyCode>();

    public static string NameTr(string action)
    {
        switch (action)
        {
            case "Interact": return "Etkileşim / topla"; case "Inventory": return "Çanta"; case "Build": return "İnşa";
            case "Skills": return "Yetenek ağacı"; case "Map": return "Harita"; case "Journal": return "Günlük";
            case "Heal": return "İksir / yemek"; case "Tonic": return "Güç tonu"; case "Bomb": return "Bomba"; case "Trap": return "Kapan";
        }
        return action;
    }

    public static KeyCode Default(string action) { int i = Array.IndexOf(Actions, action); return i >= 0 ? Defaults[i] : KeyCode.None; }

    public static KeyCode Get(string action)
    {
        KeyCode k;
        if (cache.TryGetValue(action, out k)) return k;
        k = (KeyCode)PlayerPrefs.GetInt("key_" + action, (int)Default(action));
        cache[action] = k;
        return k;
    }

    public static void Set(string action, KeyCode key)
    {
        cache[action] = key;
        PlayerPrefs.SetInt("key_" + action, (int)key);
        PlayerPrefs.Save();
    }

    public static void ResetAll() { foreach (var a in Actions) Set(a, Default(a)); }

    public static KeyCode Interact => Get("Interact");
    public static KeyCode Inventory => Get("Inventory");
    public static KeyCode Build => Get("Build");
    public static KeyCode Skills => Get("Skills");
    public static KeyCode Map => Get("Map");
    public static KeyCode Journal => Get("Journal");
    public static KeyCode Heal => Get("Heal");
    public static KeyCode Tonic => Get("Tonic");
    public static KeyCode Bomb => Get("Bomb");
    public static KeyCode Trap => Get("Trap");

    public static string Label(KeyCode k)
    {
        string s = k.ToString();
        if (s.StartsWith("Alpha")) s = s.Substring(5);
        return s.ToUpperInvariant();
    }
}

// ===================================================================================
// Dil: Türkçe (asıl) / İngilizce. Ekrandaki metinler en.txt sözlüğünden çevrilir.
// Sözlük: Assets/Resources/Lang/en.txt  — her satır: Türkçe<TAB>English
//         "~" ile başlayan satır kalıptır: ~regex<TAB>replacement  (ör. ~^Gün (\d+)$<TAB>Day $1)
// Çevrilmeyen metinler İngilizce açıkken persistentDataPath/loc_missing.txt'ye yazılır (sözlüğü tamamlamak için).
// ===================================================================================
public static class Loc
{
    public static event Action Changed;
    static Dictionary<string, string> en;
    static List<KeyValuePair<Regex, string>> patterns;
    static List<KeyValuePair<string, string>> words;
    static List<KeyValuePair<string, string>> frags;   // '*' satırları: kodda birleştirilen metin parçaları (her satırda, uzundan kısaya)   // '=' satırları: kısa satırlarda kelime değiştirme (uzundan kısaya)
    static readonly HashSet<string> missing = new HashSet<string>();

    public static bool English
    {
        get { return PlayerPrefs.GetString("lang", "tr") == "en"; }
        set { PlayerPrefs.SetString("lang", value ? "en" : "tr"); PlayerPrefs.Save(); Changed?.Invoke(); }
    }

    static void Load()
    {
        en = new Dictionary<string, string>();
        patterns = new List<KeyValuePair<Regex, string>>();
        words = new List<KeyValuePair<string, string>>();
        frags = new List<KeyValuePair<string, string>>();
        var ta = Resources.Load<TextAsset>("Lang/en");
        if (ta == null) return;
        foreach (var raw in ta.text.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            if (line.Length == 0 || line.StartsWith("//")) continue;
            int tab = line.IndexOf('\t');
            if (tab <= 0) continue;
            string k = line.Substring(0, tab), v = line.Substring(tab + 1).Replace("\\n", "\n");
            if (k.StartsWith("*")) { frags.Add(new KeyValuePair<string, string>(k.Substring(1), v)); continue; }
            if (k.StartsWith("=")) { words.Add(new KeyValuePair<string, string>(k.Substring(1), v)); continue; }
            if (k.StartsWith("~")) patterns.Add(new KeyValuePair<Regex, string>(new Regex(k.Substring(1)), v));
            else en[k.Replace("\\n", "\n")] = v;
        }
        words.Sort((x, y) => y.Key.Length.CompareTo(x.Key.Length));
        frags.Sort((x, y) => y.Key.Length.CompareTo(x.Key.Length));
    }

    // Metni seçili dile çevirir (Türkçe seçiliyse aynen döner). Zengin metin etiketleri korunur.
    public static string T(string s)
    {
        if (!English || string.IsNullOrEmpty(s)) return s;
        if (en == null) Load();
        string r;
        if (en.TryGetValue(s, out r)) return r;
        if (s.IndexOf('\n') >= 0)
        {
            var lines = s.Split('\n');
            bool any = false;
            for (int i = 0; i < lines.Length; i++) { var t = Line(lines[i]); if (t != lines[i]) any = true; lines[i] = t; }
            if (any) return string.Join("\n", lines);
        }
        var one = Line(s);
        if (one == s) Missing(s);
        return one;
    }

    static string Line(string s)
    {
        string r;
        if (en.TryGetValue(s, out r)) return r;
        string trimmed = s.Trim();
        if (trimmed.Length > 0 && en.TryGetValue(trimmed, out r)) return s.Replace(trimmed, r);
        string w = s;
        bool pat = false;
        foreach (var p in patterns) if (p.Key.IsMatch(s)) { w = p.Key.Replace(s, p.Value); pat = true; break; }
        // desenin içine giren isimler ("Taş Kule" gibi) tam eşleşmeyle çevrilir
        if (pat)
        {
            foreach (var kv in en) if (kv.Key.Length > 3 && w.Contains(kv.Key)) w = w.Replace(kv.Key, kv.Value);
            return w;
        }
        // kısa satırlar (maliyet, +2 Odun gibi) için kelime değiştirme; uzun cümleler karışık dile dönmesin
        foreach (var kv in frags) if (w.Contains(kv.Key)) w = w.Replace(kv.Key, kv.Value);
        if (w != s) foreach (var kv in en) if (kv.Key.Length > 3 && w.Contains(kv.Key)) w = w.Replace(kv.Key, kv.Value);
        if (Regex.Replace(s, "<[^>]+>", "").Length <= 48 || s.Contains("<color="))
            foreach (var kv in words) w = w.Replace(kv.Key, kv.Value);
        return w;
    }

    static void Missing(string s)
    {
        if (s.Length < 2 || !Regex.IsMatch(s, "[a-zA-ZçğıöşüÇĞİÖŞÜ]{2,}") || !missing.Add(s)) return;
        try { System.IO.File.AppendAllText(System.IO.Path.Combine(Application.persistentDataPath, "loc_missing.txt"), s.Replace("\n", "\\n") + "\n"); } catch { }
    }
}

// Ekrandaki UI metinlerini dile ve tuş atamalarına göre düzelten tarayıcı (sahneler arası yaşar)
public class TextLocalizer : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("TextLocalizer");
        DontDestroyOnLoad(go);
        go.AddComponent<TextLocalizer>();
    }

    readonly Dictionary<Text, string> shown = new Dictionary<Text, string>();
    float next;

    void OnEnable() { Loc.Changed += Flush; }
    void OnDisable() { Loc.Changed -= Flush; }
    void Flush() { shown.Clear(); next = 0f; texts.Clear(); }

    readonly List<Text> texts = new List<Text>();
    bool en, keysChanged;

    // Metin listesi saniyede bir yenilenir; çeviri her karede (kaynak her kare yazsa bile titremesin)
    void LateUpdate()
    {
        if (Time.unscaledTime >= next)
        {
            next = Time.unscaledTime + 1f;
            en = Loc.English;
            keysChanged = false;
            foreach (var a in Keybinds.Actions) if (Keybinds.Get(a) != Keybinds.Default(a)) { keysChanged = true; break; }
            texts.Clear();
            if (en || keysChanged) texts.AddRange(FindObjectsByType<Text>(FindObjectsSortMode.None));
        }
        if (!en && !keysChanged) return;

        foreach (var t in texts)
        {
            if (t == null) continue;
            string cur = t.text;
            string last;
            if (shown.TryGetValue(t, out last) && last == cur) continue;   // zaten işlendi
            string outp = en ? Loc.T(cur) : cur;
            if (keysChanged) outp = ApplyKeys(outp);
            if (outp != cur) t.text = outp;
            shown[t] = outp;
        }
        if (shown.Count > 4000) shown.Clear();
    }

    static string ApplyKeys(string s)
    {
        if (s.IndexOf('[') < 0) return s;
        foreach (var a in Keybinds.Actions)
        {
            var k = Keybinds.Get(a);
            var d = Keybinds.Default(a);
            if (k != d) s = s.Replace("[" + Keybinds.Label(d) + "]", "[" + Keybinds.Label(k) + "]");
        }
        return s;
    }
}

// ===================================================================================
// Başarımlar: oyun durumundan kendiliğinden açılır, PlayerPrefs'te saklanır.
// Steam: Steamworks.NET eklenip STEAMWORKS_NET tanımlanınca SteamUserStats'a da yazılır (ID'ler Steamworks panelindekilerle aynı olmalı).
// ===================================================================================
public static class Achievements
{
    public class Def { public string id, tr, en, descTr, descEn; public Func<bool> done; }

    public static readonly Def[] All =
    {
        new Def { id = "ACH_FIRST_WAVE",  tr = "İlk Kan",          en = "First Blood",       descTr = "İlk ayı dalgasını atlat.",            descEn = "Survive the first bear wave.",       done = () => GameState.WaveNumber >= 1 },
        new Def { id = "ACH_DEAD_EYE",    tr = "Tek Göz Kapandı",  en = "One Eye Closed",    descTr = "Dead Eye'ı yen.",                      descEn = "Defeat Dead Eye.",                   done = () => GameState.BossDefeated },
        new Def { id = "ACH_BLOOD_MOON",  tr = "Kızıl Gece",       en = "Crimson Night",     descTr = "Bir Kanlı Ay'ı atlat.",                descEn = "Survive a Blood Moon.",              done = () => GameState.BloodMoons >= 1 },
        new Def { id = "ACH_BLOOD_MOON3", tr = "Ay Avcısı",        en = "Moon Hunter",       descTr = "Üç Kanlı Ay'ı atlat.",                 descEn = "Survive three Blood Moons.",         done = () => GameState.BloodMoons >= 3 },
        new Def { id = "ACH_HOUSE3",      tr = "Dedemin Kalesi",   en = "Grandfather's Keep",descTr = "Evi 3. seviyeye çıkar.",               descEn = "Upgrade the house to level 3.",      done = () => GameState.HouseLevel >= 3 },
        new Def { id = "ACH_WEAPON3",     tr = "Ustanın Eseri",    en = "Masterwork",        descTr = "Silahını en üst seviyeye geliştir.",   descEn = "Upgrade your weapon to max.",        done = () => GameState.WeaponTier >= 2 },
        new Def { id = "ACH_JOURNAL",     tr = "Dedenin Sırları",  en = "Grandfather's Secrets", descTr = "Günlüğün tüm sayfalarını bul.",  descEn = "Find every journal page.",           done = () => GameState.JournalPages.Count >= 6 },
        new Def { id = "ACH_VILLAGE",     tr = "Köy Kuruldu",      en = "A Village Rises",   descTr = "Üç köylüyü köye getir.",               descEn = "Bring three villagers to town.",     done = () => GameState.Villagers.Count >= 3 },
        new Def { id = "ACH_ELDER",       tr = "Yaşlı Boz Düştü",  en = "The Elder Falls",   descTr = "Yaşlı Boz'u yen.",                     descEn = "Defeat the Elder Bear.",             done = () => GameState.QuestsDone.Contains("elder_bear_dead") },
        new Def { id = "ACH_SNOW",        tr = "Kışın Sonu",       en = "End of Winter",     descTr = "Kar Kralı'nı yen.",                    descEn = "Defeat the Snow King.",              done = () => GameState.ClearedWorlds.Contains("west") },
        new Def { id = "ACH_DESERT",      tr = "Kum Durdu",        en = "The Sands Still",   descTr = "Kum Devi'ni yen.",                     descEn = "Defeat the Sand Giant.",             done = () => GameState.ClearedWorlds.Contains("north") },
        new Def { id = "ACH_VOLCANO",     tr = "Alev Söndü",       en = "Flame Extinguished",descTr = "Alev Lordu'nu yen.",                   descEn = "Defeat the Flame Lord.",             done = () => GameState.ClearedWorlds.Contains("east") },
        new Def { id = "ACH_ALL_DENS",    tr = "Mirasın Bekçisi",  en = "Keeper of the Legacy", descTr = "Üç ayı yuvasını da kapat.",         descEn = "Seal all three bear dens.",          done = () => GameState.ClosedDens.Count >= 3 },
        new Def { id = "ACH_MAX_LEVEL",   tr = "Efsane",           en = "Legend",            descTr = "En yüksek seviyeye ulaş.",             descEn = "Reach the maximum level.",           done = () => Progression.IsMaxLevel && !Progression.God },
        new Def { id = "ACH_HARD",        tr = "Demir İrade",      en = "Iron Will",         descTr = "Zor zorlukta bir dünya boss'unu yen.", descEn = "Defeat a world boss on Hard.",       done = () => Difficulty.Level == DifficultyLevel.Hard && GameState.ClearedWorlds.Count >= 1 },
    };

    public static bool Unlocked(string id) { return PlayerPrefs.GetInt("ach_" + id, 0) == 1; }
    public static string Name(Def d) { return Loc.English ? d.en : d.tr; }
    public static string Desc(Def d) { return Loc.English ? d.descEn : d.descTr; }

    public static void Unlock(Def d)
    {
        if (Unlocked(d.id)) return;
        PlayerPrefs.SetInt("ach_" + d.id, 1);
        PlayerPrefs.Save();
#if STEAMWORKS_NET
        try { Steamworks.SteamUserStats.SetAchievement(d.id); Steamworks.SteamUserStats.StoreStats(); } catch { }
#endif
        AchievementToast.Show(d);
    }
}

// Başarım kontrolü (sahneler arası) + köşede açılan bildirim
public class AchievementToast : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("Achievements");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<AchievementToast>();
    }

    static AchievementToast inst;
    readonly Queue<Achievements.Def> queue = new Queue<Achievements.Def>();
    GameObject panel;
    Text title, body;
    float hideAt, nextCheck;

    public static void Show(Achievements.Def d) { if (inst != null) inst.queue.Enqueue(d); }

    void Update()
    {
        string scene = SceneManager.GetActiveScene().name;
        bool game = scene != "MainMenu" && scene != "Splash";
        if (game && Time.unscaledTime >= nextCheck)
        {
            nextCheck = Time.unscaledTime + 2f;
            if (SaveSystem.CurrentSlot >= 0 || GameState.IntroDone)
                foreach (var d in Achievements.All)
                    if (!Achievements.Unlocked(d.id)) { bool ok; try { ok = d.done(); } catch { ok = false; } if (ok) Achievements.Unlock(d); }
        }

        if (panel != null && panel.activeSelf)
        {
            if (Time.unscaledTime >= hideAt) panel.SetActive(false);
            return;
        }
        if (queue.Count == 0) return;
        if (panel == null) Build();
        var a = queue.Dequeue();
        title.text = (Loc.English ? "ACHIEVEMENT  ·  " : "BAŞARIM  ·  ") + Achievements.Name(a);
        body.text = Achievements.Desc(a);
        panel.SetActive(true);
        hideAt = Time.unscaledTime + 4.5f;
        Sfx.Play("upgrade", 0.7f);
    }

    void Build()
    {
        var go = new GameObject("AchCanvas");
        go.transform.SetParent(transform, false);
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 950;
        var sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920f, 1080f);
        sc.matchWidthOrHeight = 0.5f;
        var bg = UIBuild.Panel("Toast", go.transform, "nine_path_bg");
        panel = bg.gameObject;
        var rt = bg.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -150f);
        rt.sizeDelta = new Vector2(620f, 110f);
        title = UIBuild.Text("Title", bg.transform, null, 26, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.UpperCenter);
        UIBuild.Stretch(title.rectTransform, new Vector2(16f, 10f), new Vector2(-16f, -14f));
        body = UIBuild.BodyText("Body", bg.transform, 22, Color.white, TextAnchor.LowerCenter);
        UIBuild.Stretch(body.rectTransform, new Vector2(16f, 14f), new Vector2(-16f, -10f));
        panel.AddComponent<UiPop>();
        panel.SetActive(false);
    }
}
