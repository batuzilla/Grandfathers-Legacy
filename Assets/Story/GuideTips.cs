using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Bağlamsal öğretici: oyuncu yeni bir sisteme ilk kez denk gelince sol üstte bir kez "İPUCU" kartı çıkar.
// Gösterilenler GameState.TipsShown'da (kayda dahil). Kart 9 sn kalır, [Enter] ile kapanır.
// Metinler yapay zekayla yazıldı (oyun sonundaki listeye girecek).
public class GuideTips : MonoBehaviour
{
    class Tip { public string id, title, text; public Func<bool> when; }

    static readonly RectInt Quarry = new RectInt(-46, -9, 13, 17);
    static readonly Rect Farms = new Rect(19f, -32f, 28f, 12f);

    static Transform Player => playerT;
    static Transform playerT;

    static float Dist(Vector2 a) { return Player != null ? Vector2.Distance(Player.position, a) : 999f; }
    static bool Castle => SceneManager.GetActiveScene().name == "SampleScene";

    readonly List<Tip> tips = new List<Tip>
    {
        new Tip { id = "skills", title = "YETENEK PUANI", text = "Yetenek puanın var! [K] ile yetenek ağacını aç. Q F C X R G tuşları yeteneklerini kullanır.",
            when = () => Progression.SkillPoints > 0 },
        new Tip { id = "iron", title = "DEMİR", text = "Batıdaki taş ocağında demirli kayalar var. Kazmayla kır: demir; silah geliştirme, köprü ve tezgâh tarifleri için lazım.",
            when = () => Castle && Player != null && Quarry.Contains(new Vector2Int(Mathf.RoundToInt(Player.position.x), Mathf.RoundToInt(Player.position.y))) },
        new Tip { id = "bridge", title = "YIKIK KÖPRÜ", text = "Kuzeydeki köprü yıkık. Yanında [E]: 30 odun + 20 taş + 4 demir ile onar, ormana kısa yoldan geçersin.",
            when = () => Castle && !GameState.BridgeRepaired && FindBridgeDist() < 9f },
        new Tip { id = "house", title = "EV GELİŞTİRME", text = "Evin kapısında [E] ile evi geliştir: yeni yapılar (taş kule, ateş kulesi, mancınık...) açılır, evin canı artar.",
            when = () => Castle && GameState.HouseLevel < 3 && HouseDist() < 4f },
        new Tip { id = "farm", title = "TARLA", text = "Boş parsele [E] ile patates ek, büyüyünce [E] ile hasat et. [H] patates yer (+30 can).",
            when = () => Castle && Player != null && Farms.Contains(Player.position) },
        new Tip { id = "smith", title = "DEMİRCİ USTA", text = "Demirci Usta doğudaki köy meydanında. Demir getir, silahını 3 seviyeye kadar geliştir: her seviye daha güçlü ve farklı görünür.",
            when = () => Castle && GameState.SmithArrived },
        new Tip { id = "journal", title = "DEDENİN GÜNLÜĞÜ", text = "Günlük sayfası buldun! [J] ile oku. Haritada 6 sayfa saklı; hepsini bulana yetenek puanı var.",
            when = () => GameState.JournalPages.Count >= 1 },
        new Tip { id = "bloodmoon", title = "KANLI AY", text = "Her 5 günde bir Kanlı Ay doğar: kızıl bir sürü ve güçlü bir lider gelir. Sağ üstteki saat kaç gün kaldığını gösterir. Savunmanı hazırla!",
            when = () => Castle && GameState.IntroDone && (GameState.Day % DayNight.BloodMoonEvery == DayNight.BloodMoonEvery - 1 || GameState.Day >= DayNight.BloodMoonEvery) },
        new Tip { id = "workbench", title = "ÇALIŞMA TEZGÂHI", text = "Tezgâhın yanında [E]: demir aletler, iksirler, bomba [Z], ayı kapanı [T], güç tonu [Y] ve yapı onarımı.",
            when = () => GameState.Placed.Exists(b => b.id == "workbench") },
        new Tip { id = "village", title = "KÖYLÜLER", text = "Köye yeni biri yerleşti! Doğudaki meydanda yanına gidip [E] ile alışveriş yapabilirsin.",
            when = () => GameState.Villagers.Count >= 1 },
        new Tip { id = "elder", title = "YAŞLI BOZ", text = "Güneybatı ormanındaki inde Yaşlı Boz yaşıyor. Çok güçlü: yere vurur, yavrularını çağırır. Yenersen ininde ödül var.",
            when = () => Castle && !GameState.QuestsDone.Contains("elder_bear_dead") && Dist(ElderBearLair.DenPos) < 16f },
        new Tip { id = "build", title = "İNŞA", text = "[B] ile inşa menüsü: çit, duvar, kule, kamp ateşi... Ayılardan düşen altınla daha güçlü yapılar açılır.",
            when = () => Castle && GameState.IntroDone },
    };

