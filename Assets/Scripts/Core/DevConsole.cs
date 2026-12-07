using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Geliştirici konsolu. ESC'nin altındaki tuşla (Türkçe Q klavyede " / é tuşu) açılır. F1 de çalışır.
// Komutlar: help, god, gold, level, xp, points, heal, respec, clear
// Steam sürümünde kapatmak için: Enabled = false
public class DevConsole : MonoBehaviour
{
    public static bool Enabled = true;

    static DevConsole instance;
    GameObject panel;
    InputField input;
    Text log;
    readonly List<string> lines = new List<string>();
    readonly List<string> history = new List<string>();
    int historyIndex;
    float prevTimeScale = 1f;
    int openedFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("DevConsole");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DevConsole>();
    }

    bool IsOpen => panel != null && panel.activeSelf;

    static bool TogglePressed()
    {
        if (Input.GetKeyDown(KeyCode.BackQuote) || Input.GetKeyDown(KeyCode.F1)) return true;
        string s = Input.inputString;
        return s.IndexOf('"') >= 0 || s.IndexOf('é') >= 0 || s.IndexOf('`') >= 0;
    }

    void Update()
    {
        if (!Enabled) return;
        if (TogglePressed() && Time.frameCount != openedFrame) { Toggle(); return; }
        if (!IsOpen) return;

        if (Input.GetKeyDown(KeyCode.Escape)) { UIBlock.EscFrame = Time.frameCount; Toggle(); return; }
        if (Input.GetKeyDown(KeyCode.UpArrow) && history.Count > 0)
        {
            historyIndex = Mathf.Clamp(historyIndex - 1, 0, history.Count - 1);
            input.text = history[historyIndex];
            input.caretPosition = input.text.Length;
        }
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            Submit(input.text);
            input.text = "";
            input.ActivateInputField();
        }
    }

    void Toggle()
    {
        if (panel == null) Build();
        bool open = !panel.activeSelf;
        panel.SetActive(open);
        UIBlock.ConsoleOpen = open;
        if (open)
        {
            openedFrame = Time.frameCount;
            prevTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            MenuUI.EnsureEventSystem();
            input.text = "";
            input.ActivateInputField();
            if (lines.Count == 0) Print("<color=#ffd25a>Konsol</color> — komutlar için <b>help</b> yaz.");
        }
        else
        {
            Time.timeScale = prevTimeScale;
            input.DeactivateInputField();
        }
    }

    void Build()
    {
        var canvasGo = new GameObject("DevConsoleCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        MenuUI.ScaleCanvas(canvas);

        var bg = UIBuild.Image("Console", canvasGo.transform, new Color(0.02f, 0.02f, 0.05f, 0.88f));
        panel = bg.gameObject;
        var rt = bg.rectTransform;
        rt.anchorMin = new Vector2(0f, 0.55f); rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        log = UIBuild.BodyText("Log", panel.transform, 22, new Color(0.85f, 0.95f, 0.85f), TextAnchor.LowerLeft);
        log.supportRichText = true;
        log.verticalOverflow = VerticalWrapMode.Truncate;
        UIBuild.Stretch(log.rectTransform, new Vector2(20f, 60f), new Vector2(-20f, -10f));

        var field = UIBuild.Image("Input", panel.transform, new Color(1f, 1f, 1f, 0.08f));
        var frt = field.rectTransform;
        frt.anchorMin = new Vector2(0f, 0f); frt.anchorMax = new Vector2(1f, 0f);
        frt.pivot = new Vector2(0.5f, 0f);
        frt.offsetMin = new Vector2(10f, 8f); frt.offsetMax = new Vector2(-10f, 50f);
        var text = UIBuild.BodyText("Text", field.transform, 24, Color.white, TextAnchor.MiddleLeft);
        text.supportRichText = false;
        UIBuild.Stretch(text.rectTransform, new Vector2(12f, 0f), new Vector2(-12f, 0f));
        input = field.gameObject.AddComponent<InputField>();
        input.textComponent = text;
        input.lineType = InputField.LineType.SingleLine;
        // Açma/kapama tuşunun karakteri yazılmasın
        input.onValidateInput = (s, i, c) => (c == '"' || c == 'é' || c == '`') ? '\0' : c;
    }

    void Print(string s)
    {
        lines.Add(s);
        if (lines.Count > 30) lines.RemoveAt(0);
        if (log != null) log.text = string.Join("\n", lines);
    }

    void Submit(string raw)
    {
        raw = (raw ?? "").Trim();
        if (raw.Length == 0) return;
        history.Add(raw);
        historyIndex = history.Count;
        Print("> " + raw);
        var parts = raw.Split(' ');
        string cmd = parts[0].ToLowerInvariant();
        int n = 0;
        bool hasNum = parts.Length > 1 && int.TryParse(parts[1], out n);

        switch (cmd)
        {
            case "help":
                Print("god — sınırsız mod (aç/kapa): en yüksek seviye, 99 puan, 99999 altın, 99'ar malzeme, ölümsüzlük, bekleme süresi yok");
                Print("gold N — altın ekle    level N — seviyeye çık    xp N — XP ekle    points N — yetenek puanı ekle");
                Print("heal — canı doldur    respec — yetenekleri ücretsiz sıfırla    clear — ekranı temizle");
                Print("day N — günü ayarla    night — akşamı getir    bloodmoon — bu gece Kanlı Ay    weapon N — silah seviyesi (0-2)    smith — demirciyi getir    bridge — köprüyü onar    save — şimdi kaydet");
                break;
            case "god":
                Progression.God = !Progression.God;
                if (Progression.God)
                {
                    Progression.SetLevel(Progression.MaxLevel);
                    Progression.AddPoints(99);
                    Coin.Add(99999);
                    foreach (var id in new[] { "wood", "stone", "stick", "pebble", "hide", "iron" }) Bag.Add(id, 99);
                    Heal();
                    Print("<color=#7dff7a>GOD MODU AÇIK</color> — ölümsüzsün, bekleme süresi yok, her şey sınırsız.");
                }
                else Print("<color=#ff7a6a>God modu kapalı</color> (seviye, puan ve altın sende kalır).");
                break;
            case "gold":
                Coin.Add(hasNum ? n : 1000);
                Print("Altın: " + Coin.Total);
                break;
            case "level":
                Progression.SetLevel(hasNum ? n : Progression.Level + 1);
                Print("Seviye: " + Progression.Level + "  ·  Puan: " + Progression.SkillPoints);
                break;
            case "xp":
                Progression.AddXp(hasNum ? n : 100);
                Print("Seviye " + Progression.Level + "  ·  XP " + Progression.Xp);
                break;
            case "points":
                Progression.AddPoints(hasNum ? n : 1);
                Print("Yetenek puanı: " + Progression.SkillPoints);
                break;
            case "heal":
                Heal();
                Print("Can dolduruldu.");
                break;
            case "respec":
                bool god = Progression.God;
                Progression.God = true;
                Progression.Respec();
                Progression.God = god;
                Print("Yetenekler sıfırlandı. Puan: " + Progression.SkillPoints);
                break;
            case "day":
                GameState.Day = Mathf.Max(1, hasNum ? n : GameState.Day + 1);
                Print("Gün: " + GameState.Day);
                break;
            case "night":
                GameState.DayTime = 0.75f;
                Print("Akşam oluyor...");
                break;
            case "bloodmoon":
                GameState.Day = ((GameState.Day / DayNight.BloodMoonEvery) + 1) * DayNight.BloodMoonEvery;
                GameState.DayTime = 0.75f;
                Print("Kanlı Ay birazdan doğuyor (Gün " + GameState.Day + "). Oyunun başlamış olması gerekir (giriş bitmiş, dalgalar başlamış).");
                break;
            case "weapon":
                GameState.WeaponTier = Mathf.Clamp(hasNum ? n : GameState.WeaponTier + 1, 0, WeaponTier.Max);
                {
                    var pl = GameObject.FindGameObjectWithTag("Player");
                    var cw = pl != null ? pl.GetComponent<ClassWeapon>() : null;
                    if (cw != null) cw.Setup(PlayerClass.Current);
                }
                Print("Silah: " + WeaponTier.Current(PlayerClass.Current).name);
                break;
            case "smith":
            {
                var ba = FindFirstObjectByType<BlacksmithArrival>();
                if (ba == null) { Print("Demirci yalnızca kale sahnesinde."); break; }
                GameState.SmithArrived = true;
                Forge.Build(ba.forgePos, ba.smithSheet, ba.smithFace);
                Print("Demirhane doğudaki köy meydanında kuruldu.");
                break;
            }
            case "bridge":
                GameState.BridgeRepaired = true;
                Print("Köprü onarıldı (sahne yeniden yüklenince görünür).");
                break;
            case "save":
                Print(SaveSystem.Save() ? "Kaydedildi (yuva " + (SaveSystem.CurrentSlot + 1) + ")." : "Kaydedilemedi (yuva yok: menüden yeni oyun başlat).");
                break;
            case "clear":
                lines.Clear();
                if (log != null) log.text = "";
                break;
            default:
                Print("<color=#ff7a6a>Bilinmeyen komut:</color> " + cmd + "  (help yaz)");
                break;
        }
    }

    static void Heal()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        var h = p != null ? p.GetComponent<Health>() : null;
        if (h != null) { if (h.IsDead) h.Revive(h.maxHealth); else h.Heal(h.maxHealth); }
        ColdClimate.Warmth = 100f;
    }
}
