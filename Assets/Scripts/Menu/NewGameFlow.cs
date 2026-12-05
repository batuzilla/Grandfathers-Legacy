using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Ana menüde OYNA'dan sonra açılan iki adım: 1) zorluk seçimi  2) sınıf seçimi (kart listesi).
public class NewGameFlow
{
    readonly Font font;
    readonly Action onBack, onStart, click;

    GameObject root, diffPage, classPage;
    readonly List<RectTransform> diffCards = new List<RectTransform>();
    readonly List<RectTransform> classCards = new List<RectTransform>();
    Text classDetail, classHeader, diffHeaderNote;

    DifficultyLevel pickedDiff;
    int pickedClass;

    static readonly Color Gold = new Color(1f, 0.85f, 0.4f);
    static readonly Color Cream = new Color(0.96f, 0.92f, 0.84f);

    public NewGameFlow(Transform canvas, Font font, Action onBack, Action onStart, Action click)
    {
        this.font = font; this.onBack = onBack; this.onStart = onStart; this.click = click;

        root = UIBuild.Rect("NewGameFlow", canvas).gameObject;
        UIBuild.Stretch((RectTransform)root.transform, Vector2.zero, Vector2.zero);

        BuildDifficultyPage();
        BuildClassPage();
        root.SetActive(false);
    }

    public bool IsOpen => root.activeSelf;

    public void Open()
    {
        root.SetActive(true);
        pickedDiff = Difficulty.Level;
        var all = PlayerClass.All;
        var cur = PlayerClass.Current;
        pickedClass = Mathf.Max(0, Array.IndexOf(all, cur));
        ShowPage(diffPage);
        RefreshDifficulty();
        RefreshClasses();
    }

    public void Close() { if (root != null) root.SetActive(false); }

    void ShowPage(GameObject page)
    {
        diffPage.SetActive(page == diffPage);
        classPage.SetActive(page == classPage);
    }

    // ---------------- Zorluk ----------------

    void BuildDifficultyPage()
    {
        diffPage = UIBuild.Rect("DifficultyPage", root.transform).gameObject;
        UIBuild.Stretch((RectTransform)diffPage.transform, Vector2.zero, Vector2.zero);

        Header(diffPage.transform, "ZORLUK SEÇ", 270f);
        diffHeaderNote = Body(diffPage.transform, "Zorluk düşmanları, soğuğu ve ganimeti etkiler.", 24, new Color(1f, 1f, 1f, 0.75f), new Vector2(0f, 212f), new Vector2(1200f, 40f), TextAnchor.MiddleCenter);

        for (int i = 0; i < 3; i++)
        {
            var lvl = (DifficultyLevel)i;
            var card = UIBuild.Panel("Diff_" + lvl, diffPage.transform, "nine_path_bg");
            card.raycastTarget = true;
            var rt = card.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(500f, 380f);
            rt.anchoredPosition = new Vector2((i - 1) * 540f, -20f);
            var btn = card.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { click(); pickedDiff = lvl; RefreshDifficulty(); });

            var name = UIBuild.Text("Name", card.transform, font, 56, FontStyle.Normal, Difficulty.Tint(lvl), TextAnchor.MiddleCenter);
            name.text = Difficulty.Name(lvl);
            name.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0f, 1f);
            Place(name.rectTransform, new Vector2(0f, 130f), new Vector2(440f, 70f));

            var desc = UIBuild.BodyText("Desc", card.transform, 24, Cream, TextAnchor.UpperCenter);
            desc.text = Difficulty.Description(lvl);
            Place(desc.rectTransform, new Vector2(0f, 30f), new Vector2(430f, 110f));

            var stats = UIBuild.BodyText("Stats", card.transform, 22, new Color(1f, 1f, 1f, 0.8f), TextAnchor.UpperLeft);
            stats.supportRichText = true;
            stats.text = StatLines(lvl);
            Place(stats.rectTransform, new Vector2(10f, -95f), new Vector2(400f, 130f));

