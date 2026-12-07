using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// [K] ile açılan yetenek ağacı: 3 dal x 5 kademe. Tıkla = öğren. Altın karşılığı sıfırlama.
public class SkillTreeUI : MonoBehaviour
{
    public static SkillTreeUI Instance;
    public static bool IsOpen => Instance != null && Instance.root != null && Instance.root.activeSelf;

    GameObject root;
    Text header, info, desc, respecLabel;
    readonly List<Node> nodes = new List<Node>();
    SkillDef hovered;
    string classId;

    static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
    static readonly Color Cream = new Color(0.96f, 0.92f, 0.84f);

    class Node
    {
        public SkillDef def;
        public Image frame, icon, glow;
        public Text name, rank, key;
        public Image linkAbove;
    }

    void Start()
    {
        Instance = this;
        classId = PlayerClass.Current != null ? PlayerClass.Current.id : "";
        Progression.Changed += Refresh;
    }

    void OnDestroy()
    {
        Progression.Changed -= Refresh;
        if (Instance == this) Instance = null;
        UIBlock.SkillTreeOpen = false;
        if (root != null) Destroy(root.transform.root.gameObject);
    }

    void Update()
    {
        if (UIBlock.ConsoleOpen) return;
        if (Time.timeScale == 0f && !IsOpen) return;   // duraklatma menüsü açıkken
        bool otherUi = UIBlock.InventoryOpen || UIBlock.BuildOpen;
        if (Input.GetKeyDown(Keybinds.Skills) && !otherUi) Toggle();
        else if (IsOpen && Input.GetKeyDown(KeyCode.Escape)) { UIBlock.EscFrame = Time.frameCount; Toggle(); }
    }

    public void Toggle()
    {
        if (root == null) Build();
        bool open = !root.activeSelf;
        root.SetActive(open);
        UIBlock.SkillTreeOpen = open;
        Time.timeScale = open ? 0f : 1f;   // yetenek ağacı açıkken oyun durur
        if (open) { hovered = null; Refresh(); }
    }

    // ---------------- Kurulum ----------------

    void Build()
    {
        MenuUI.EnsureEventSystem();
        var canvasGo = new GameObject("SkillTreeCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        MenuUI.ScaleCanvas(canvas);

        root = UIBuild.Rect("SkillTree", canvasGo.transform).gameObject;
        UIBuild.Stretch((RectTransform)root.transform, Vector2.zero, Vector2.zero);
        var dim = UIBuild.Image("Dim", root.transform, new Color(0f, 0f, 0.04f, 0.72f));
        UIBuild.Stretch(dim.rectTransform, Vector2.zero, Vector2.zero);
        dim.raycastTarget = true;

        var panel = UIBuild.Panel("Panel", root.transform, "nine_path_bg");
        Place(panel.rectTransform, new Vector2(0f, 10f), new Vector2(1560f, 960f));

        var c = PlayerClass.Current;
        header = UIBuild.Text("Header", panel.transform, UIBuild.DefaultFont, 54, FontStyle.Normal, Gold, TextAnchor.MiddleCenter);
        header.text = (c != null ? c.heroName.ToUpperInvariant() + "  ·  " + c.title : "") + "  ·  YETENEKLER";
        header.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0f, 1f);
        Place(header.rectTransform, new Vector2(0f, 420f), new Vector2(1400f, 70f));

        info = UIBuild.BodyText("Info", panel.transform, 26, Cream, TextAnchor.MiddleCenter);
        info.supportRichText = true;
        Place(info.rectTransform, new Vector2(0f, 365f), new Vector2(1400f, 40f));

        var branches = SkillDefs.Branches(classId);
        var defs = SkillDefs.For(classId);
        for (int b = 0; b < 3; b++)
        {
            float x = (b - 1) * 490f;
            var bt = UIBuild.Text("Branch" + b, panel.transform, UIBuild.DefaultFont, 34, FontStyle.Normal, Gold, TextAnchor.MiddleCenter);
            bt.text = branches[b];
            bt.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -3f);
            Place(bt.rectTransform, new Vector2(x, 305f), new Vector2(460f, 46f));

            for (int t = 0; t < 5; t++)
            {
                SkillDef def = null;
                foreach (var d in defs) if (d.branch == b && d.tier == t) def = d;
                if (def == null) continue;
                nodes.Add(BuildNode(panel.transform, def, new Vector2(x, 225f - t * 112f), t > 0));
            }
        }

