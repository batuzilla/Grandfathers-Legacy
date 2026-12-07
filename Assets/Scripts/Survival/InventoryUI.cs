using UnityEngine;
using UnityEngine.UI;

// [I] veya [Tab] ile açılan çanta: solda karakter + giysi yuvası, ortada toplanan kaynaklar (5x4), sağda ÜRETİM listesi.
// Açıkken oyun durur. Aletler alttaki hızlı slotlara, kürk karakterin giysi yuvasına sürüklenir (ItemDrag).
public class InventoryUI : MonoBehaviour
{
    const int Cols = 5, Rows = 4;
    const float Cell = 92f, Gap = 10f;
    const float CraftW = 520f;
    const float CharW = 250f;

    readonly System.Collections.Generic.List<string> shown = new System.Collections.Generic.List<string>();
    Image portrait, armorIcon, coatBadge;
    SpriteRenderer playerSr;

    GameObject window;
    Image[] icons;
    Text[] counts;
    Text[] recipeCost;
    Button[] recipeButtons;
    Text[] recipeButtonLabels;

    void Start()
    {
        var canvas = UIBuild.GetCanvas();
        var win = UIBuild.Panel("InventoryWindow", canvas.transform, "nine_path_bg");
        window = win.gameObject;
        var rt = win.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        float gridW = Cols * Cell + (Cols - 1) * Gap;
        float w = gridW + CraftW + CharW + 130f, h = Rows * Cell + (Rows - 1) * Gap + 190f;
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(0f, 30f);

        float charX = -w / 2f + 45f + (CharW - 30f) / 2f;  // karakter sütunu
        float leftX = -w / 2f + 45f + CharW + gridW / 2f;  // ızgaranın merkezi
        float rightX = w / 2f - 45f - CraftW / 2f;      // üretim sütununun merkezi

        Header(win.transform, "ÇANTA", leftX, gridW);
        Header(win.transform, "ÜRETİM", rightX, CraftW);
        Header(win.transform, "KARAKTER", charX, CharW + 40f);
        BuildCharacter(win.transform, charX, (Rows * Cell + (Rows - 1) * Gap) / 2f - 10f);

        icons = new Image[Cols * Rows];
        counts = new Text[Cols * Rows];
        float x0 = leftX - gridW / 2f + Cell / 2f;
        float y0 = (Rows * Cell + (Rows - 1) * Gap) / 2f - Cell / 2f - 10f;
        for (int i = 0; i < Cols * Rows; i++)
        {
            int c = i % Cols, r = i / Cols;
            var cell = UIBuild.Panel("Slot" + i, win.transform, "inventory_cell");
            cell.raycastTarget = true;
            int ci = i;
            var drag = cell.gameObject.AddComponent<ItemDrag>();
            drag.place = ItemPlace.Bag;
            drag.index = ci;
            drag.getId = () => ci < shown.Count ? shown[ci] : "";
            drag.getIcon = () => ci < shown.Count ? ItemDB.Icon(shown[ci]) : null;
            var crt = cell.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(Cell, Cell);
            crt.anchoredPosition = new Vector2(x0 + c * (Cell + Gap), y0 - r * (Cell + Gap));

            var icon = UIBuild.Image("Icon", cell.transform, Color.white);
            icon.preserveAspect = true;
            UIBuild.Stretch(icon.rectTransform, new Vector2(16f, 16f), new Vector2(-16f, -16f));
            icons[i] = icon;

            var ct = UIBuild.Text("Count", cell.transform, null, 24, FontStyle.Normal, Color.white, TextAnchor.LowerRight);
            ct.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UIBuild.Stretch(ct.rectTransform, new Vector2(4f, 4f), new Vector2(-8f, -4f));
            counts[i] = ct;
        }

        // Üretim satırları
        var recipes = Recipes.All;
        recipeCost = new Text[recipes.Length];
        recipeButtons = new Button[recipes.Length];
        recipeButtonLabels = new Text[recipes.Length];
        float rowH = 96f;
        for (int i = 0; i < recipes.Length; i++)
        {
            var rec = recipes[i];
            var row = UIBuild.Panel("Recipe_" + rec.result, win.transform, "nine_path_panel_interior");
            var rrt = row.rectTransform;
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.sizeDelta = new Vector2(CraftW, rowH);
            rrt.anchoredPosition = new Vector2(rightX, y0 - i * (rowH + 10f) - (rowH - Cell) / 2f);

            var frame = UIBuild.Panel("IconFrame", row.transform, "inventory_cell");
            var frt = frame.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f);
            frt.pivot = new Vector2(0f, 0.5f);
            frt.sizeDelta = new Vector2(72f, 72f);
            frt.anchoredPosition = new Vector2(12f, 0f);
            var icon = UIBuild.Image("Icon", frame.transform, Color.white);
            icon.sprite = ItemDB.Icon(rec.result);
            icon.preserveAspect = true;
            UIBuild.Stretch(icon.rectTransform, new Vector2(12f, 12f), new Vector2(-12f, -12f));

            var name = UIBuild.Text("Name", row.transform, null, 24, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.UpperLeft);
            name.text = ItemDB.Name(rec.result);
            UIBuild.Stretch(name.rectTransform, new Vector2(98f, 48f), new Vector2(-150f, -12f));

            var cost = UIBuild.BodyText("Cost", row.transform, 19, new Color(0.9f, 0.88f, 0.82f), TextAnchor.LowerLeft);
            cost.supportRichText = true;
            UIBuild.Stretch(cost.rectTransform, new Vector2(98f, 10f), new Vector2(-150f, -44f));
            recipeCost[i] = cost;

            var btnImg = UIBuild.Panel("Craft", row.transform, "button_normal");
            btnImg.raycastTarget = true;
            var brt = btnImg.rectTransform;
            brt.anchorMin = brt.anchorMax = new Vector2(1f, 0.5f);
            brt.pivot = new Vector2(1f, 0.5f);
            brt.sizeDelta = new Vector2(128f, 60f);
            brt.anchoredPosition = new Vector2(-12f, 0f);
            var btn = btnImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            var captured = rec;
            btn.onClick.AddListener(() => DoCraft(captured));
            recipeButtons[i] = btn;
            var bl = UIBuild.Text("Label", btnImg.transform, null, 19, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
            bl.gameObject.AddComponent<Shadow>().effectColor = new Color(0.25f, 0.1f, 0.05f, 1f);
            UIBuild.Stretch(bl.rectTransform, new Vector2(0f, 4f), Vector2.zero);
            recipeButtonLabels[i] = bl;
        }

        var hint = UIBuild.BodyText("Hint", win.transform, 22, new Color(0.95f, 0.9f, 0.8f), TextAnchor.MiddleCenter);
        var hrt = hint.rectTransform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0f);
        hrt.pivot = new Vector2(0.5f, 0f);
        hrt.sizeDelta = new Vector2(w - 40f, 40f);
        hrt.anchoredPosition = new Vector2(0f, 28f);
        hint.text = "[I] kapat   ·   Balta ve kazmayı alttaki slotlara sürükle, seçip elinde tut   ·   Kürkü karakterine sürükle, giy";