            diffCards.Add(rt);
        }

        var size = new Vector2(320f, 76f);
        MenuUI.MakeButton("GERİ", diffPage.transform, font, size, new Vector2(-180f, -340f), () => { click(); Close(); onBack(); });
        MenuUI.MakeButton("DEVAM", diffPage.transform, font, size, new Vector2(180f, -340f), () => { click(); Difficulty.Level = pickedDiff; ShowPage(classPage); RefreshClasses(); });
    }

    static string StatLines(DifficultyLevel l)
    {
        // Çarpanları bu seviye için hesapla (seçimi kalıcı değiştirmeden)
        float taken = l == DifficultyLevel.Easy ? 0.6f : l == DifficultyLevel.Hard ? 1.5f : 1f;
        float hp = l == DifficultyLevel.Easy ? 0.75f : l == DifficultyLevel.Hard ? 1.4f : 1f;
        float cold = l == DifficultyLevel.Easy ? 0.7f : l == DifficultyLevel.Hard ? 1.3f : 1f;
        float loot = l == DifficultyLevel.Easy ? 1.25f : l == DifficultyLevel.Hard ? 0.85f : 1f;
        return "Aldığın hasar:   " + Pct(taken) + "\n" +
               "Düşman canı:     " + Pct(hp) + "\n" +
               "Donma hızı:      " + Pct(cold) + "\n" +
               "Ganimet:         " + Pct(loot);
    }

    static string Pct(float v) { return "<color=#ffd25a>%" + Mathf.RoundToInt(v * 100f) + "</color>"; }

    void RefreshDifficulty()
    {
        for (int i = 0; i < diffCards.Count; i++) Highlight(diffCards[i], i == (int)pickedDiff, Difficulty.Tint((DifficultyLevel)i));
    }

    // ---------------- Sınıf ----------------

    void BuildClassPage()
    {
        classPage = UIBuild.Rect("ClassPage", root.transform).gameObject;
        UIBuild.Stretch((RectTransform)classPage.transform, Vector2.zero, Vector2.zero);

        Header(classPage.transform, "SINIFINI SEÇ", 280f);
        classHeader = Body(classPage.transform, "", 24, new Color(1f, 1f, 1f, 0.75f), new Vector2(0f, 226f), new Vector2(1200f, 36f), TextAnchor.MiddleCenter);

        var all = PlayerClass.All;
        float w = 272f, gap = 18f;
        float startX = -((all.Length - 1) * (w + gap)) * 0.5f;
        for (int i = 0; i < all.Length; i++)
        {
            int idx = i;
            var c = all[i];
            var card = UIBuild.Panel("Class_" + c.id, classPage.transform, "nine_path_bg");
            card.raycastTarget = true;
            var rt = card.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, 400f);
            rt.anchoredPosition = new Vector2(startX + i * (w + gap), -5f);
            var btn = card.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { click(); pickedClass = idx; RefreshClasses(); });

            // Portre çerçevesi
            var frame = UIBuild.Image("FaceBg", card.transform, new Color(0.08f, 0.07f, 0.1f, 0.85f));
            Place(frame.rectTransform, new Vector2(0f, 105f), new Vector2(150f, 150f));
            var face = UIBuild.Image("Face", frame.transform, Color.white);
            face.sprite = c.face;
            face.preserveAspect = true;
            UIBuild.Stretch(face.rectTransform, new Vector2(6f, 6f), new Vector2(-6f, -6f));

            var name = UIBuild.Text("Name", card.transform, font, 40, FontStyle.Normal, Gold, TextAnchor.MiddleCenter);
            name.text = c.heroName.ToUpperInvariant();   // piksel fontta küçük i/x bozuk görünüyor
            name.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0f, 1f);
            Place(name.rectTransform, new Vector2(0f, 2f), new Vector2(w - 20f, 50f));

            var title = UIBuild.Text("Title", card.transform, font, 24, FontStyle.Normal, c.tint, TextAnchor.MiddleCenter);
            title.text = c.title;
            Place(title.rectTransform, new Vector2(0f, -36f), new Vector2(w - 20f, 32f));

            StarRow(card.transform, "Can", c.starHealth, -78f, c.tint);
            StarRow(card.transform, "Hasar", c.starDamage, -110f, c.tint);
            StarRow(card.transform, "Hız", c.starSpeed, -142f, c.tint);
            StarRow(card.transform, "Kolaylık", c.starEase, -174f, c.tint);

            classCards.Add(rt);
        }

        var box = UIBuild.Panel("Detail", classPage.transform, "nine_path_bg_2");
        Place(box.rectTransform, new Vector2(0f, -290f), new Vector2(1300f, 120f));
        classDetail = UIBuild.BodyText("Text", box.transform, 24, Cream, TextAnchor.MiddleCenter);
        classDetail.supportRichText = true;
        UIBuild.Stretch(classDetail.rectTransform, new Vector2(30f, 10f), new Vector2(-30f, -10f));

        var size = new Vector2(320f, 76f);
        MenuUI.MakeButton("GERİ", classPage.transform, font, size, new Vector2(-180f, -405f), () => { click(); ShowPage(diffPage); RefreshDifficulty(); });
        MenuUI.MakeButton("BAŞLA", classPage.transform, font, size, new Vector2(180f, -405f), () =>
        {
            click();
            var list = PlayerClass.All;
            if (list.Length > 0) PlayerClass.Select(list[pickedClass].id);
            onStart();
        });
    }

    void StarRow(Transform card, string label, int value, float y, Color tint)
    {
        var lbl = UIBuild.BodyText(label, card, 20, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleLeft);
        lbl.text = label;
        Place(lbl.rectTransform, new Vector2(-62f, y), new Vector2(120f, 28f));
        for (int i = 0; i < 5; i++)
        {
            bool on = i < value;
            var pip = UIBuild.Image("Pip" + i, card, on ? tint : new Color(1f, 1f, 1f, 0.15f));
            Place(pip.rectTransform, new Vector2(22f + i * 22f, y), new Vector2(16f, 16f));
        }
    }

    void RefreshClasses()
    {
        var all = PlayerClass.All;
        if (all.Length == 0) return;
        pickedClass = Mathf.Clamp(pickedClass, 0, all.Length - 1);
        for (int i = 0; i < classCards.Count; i++) Highlight(classCards[i], i == pickedClass, all[i].tint);

        var c = all[pickedClass];
        classHeader.text = "Zorluk: " + Difficulty.Name(pickedDiff);
        classDetail.text =
            "<color=#ffd25a>" + c.heroName + "</color>  ·  " + c.title + "  ·  Silah: " + c.weapon + "\n" +
            c.description + "\n" +
            "<color=#bbbbbb>Can " + Mathf.RoundToInt(c.maxHealth) +
            "   Hasar %" + Mathf.RoundToInt(c.damageMul * 100f) +
            "   Hız %" + Mathf.RoundToInt(c.speedMul * 100f) +
            "   Alınan hasar %" + Mathf.RoundToInt(c.damageTakenMul * 100f) + "</color>";
    }

    // ---------------- Yardımcılar ----------------

    static void Highlight(RectTransform card, bool on, Color tint)
    {
        card.localScale = on ? Vector3.one * 1.06f : Vector3.one;
        var img = card.GetComponent<Image>();
        if (img != null) img.color = on ? Color.white : new Color(0.62f, 0.62f, 0.66f, 1f);
        var ol = card.GetComponent<Outline>();
        if (ol == null) { ol = card.gameObject.AddComponent<Outline>(); ol.effectDistance = new Vector2(5f, -5f); }
        ol.effectColor = tint;
        ol.enabled = on;
        if (on) card.SetAsLastSibling();
    }

    void Header(Transform parent, string text, float y)
    {
        var h = UIBuild.Text("Header", parent, font, 64, FontStyle.Normal, Gold, TextAnchor.MiddleCenter);
        h.text = text;
        h.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0f, 1f);
        h.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(5f, -5f);
        Place(h.rectTransform, new Vector2(0f, y), new Vector2(1400f, 80f));
    }

    static Text Body(Transform parent, string text, int size, Color color, Vector2 pos, Vector2 box, TextAnchor anchor)
    {
        var t = UIBuild.BodyText("Note", parent, size, color, anchor);
        t.text = text;
        t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
        Place(t.rectTransform, pos, box);
        return t;
    }

    static void Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }
}
