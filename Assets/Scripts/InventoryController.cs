using UnityEngine;
using UnityEngine.UI;

public class InventoryController : MonoBehaviour
{
    public static InventoryController Instance;

    [Header("Görseller (Theme Wood)")]
    public Sprite cellSprite;
    public Sprite selectedSprite;
    public Font font;

    [Header("Düzen")]
    public int slotCount = 4;
    public float slotSize = 76f;
    public float spacing = 8f;
    public float bottomMargin = 16f;
    public int maxArrowStack = 20;
    public bool infiniteArrows = true;

    [Header("Eldeki Silah")]
    public GameObject weaponPivot;

    [Header("Eşya Tanıma")]
    public Sprite bowSprite;
    public Sprite arrowSprite;

    Sprite[] items;
    int[] counts;
    Image[] frames;
    Image[] icons;
    Text[] countTexts;
    float[] pop;
    int selected;

    void Awake()
    {
        Instance = this;
        // Yay ve ok resimleri sahnede ters bağlanmışsa düzelt (yay eline gelmiyordu)
        if (bowSprite != null && arrowSprite != null && bowSprite.texture.name == "Arrow" && arrowSprite.texture.name != "Arrow")
        {
            var t = bowSprite; bowSprite = arrowSprite; arrowSprite = t;
        }
        slotCount = Mathf.Max(slotCount, 6);   // silah + aletler için 6 hızlı slot
        items = new Sprite[slotCount];
        counts = new int[slotCount];
        pop = new float[slotCount];
    }

    // Sahne değişirken envanteri GameState'e yaz
    public void SaveTo()
    {
        GameState.Inventory = (Sprite[])items.Clone();
        GameState.InventoryCounts = (int[])counts.Clone();
        GameState.InventorySelected = selected;
    }