    static float FindBridgeDist()
    {
        var b = FindFirstObjectByType<BrokenBridge>();
        return b != null ? Dist(b.transform.position) : 999f;
    }

    static float HouseDist()
    {
        var h = GameObject.Find("CastleTarget");
        return h != null ? Dist(h.transform.position) : 999f;
    }

    // ---------------- Kurulum ----------------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var go = new GameObject("GuideTips");
        DontDestroyOnLoad(go);
        go.AddComponent<GuideTips>();
    }

    GameObject panel;
    Text header, body;
    float hideAt, nextCheck, nextShowAt;
    Scene builtFor;

    void Update()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "MainMenu" || scene == "Splash") { if (panel != null) panel.SetActive(false); return; }

        if (panel == null || builtFor != SceneManager.GetActiveScene()) Build();
        if (playerT == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) playerT = p.transform; }

        if (panel.activeSelf)
        {
            bool blocked = DialogueUI.Showing || UIBlock.Active;
            if (blocked || Time.unscaledTime >= hideAt || Input.GetKeyDown(KeyCode.Return)) Hide();
            return;
        }

        if (Time.unscaledTime < nextCheck || Time.unscaledTime < nextShowAt) return;
        nextCheck = Time.unscaledTime + 0.5f;
        if (!GameState.IntroDone || Time.timeScale == 0f || DialogueUI.Showing || UIBlock.Active || TutorialVisible()) return;

        foreach (var t in tips)
        {
            if (GameState.TipsShown.Contains(t.id)) continue;
            bool ok;
            try { ok = t.when(); } catch { ok = false; }
            if (!ok) continue;
            Show(t);
            return;
        }
    }

    static bool TutorialVisible()
    {
        var t = GameObject.Find("TutorialPanel");
        return t != null && t.activeInHierarchy;
    }

    void Show(Tip t)
    {
        GameState.TipsShown.Add(t.id);
        header.text = "İPUCU · " + t.title;
        body.text = t.text;
        panel.SetActive(true);
        hideAt = Time.unscaledTime + 9f;
        Sfx.Play("tip", 0.6f);
    }

    void Hide()
    {
        panel.SetActive(false);
        nextShowAt = Time.unscaledTime + 2f;
    }

    void Build()
    {
        builtFor = SceneManager.GetActiveScene();
        playerT = null;
        var canvas = UIBuild.GetCanvas();
        var bg = UIBuild.Panel("TipPanel", canvas.transform, "nine_path_bg");
        panel = bg.gameObject;
        var rt = bg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(20f, -110f);
        rt.sizeDelta = new Vector2(600f, 170f);

        header = UIBuild.Text("Header", panel.transform, null, 22, FontStyle.Bold, new Color(0.55f, 0.9f, 1f), TextAnchor.UpperLeft);
        var hrt = header.rectTransform;
        hrt.anchorMin = new Vector2(0f, 1f); hrt.anchorMax = new Vector2(1f, 1f);
        hrt.offsetMin = new Vector2(16f, -38f); hrt.offsetMax = new Vector2(-16f, -8f);

        body = UIBuild.BodyText("Body", panel.transform, 24, Color.white, TextAnchor.UpperLeft);
        UIBuild.Stretch(body.rectTransform, new Vector2(16f, 30f), new Vector2(-16f, -42f));

        var hint = UIBuild.BodyText("Hint", panel.transform, 17, new Color(0.7f, 0.7f, 0.75f), TextAnchor.LowerRight);
        hint.text = "[Enter] kapat";
        var irt = hint.rectTransform;
        irt.anchorMin = new Vector2(0f, 0f); irt.anchorMax = new Vector2(1f, 0f);
        irt.offsetMin = new Vector2(16f, 6f); irt.offsetMax = new Vector2(-16f, 30f);
        panel.SetActive(false);
    }
}