        if (defs.Length == 0)
        {
            var none = UIBuild.BodyText("None", panel.transform, 30, Cream, TextAnchor.MiddleCenter);
            none.text = "Bu sınıfın yetenek ağacı henüz hazır değil.";
            Place(none.rectTransform, new Vector2(0f, 50f), new Vector2(1200f, 60f));
        }

        var box = UIBuild.Panel("DescBox", panel.transform, "nine_path_bg_2");
        Place(box.rectTransform, new Vector2(0f, -340f), new Vector2(1440f, 110f));
        desc = UIBuild.BodyText("Desc", box.transform, 24, Cream, TextAnchor.MiddleCenter);
        desc.supportRichText = true;
        UIBuild.Stretch(desc.rectTransform, new Vector2(24f, 8f), new Vector2(-24f, -8f));

        var size = new Vector2(380f, 70f);
        var respec = MenuUI.MakeButton("SIFIRLA", panel.transform, UIBuild.DefaultFont, size, new Vector2(-220f, -430f), DoRespec);
        respecLabel = respec.GetComponentInChildren<Text>();
        respecLabel.fontSize = 26;
        MenuUI.MakeButton("KAPAT  [K]", panel.transform, UIBuild.DefaultFont, size, new Vector2(220f, -430f), Toggle);
    }

    Node BuildNode(Transform parent, SkillDef def, Vector2 pos, bool hasAbove)
    {
        var n = new Node { def = def };
        var holder = UIBuild.Rect("Node_" + def.id, parent);
        Place(holder, pos, new Vector2(440f, 96f));

        if (hasAbove)
        {
            n.linkAbove = UIBuild.Image("Link", holder, new Color(1f, 1f, 1f, 0.2f));
            var lrt = n.linkAbove.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0f, 0.5f);
            lrt.pivot = new Vector2(0.5f, 0f);
            lrt.sizeDelta = new Vector2(6f, 30f);
            lrt.anchoredPosition = new Vector2(48f, 40f);
        }

        n.glow = UIBuild.Image("Glow", holder, new Color(0.5f, 1f, 0.5f, 0.35f));
        var grt = n.glow.rectTransform;
        grt.anchorMin = grt.anchorMax = new Vector2(0f, 0.5f);
        grt.pivot = new Vector2(0f, 0.5f);
        grt.sizeDelta = new Vector2(104f, 104f);
        grt.anchoredPosition = new Vector2(-4f, 0f);

        n.frame = UIBuild.Image("Frame", holder, new Color(0.1f, 0.08f, 0.12f, 0.95f));
        n.frame.raycastTarget = true;
        var frt = n.frame.rectTransform;
        frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f);
        frt.pivot = new Vector2(0f, 0.5f);
        frt.sizeDelta = new Vector2(96f, 96f);
        frt.anchoredPosition = Vector2.zero;
        var ol = n.frame.gameObject.AddComponent<Outline>();
        ol.effectDistance = new Vector2(3f, -3f);

        n.icon = UIBuild.Image("Icon", n.frame.transform, Color.white);
        n.icon.preserveAspect = true;
        UIBuild.Stretch(n.icon.rectTransform, new Vector2(12f, 12f), new Vector2(-12f, -12f));

        n.key = UIBuild.BodyText("Key", n.frame.transform, 18, Gold, TextAnchor.UpperRight);
        UIBuild.Stretch(n.key.rectTransform, new Vector2(4f, 2f), new Vector2(-6f, -2f));
        n.key.gameObject.AddComponent<Outline>().effectColor = Color.black;

        n.name = UIBuild.BodyText("Name", holder, 26, Cream, TextAnchor.LowerLeft);
        var nrt = n.name.rectTransform;
        nrt.anchorMin = new Vector2(0f, 0.5f); nrt.anchorMax = new Vector2(1f, 1f);
        nrt.offsetMin = new Vector2(112f, 0f); nrt.offsetMax = Vector2.zero;

        n.rank = UIBuild.BodyText("Rank", holder, 20, new Color(1f, 1f, 1f, 0.7f), TextAnchor.UpperLeft);
        n.rank.supportRichText = true;
        var rrt = n.rank.rectTransform;
        rrt.anchorMin = new Vector2(0f, 0f); rrt.anchorMax = new Vector2(1f, 0.5f);
        rrt.offsetMin = new Vector2(112f, 0f); rrt.offsetMax = Vector2.zero;

        var btn = n.frame.gameObject.AddComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => TryLearn(def));

        var trig = n.frame.gameObject.AddComponent<EventTrigger>();
        var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => { hovered = def; RefreshDesc(); });
        trig.triggers.Add(enter);
        return n;
    }

    // ---------------- Davranış ----------------

    void TryLearn(SkillDef def)
    {
        hovered = def;
        if (Progression.Learn(def)) GameAudio.Shoot();
        else RefreshDesc(true);
        Refresh();
    }

    void DoRespec()
    {
        if (Progression.SpentPoints == 0) { desc.text = "Sıfırlanacak yetenek yok."; return; }
        if (!Progression.Respec()) desc.text = "<color=#ff7a6a>Yeterli altının yok!</color>  Gerekli: " + Progression.RespecCost + " altın, sende " + Coin.Total + " var.";
        else desc.text = "Tüm yetenekler sıfırlandı, puanların geri verildi.";
        Refresh(false);
    }

    void Refresh() { Refresh(true); }

    void Refresh(bool updateDesc)
    {
        if (root == null || !root.activeSelf) return;
        int need = Progression.IsMaxLevel ? 0 : Progression.XpToNext(Progression.Level);
        info.text = "Seviye <color=#ffd25a>" + Progression.Level + "</color>" +
                    (Progression.IsMaxLevel ? "  (en yüksek)" : "   ·   XP " + Progression.Xp + "/" + need) +
                    "   ·   Yetenek puanı: <color=#7dff7a>" + Progression.SkillPoints + "</color>" +
                    "   ·   Altın: <color=#ffd25a>" + Coin.Total + "</color>";
        respecLabel.text = "SIFIRLA (" + Progression.RespecCost + " ALTIN)";

        foreach (var n in nodes)
        {
            int rank = Progression.Rank(n.def.id);
            bool learned = rank > 0;
            bool req = Progression.RequirementMet(n.def);
            bool canLearn = Progression.CanLearn(n.def);

            n.icon.sprite = SkillAssets.Icon(n.def.icon, !learned && !canLearn);
            n.icon.color = learned || canLearn ? Color.white : new Color(1f, 1f, 1f, 0.55f);
            n.frame.GetComponent<Outline>().effectColor = learned ? Gold : canLearn ? new Color(0.5f, 1f, 0.5f) : new Color(0.3f, 0.3f, 0.35f);
            n.glow.enabled = canLearn;
            n.name.text = n.def.name;
            n.name.color = learned ? Gold : req ? Cream : new Color(0.6f, 0.6f, 0.6f);
            string kind = n.def.kind == SkillKind.Passive ? "Pasif" : n.def.kind == SkillKind.Ultimate ? "Ulti" : "Aktif";
            string cd = n.def.cooldown > 0f ? "  ·  " + n.def.cooldown + " sn" : "";
            n.rank.text = kind + cd + "   " + (n.def.maxRank > 1 ? rank + "/" + n.def.maxRank : (learned ? "<color=#ffd25a>ALINDI</color>" : ""));
            n.key.text = n.def.key != KeyCode.None ? n.def.key.ToString() : "";
            if (n.linkAbove != null) n.linkAbove.color = req ? new Color(1f, 0.85f, 0.4f, 0.8f) : new Color(1f, 1f, 1f, 0.2f);
        }
        if (updateDesc) RefreshDesc();
    }

    void RefreshDesc(bool failed = false)
    {
        if (desc == null) return;
        if (hovered == null)
        {
            desc.text = Progression.SkillPoints > 0
                ? "Bir yeteneğin üstüne gel, açıklamasını gör. Tıklayarak öğren."
                : "Yetenek puanı seviye atlayınca ve boss yenince kazanılır.";
            return;
        }
        var s = hovered;
        string why = "";
        if (failed)
        {
            if (Progression.Rank(s.id) >= s.maxRank) why = "  <color=#ffd25a>(zaten en yüksek seviyede)</color>";
            else if (!Progression.RequirementMet(s)) why = "  <color=#ff7a6a>(önce bu daldaki bir önceki yeteneği al)</color>";
            else if (Progression.SkillPoints <= 0) why = "  <color=#ff7a6a>(yetenek puanın yok)</color>";
        }
        string key = s.key != KeyCode.None ? "  ·  Tuş: <color=#ffd25a>" + s.key + "</color>" : "";
        desc.text = "<color=#ffd25a>" + s.name + "</color>" + key + why + "\n" + s.desc;
    }

    static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }
}