    void RestoreFromState()
    {
        if (GameState.Inventory == null && GameState.InventoryKeys != null)
        {
            // Diskten yüklenen kayıt: anahtarları sprite'a çevir
            var keys = GameState.InventoryKeys;
            GameState.Inventory = new Sprite[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i];
                if (string.IsNullOrEmpty(k)) continue;
                GameState.Inventory[i] = k == "bow" ? bowSprite : k == "arrow" ? arrowSprite : Resources.Load<Sprite>("Items/" + k);
            }
            GameState.InventoryKeys = null;
        }
        if (GameState.Inventory == null) return;
        for (int i = 0; i < slotCount && i < GameState.Inventory.Length; i++)
        {
            items[i] = GameState.Inventory[i];
            counts[i] = GameState.InventoryCounts != null && i < GameState.InventoryCounts.Length ? GameState.InventoryCounts[i] : 1;
        }
        selected = Mathf.Clamp(GameState.InventorySelected, 0, slotCount - 1);
    }

    void Start()
    {
        RestoreFromState();
        BuildUI();
        for (int i = 0; i < slotCount; i++) RefreshSlot(i);
        UpdateEquippedItem();
    }

    void BuildUI()
    {
        var canvas = UIBuild.GetCanvas();
        var bar = UIBuild.Rect("Hotbar_Runtime", canvas.transform);
        bar.SetAsFirstSibling();
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.anchoredPosition = new Vector2(0f, bottomMargin);
        bar.sizeDelta = new Vector2(slotCount * slotSize + (slotCount - 1) * spacing, slotSize);

        frames = new Image[slotCount];
        icons = new Image[slotCount];
        countTexts = new Text[slotCount];

        for (int i = 0; i < slotCount; i++)
        {
            var frame = UIBuild.Image("Slot" + (i + 1), bar, Color.white);
            frames[i] = frame;
            frame.raycastTarget = true;
            int si = i;
            var drag = frame.gameObject.AddComponent<ItemDrag>();
            drag.place = ItemPlace.Hotbar;
            drag.index = si;
            drag.getId = () => KeyOf(items[si]);
            drag.getIcon = () => icons[si].sprite;
            var frt = frame.rectTransform;
            frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f);
            frt.pivot = new Vector2(0f, 0.5f);
            frt.sizeDelta = new Vector2(slotSize, slotSize);
            frt.anchoredPosition = new Vector2(i * (slotSize + spacing), 0f);

            var icon = UIBuild.Image("Icon", frame.transform, Color.white);
            icon.preserveAspect = true;
            icons[i] = icon;
            UIBuild.Stretch(icon.rectTransform, new Vector2(12f, 12f), new Vector2(-12f, -12f));

            var key = UIBuild.Text("Key", frame.transform, font, 16, FontStyle.Bold, new Color(1f, 1f, 1f, 0.85f), TextAnchor.UpperLeft);
            key.text = (i + 1).ToString();
            key.gameObject.AddComponent<Shadow>();
            UIBuild.Stretch(key.rectTransform, new Vector2(6f, 4f), new Vector2(-4f, -4f));

            var ct = UIBuild.Text("Count", frame.transform, font, 22, FontStyle.Bold, Color.white, TextAnchor.LowerRight);
            ct.gameObject.AddComponent<Outline>().effectColor = Color.black;
            UIBuild.Stretch(ct.rectTransform, new Vector2(4f, 4f), new Vector2(-8f, -4f));
            countTexts[i] = ct;
        }
    }

    void Update()
    {
        HandleInput();
        AnimateSlots();
    }

    void HandleInput()
    {
        // Market/pause açıkken tekerlek market listesini kaydırır, slot değişmesin.
        if (Time.timeScale == 0f) return;
        if (UIBlock.Active) return;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll > 0f) SelectSlot((selected - 1 + slotCount) % slotCount);
        else if (scroll < 0f) SelectSlot((selected + 1) % slotCount);

        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectSlot(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SelectSlot(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SelectSlot(2);
        if (Input.GetKeyDown(KeyCode.Alpha4)) SelectSlot(3);
        if (Input.GetKeyDown(KeyCode.Alpha5)) SelectSlot(4);
        if (Input.GetKeyDown(KeyCode.Alpha6)) SelectSlot(5);
    }

    void AnimateSlots()
    {
        if (frames == null) return;
        for (int i = 0; i < slotCount; i++)
        {
            float target = i == selected ? 1.12f : 1f;
            float s = Mathf.Lerp(frames[i].rectTransform.localScale.x, target, 15f * Time.unscaledDeltaTime);
            frames[i].rectTransform.localScale = new Vector3(s, s, 1f);

            if (pop[i] > 0f)
            {
                pop[i] = Mathf.Max(0f, pop[i] - Time.unscaledDeltaTime * 4f);
                float p = 1f + 0.5f * Mathf.Sin(pop[i] * Mathf.PI);
                icons[i].rectTransform.localScale = new Vector3(p, p, 1f);
            }
        }
    }

    void SelectSlot(int index)
    {
        if (index < 0 || index >= slotCount) return;
        selected = index;
        for (int i = 0; i < slotCount; i++) RefreshSlot(i);
        UpdateEquippedItem();
    }

    void RefreshSlot(int i)
    {
        if (frames == null) return;

        var frame = frames[i];
        bool sel = i == selected;
        Sprite bg = sel ? selectedSprite : cellSprite;
        frame.sprite = bg;
        if (bg != null) bg.texture.filterMode = FilterMode.Point;
        frame.color = bg != null ? Color.white : (sel ? new Color(1f, 0.9f, 0.2f, 0.9f) : new Color(0.2f, 0.2f, 0.2f, 0.7f));

        bool has = items[i] != null;
        icons[i].enabled = has;
        if (has)
        {
            items[i].texture.filterMode = FilterMode.Point;
            icons[i].sprite = items[i] == bowSprite ? PlayerClass.WeaponIcon(items[i]) : items[i];   // silah eşyası sınıfa göre görünür
        }

        bool isArrow = has && items[i] == arrowSprite && !infiniteArrows;
        countTexts[i].text = isArrow ? counts[i].ToString() : "";
    }

    void UpdateEquippedItem()
    {
        if (weaponPivot == null) return;
        Sprite held = items[selected];
        weaponPivot.SetActive(held != null && held == bowSprite);
    }

    public bool AddItem(Sprite itemSprite)
    {
        if (itemSprite == arrowSprite)
        {
            for (int i = 0; i < slotCount; i++)
            {
                if (items[i] == arrowSprite && counts[i] < maxArrowStack)
                {
                    counts[i]++;
                    pop[i] = 1f;
                    RefreshSlot(i);
                    return true;
                }
            }
        }

        for (int i = 0; i < slotCount; i++)
        {
            if (items[i] == null)
            {
                items[i] = itemSprite;
                counts[i] = 1;
                pop[i] = 1f;
                RefreshSlot(i);
                // Yay alınınca doğrudan ele geçsin
                if (itemSprite == bowSprite) SelectSlot(i);
                else UpdateEquippedItem();
                return true;
            }
        }

        Debug.Log("Envanter dolu!");
        return false;
    }

    // ---------------- Alet / sürükle-bırak ----------------
    public static string KeyOf(Sprite s)
    {
        if (s == null) return "";
        var inv = Instance;
        if (inv != null && s == inv.bowSprite) return "bow";
        if (inv != null && s == inv.arrowSprite) return "arrow";
        return s.name;
    }

    // Elde tutulan alet (seçili slottaki balta/kazma), yoksa ""
    public static string HeldTool
    {
        get
        {
            var inv = Instance;
            if (inv == null || inv.items == null) return "";
            string k = KeyOf(inv.items[inv.selected]);
            return Inventory.IsTool(k) ? k : "";
        }
    }

    // "axe" sorulursa demir balta da sayılır
    public static bool Holding(string tool)
    {
        string h = HeldTool;
        return h != "" && (h == tool || h == "iron_" + tool);
    }

    public bool InHotbar(string id)
    {
        for (int i = 0; i < slotCount; i++) if (items[i] != null && KeyOf(items[i]) == id) return true;
        return false;
    }

    public bool SwapSlots(int a, int b)
    {
        if (a == b) return false;
        var s = items[a]; items[a] = items[b]; items[b] = s;
        int c = counts[a]; counts[a] = counts[b]; counts[b] = c;
        for (int i = 0; i < slotCount; i++) RefreshSlot(i);
        UpdateEquippedItem();
        return true;
    }

    public bool PlaceTool(int slot, string id)
    {
        if (items[slot] != null && !Inventory.IsTool(KeyOf(items[slot])))
        {
            Notice.Show("Bu slotta silahın var. Aleti boş bir slota bırak.", 2.5f);
            return false;
        }
        for (int i = 0; i < slotCount; i++) if (i != slot && items[i] != null && KeyOf(items[i]) == id) { items[i] = null; counts[i] = 0; }
        items[slot] = ItemDB.Icon(id);
        counts[slot] = 1;
        pop[slot] = 1f;
        for (int i = 0; i < slotCount; i++) RefreshSlot(i);
        UpdateEquippedItem();
        return true;
    }

    public bool ClearSlot(int slot)
    {
        items[slot] = null;
        counts[slot] = 0;
        RefreshSlot(slot);
        UpdateEquippedItem();
        return true;
    }

    // Eldeki alet karakterin elinde görünsün
    Transform playerT;
    SpriteRenderer playerSr, heldSr;
    string heldKey;

    void LateUpdate()
    {
        if (playerT == null)
        {
            var pl = GameObject.FindGameObjectWithTag("Player");
            if (pl == null) return;
            playerT = pl.transform;
            playerSr = pl.GetComponent<SpriteRenderer>();
        }
        if (heldSr == null)
        {
            var go = new GameObject("HeldTool");
            go.transform.SetParent(playerT, false);
            heldSr = go.AddComponent<SpriteRenderer>();
        }
        string h = HeldTool;
        var swing = playerT.GetComponent<ToolSwing>();
        bool show = h != "" && (swing == null || !swing.Active);
        heldSr.enabled = show;
        if (!show) return;
        if (heldKey != h) { heldKey = h; heldSr.sprite = ItemDB.Icon(h); }
        bool left = playerSr != null && playerSr.flipX;
        heldSr.flipX = left;
        heldSr.transform.localPosition = new Vector3(left ? -0.24f : 0.24f, -0.2f, 0f);
        heldSr.transform.localScale = Vector3.one * 0.6f;
        if (playerSr != null) { heldSr.sortingLayerID = playerSr.sortingLayerID; heldSr.sortingOrder = playerSr.sortingOrder + 1; }
    }

    public bool HasBow()
    {
        for (int i = 0; i < slotCount; i++)
            if (items[i] != null && items[i] == bowSprite) return true;
        return false;
    }

    public bool HasArrow()
    {
        // Sınırsız ok açıkken yay tek başına yeter: yayı alan hemen ok atabilir
        if (infiniteArrows) return true;
        for (int i = 0; i < slotCount; i++)
            if (items[i] != null && items[i] == arrowSprite) return true;
        return false;
    }

    public bool ConsumeArrow()
    {
        if (infiniteArrows) return true;
        for (int i = 0; i < slotCount; i++)
        {
            if (items[i] != null && items[i] == arrowSprite)
            {
                counts[i]--;
                if (counts[i] <= 0)
                {
                    items[i] = null;
                    counts[i] = 0;
                }
                pop[i] = 0.6f;
                RefreshSlot(i);
                UpdateEquippedItem();
                return true;
            }
        }
        return false;
    }
}