        MenuUI.EnsureEventSystem();
        Bag.Changed += Refresh;
        Inventory.Changed += Refresh;
        Refresh();
        window.SetActive(false);
    }

    void Header(Transform parent, string text, float x, float width)
    {
        var t = UIBuild.Text("Title_" + text, parent, null, 40, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
        t.text = text;
        t.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0f, 1f);
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(width, 60f);
        rt.anchoredPosition = new Vector2(x, -30f);
    }

    void OnDestroy()
    {
        Bag.Changed -= Refresh;
        Inventory.Changed -= Refresh;
        UIBlock.InventoryOpen = false;
    }

    // Sol üst: karakter önizlemesi ve giysi yuvası
    void BuildCharacter(Transform win, float x, float top)
    {
        float pw = CharW - 30f, ph = 230f;
        var frame = UIBuild.Panel("CharFrame", win, "inventory_cell");
        var frt = frame.rectTransform;
        frt.anchorMin = frt.anchorMax = new Vector2(0.5f, 0.5f);
        frt.sizeDelta = new Vector2(pw, ph);
        frt.anchoredPosition = new Vector2(x, top - ph / 2f);
        portrait = UIBuild.Image("Portrait", frame.transform, Color.white);
        portrait.preserveAspect = true;
        UIBuild.Stretch(portrait.rectTransform, new Vector2(30f, 24f), new Vector2(-30f, -24f));
        coatBadge = UIBuild.Image("CoatBadge", frame.transform, Color.white);
        coatBadge.preserveAspect = true;
        var brt = coatBadge.rectTransform;
        brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(1f, 0f);
        brt.sizeDelta = new Vector2(56f, 56f);
        brt.anchoredPosition = new Vector2(-10f, 10f);

        float sy = top - ph - 20f - Cell / 2f;
        var slot = UIBuild.Panel("ArmorSlot", win, "inventory_cell");
        slot.raycastTarget = true;
        var srt = slot.rectTransform;
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
        srt.sizeDelta = new Vector2(Cell, Cell);
        srt.anchoredPosition = new Vector2(x - pw / 2f + Cell / 2f, sy);
        armorIcon = UIBuild.Image("Icon", slot.transform, Color.white);
        armorIcon.preserveAspect = true;
        UIBuild.Stretch(armorIcon.rectTransform, new Vector2(16f, 16f), new Vector2(-16f, -16f));
        var drag = slot.gameObject.AddComponent<ItemDrag>();
        drag.place = ItemPlace.Armor;
        drag.getId = () => GameState.Armor ?? "";
        drag.getIcon = () => string.IsNullOrEmpty(GameState.Armor) ? null : ItemDB.Icon(GameState.Armor);

        var label = UIBuild.BodyText("ArmorLabel", win, 22, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleLeft);
        label.supportRichText = true;
        label.text = "GİYSİ\n<size=16><color=#d8cfc0>Kürk montu\nburaya sürükle</color></size>";
        var lrt = label.rectTransform;
        lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(pw - Cell - 12f, Cell);
        lrt.anchoredPosition = new Vector2(x + Cell / 2f + 6f, sy);
    }

    void UpdateCharacter()
    {
        if (portrait == null) return;
        if (playerSr == null)
        {
            var pl = GameObject.FindGameObjectWithTag("Player");
            if (pl != null) playerSr = pl.GetComponent<SpriteRenderer>();
        }
        portrait.enabled = playerSr != null && playerSr.sprite != null;
        if (portrait.enabled) portrait.sprite = playerSr.sprite;
        bool coat = !string.IsNullOrEmpty(GameState.Armor);
        portrait.color = coat ? new Color(1f, 0.92f, 0.82f) : Color.white;
        coatBadge.enabled = coat;
        armorIcon.enabled = coat;
        if (coat) { coatBadge.sprite = ItemDB.Icon(GameState.Armor); armorIcon.sprite = coatBadge.sprite; }
    }

    void Update()
    {
        if (window != null && window.activeSelf) UpdateCharacter();
        if (Time.timeScale == 0f && !UIBlock.InventoryOpen) return;
        if (Input.GetKeyDown(Keybinds.Inventory) || Input.GetKeyDown(KeyCode.Tab)) Toggle(!window.activeSelf);
        else if (window.activeSelf && Input.GetKeyDown(KeyCode.Escape)) { UIBlock.EscFrame = Time.frameCount; Toggle(false); }
    }

    public void Toggle(bool on)
    {
        if (on && UIBlock.BuildOpen) return;
        window.SetActive(on);
        UIBlock.InventoryOpen = on;
        Time.timeScale = on ? 0f : 1f;   // çanta açıkken oyun durur
        if (on) Refresh();
    }

    void DoCraft(Recipes.Recipe r)
    {
        if (Recipes.Craft(r))
        {
            GameAudio.Shoot();
            string how = Inventory.IsTool(r.result) ? " Kullanmak için alttaki bir slota sürükle." : Inventory.IsWearable(r.result) ? " Giymek için karakterine sürükle." : "";
            Notice.Show(ItemDB.Name(r.result) + " üretildi! " + r.desc + how, 3.5f);
        }
    }

    void Refresh()
    {
        if (icons == null) return;
        shown.Clear();
        foreach (var id in Bag.Items) if (!Inventory.Placed(id)) shown.Add(id);
        var items = shown;
        for (int i = 0; i < icons.Length; i++)
        {
            bool has = i < items.Count;
            icons[i].enabled = has;
            counts[i].text = "";
            if (!has) continue;
            icons[i].sprite = ItemDB.Icon(items[i]);
            int n = Bag.Count(items[i]);
            counts[i].text = n > 1 ? n.ToString() : "";
        }
        var recipes = Recipes.All;
        for (int i = 0; i < recipes.Length; i++)
        {
            string why;
            bool ok = Recipes.CanCraft(recipes[i], out why);
            recipeCost[i].text = why == "Zaten var" ? recipes[i].desc + "  <color=#b8f0a0>Çantanda var</color>" : recipes[i].desc + "  " + ItemDB.CostText(recipes[i].cost, true);
            recipeButtons[i].interactable = ok;
            recipeButtonLabels[i].text = ok ? "ÜRET" : (why == "Zaten var" ? "VAR" : "ÜRET");
            recipeButtons[i].GetComponent<Image>().color = ok ? Color.white : new Color(0.6f, 0.6f, 0.6f, 1f);
        }
    }
}
