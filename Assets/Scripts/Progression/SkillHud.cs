using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Oyun ekranı: seviye + XP çubuğu (envanterin üstünde) ve sağ altta öğrenilmiş aktif yetenekler (tuş + bekleme süresi).
public class SkillHud : MonoBehaviour
{
    GameObject canvasGo;
    Image xpFill;
    Text levelText, pointsHint;
    RectTransform bar;
    readonly List<Slot> slots = new List<Slot>();
    string classId;
    bool dirty = true;

    class Slot
    {
        public SkillDef def;
        public Image icon, cover;
        public Text key, time;
    }

    void Start()
    {
        classId = PlayerClass.Current != null ? PlayerClass.Current.id : "";
        canvasGo = new GameObject("SkillHudCanvas", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -5;   // diyalog ve menülerin altında kalsın
        MenuUI.ScaleCanvas(canvas);

        // XP çubuğu
        var back = UIBuild.Image("XpBack", canvasGo.transform, new Color(0f, 0f, 0f, 0.55f));
        var brt = back.rectTransform;
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
        brt.pivot = new Vector2(0.5f, 0f);
        brt.sizeDelta = new Vector2(420f, 12f);
        brt.anchoredPosition = new Vector2(20f, 112f);
        xpFill = UIBuild.Image("XpFill", back.transform, new Color(0.55f, 0.85f, 1f));
        var frt = xpFill.rectTransform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0f, 1f);
        frt.pivot = new Vector2(0f, 0.5f);
        frt.offsetMin = new Vector2(2f, 2f); frt.offsetMax = new Vector2(0f, -2f);

        levelText = UIBuild.Text("Level", canvasGo.transform, UIBuild.DefaultFont, 24, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleRight);
        levelText.gameObject.AddComponent<Outline>().effectColor = Color.black;
        var lrt = levelText.rectTransform;
        lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0f);
        lrt.pivot = new Vector2(1f, 0f);
        lrt.sizeDelta = new Vector2(140f, 30f);
        lrt.anchoredPosition = new Vector2(-196f, 104f);

        pointsHint = UIBuild.BodyText("PointsHint", canvasGo.transform, 22, new Color(0.6f, 1f, 0.55f), TextAnchor.MiddleLeft);
        pointsHint.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.95f);
        pointsHint.gameObject.AddComponent<Outline>().effectColor = Color.black;
        var prt = pointsHint.rectTransform;
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0f, 0f);
        prt.sizeDelta = new Vector2(360f, 30f);
        prt.anchoredPosition = new Vector2(240f, 103f);

        // Yetenek çubuğu (sağ alt)
        bar = UIBuild.Rect("SkillBar", canvasGo.transform);
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);   // hızlı slotların solunda (minimap'in altına girmesin)
        bar.pivot = new Vector2(1f, 0f);
        bar.anchoredPosition = new Vector2(-272f, 18f);
        bar.sizeDelta = new Vector2(600f, 80f);

        Progression.Changed += MarkDirty;
    }

    void OnDestroy()
    {
        Progression.Changed -= MarkDirty;
        if (canvasGo != null) Destroy(canvasGo);
    }

    void MarkDirty() { dirty = true; }

    void RebuildSlots()
    {
        dirty = false;
        foreach (Transform t in bar) Destroy(t.gameObject);
        slots.Clear();
        var actives = new List<SkillDef>();
        foreach (var s in SkillDefs.For(classId)) if (s.IsActive && Progression.Has(s.id)) actives.Add(s);
        for (int i = 0; i < actives.Count; i++)
        {
            var s = actives[i];
            var frame = UIBuild.Panel("Slot_" + s.id, bar, "nine_path_bg_2");
            var rt = frame.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(76f, 76f);
            rt.anchoredPosition = new Vector2(-(actives.Count - 1 - i) * 84f, 0f);
            var sl = new Slot { def = s };
            sl.icon = UIBuild.Image("Icon", frame.transform, Color.white);
            sl.icon.sprite = SkillAssets.Icon(s.icon);
            sl.icon.preserveAspect = true;
            UIBuild.Stretch(sl.icon.rectTransform, new Vector2(12f, 12f), new Vector2(-12f, -12f));
            sl.cover = UIBuild.Image("Cooldown", frame.transform, new Color(0f, 0f, 0f, 0.65f));
            UIBuild.Stretch(sl.cover.rectTransform, new Vector2(6f, 6f), new Vector2(-6f, -6f));
            sl.cover.type = Image.Type.Filled;
            sl.cover.fillMethod = Image.FillMethod.Radial360;
            sl.cover.fillOrigin = (int)Image.Origin360.Top;
            sl.cover.fillClockwise = false;
            sl.cover.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            sl.key = UIBuild.Text("Key", frame.transform, UIBuild.DefaultFont, 20, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.UpperLeft);
            sl.key.text = s.key.ToString();
            sl.key.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UIBuild.Stretch(sl.key.rectTransform, new Vector2(6f, 2f), new Vector2(-4f, -4f));
            sl.time = UIBuild.Text("Time", frame.transform, UIBuild.DefaultFont, 26, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
            sl.time.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UIBuild.Stretch(sl.time.rectTransform, Vector2.zero, Vector2.zero);
            slots.Add(sl);
        }
    }

    void Update()
    {
        if (dirty) RebuildSlots();

        levelText.text = "SV " + Progression.Level;
        float need = Progression.XpToNext(Progression.Level);
        float k = Progression.IsMaxLevel ? 1f : Mathf.Clamp01(Progression.Xp / need);
        xpFill.rectTransform.anchorMax = new Vector2(k, 1f);
        int pts = Progression.SkillPoints;
        pointsHint.text = pts > 0 ? "+" + pts + " puan  [K]" : "";
        if (pts > 0) pointsHint.color = new Color(0.5f, 1f, 0.5f, 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)));

        var runner = SkillRunner.Instance;
        foreach (var s in slots)
        {
            float rem = runner != null ? runner.Remaining(s.def) : 0f;
            s.cover.fillAmount = s.def.cooldown > 0f ? rem / s.def.cooldown : 0f;
            s.time.text = rem > 0f ? Mathf.CeilToInt(rem).ToString() : "";
        }

        bool hide = UIBlock.SkillTreeOpen || DialogueUI.Showing;
        if (canvasGo.activeSelf == hide) canvasGo.SetActive(!hide);
    }
}
