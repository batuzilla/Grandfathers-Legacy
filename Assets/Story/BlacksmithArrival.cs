using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// İkinci dalga bitince (Tüccar Dayı geldiyse) Demirci Usta gelir, oyuncuyla konuşur,
// doğudaki köy meydanına demirhanesini kurar. Sonraki girişlerde demirhane yerinde durur.
// Metinler yapay zekayla yazıldı (oyun sonunda yapılacak listeye girecek).
public class BlacksmithArrival : MonoBehaviour
{
    public DialogueUI dialogue;
    public WaveSpawner spawner;
    public Texture2D smithSheet;
    public Sprite smithFace;
    public Sprite playerFace;
    public string smithName = "Demirci Usta";
    public string playerName = "Ben";
    public int afterWave = 2;
    public Vector2 forgePos = new Vector2(38.53f, 6.2f);

    [System.Serializable]
    public class Line { public bool smith = true; [TextArea(2, 4)] public string text; }

    public Line[] arrivalLines =
    {
        new Line { smith = true,  text = "Hey evlat! Tüccar Dayı \"bu taraflarda iyi demir var\" dedi, ben de örsümü sırtladım geldim." },
        new Line { smith = false, text = "Hoş geldin usta. Sen kimsin?" },
        new Line { smith = true,  text = "Bana Demirci Usta derler. Dedeni de tanırdım; kılıcını ben dövmüştüm." },
        new Line { smith = true,  text = "Doğudaki köy meydanına demirhanemi kuruyorum. Batıdaki taş ocağından demir getir, silahını adam edelim!" },
        new Line { smith = false, text = "Anlaştık usta, demiri bulurum." },
    };

    void Start()
    {
        if (spawner == null) spawner = FindFirstObjectByType<WaveSpawner>();
        if (GameState.SmithArrived) { Forge.Build(forgePos, smithSheet, smithFace); return; }
        if (spawner != null) spawner.OnWaveEnded += OnWaveEnded;
    }

    void OnDestroy() { if (spawner != null) spawner.OnWaveEnded -= OnWaveEnded; }

    void OnWaveEnded()
    {
        if (GameState.SmithArrived || !GameState.MerchantArrived || spawner.WaveNumber < afterWave) return;
        spawner.OnWaveEnded -= OnWaveEnded;
        StartCoroutine(Arrive());
    }

    IEnumerator Arrive()
    {
        if (spawner != null) spawner.HoldWaves = true;
        yield return new WaitForSeconds(4f);
        while (DialogueUI.Showing) yield return null;

        var playerGo = GameObject.FindGameObjectWithTag("Player");
        var controller = playerGo != null ? playerGo.GetComponent<PlayerController>() : null;
        var shooter = playerGo != null ? playerGo.GetComponent<BowShooter>() : null;
        var body = playerGo != null ? playerGo.GetComponent<Rigidbody2D>() : null;
        var animator = playerGo != null ? playerGo.GetComponent<Animator>() : null;
        /* diyalogda oyuncu yürüyebilir */
        if (shooter != null) shooter.enabled = false;
        if (body != null) body.linearVelocity = Vector2.zero;
        if (animator != null) animator.SetFloat("Speed", 0f);

        Vector2 pp = playerGo != null ? (Vector2)playerGo.transform.position : Vector2.zero;
        var smith = Forge.CreateNpc(pp + new Vector2(9f, 0f), smithSheet);
        yield return Walk(smith, pp + new Vector2(1.5f, 0f), 2.4f);

        foreach (var l in arrivalLines)
            yield return dialogue.ShowLine(l.smith ? smithName : playerName, l.smith ? smithFace : playerFace, l.text);
        dialogue.Hide();

        if (controller != null) controller.enabled = true;
        if (shooter != null) shooter.enabled = true;
        if (spawner != null) spawner.HoldWaves = false;

        Forge.Build(forgePos, smithSheet, smithFace);
        GameState.SmithArrived = true;
        Notice.Show("Demirci Usta doğudaki köy meydanına demirhanesini kurdu. Demir getir, silahını geliştir!");

        // usta doğuya yürüyüp gözden kaybolur
        yield return Walk(smith, (Vector2)smith.position + new Vector2(12f, 0f), 2.6f);
        if (smith != null) Destroy(smith.gameObject);
    }

    IEnumerator Walk(Transform t, Vector2 to, float speed)
    {
        while (t != null && Vector2.Distance(t.position, to) > 0.05f)
        {
            t.position = Vector2.MoveTowards(t.position, to, speed * Time.deltaTime);
            yield return null;
        }
    }
}

// Demirhane: bina + örs + usta. Yanında [E] ile silah geliştirme penceresi açılır.
public class Forge : MonoBehaviour
{
    public static Transform CreateNpc(Vector2 pos, Texture2D sheet)
    {
        var go = new GameObject("DemirciUsta");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 2;
        var a = go.AddComponent<DirectionalSheetAnimator>();
        a.sheet = sheet;
        a.downColumn = 0; a.upColumn = 1; a.leftColumn = 2; a.rightColumn = 3;
        a.walkFrames = 4;
        return go.transform;
    }

    public static Forge Build(Vector2 pos, Texture2D sheet, Sprite face)
    {
        var existing = FindFirstObjectByType<Forge>();
        if (existing != null) return existing;

        var root = new GameObject("Demirhane");
        root.transform.position = pos;
        var f = root.AddComponent<Forge>();
        f.face = face;

        var house = new GameObject("Bina");
        house.transform.SetParent(root.transform, false);
        var hsr = house.AddComponent<SpriteRenderer>();
        hsr.sprite = Resources.Load<Sprite>("Build/Forge");
        BuildingParts.Obstacle(house);
        house.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 2;
        var col = house.AddComponent<BoxCollider2D>();
        col.size = new Vector2(3.8f, 2f);
        col.offset = new Vector2(0f, -0.4f);

        var anvil = new GameObject("Ors");
        anvil.transform.SetParent(root.transform, false);
        anvil.transform.localPosition = new Vector3(2.4f, -1.6f, 0f);
        var asr = anvil.AddComponent<SpriteRenderer>();
        asr.sprite = Resources.Load<Sprite>("Build/Anvil");
        asr.sortingOrder = 2;
        var acol = anvil.AddComponent<BoxCollider2D>();
        acol.size = new Vector2(0.8f, 0.4f);
        acol.offset = new Vector2(0f, -0.2f);

        var npc = CreateNpc(pos + new Vector2(1.1f, -2.1f), sheet);
        npc.SetParent(root.transform, true);
        f.npc = npc;

        Pathfinder.Rebuild();
        return f;
    }

    Sprite face;
    Transform npc, player;
    Camera cam;
    Text prompt;
    GameObject window;
    Text title, body;
    Image icon;
    Button upgradeBtn;
    Text upgradeLabel;
    float hammerAt, smokeAt;

    Vector2 Spot => npc != null ? (Vector2)npc.position : (Vector2)transform.position;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;
        var canvas = UIBuild.GetCanvas();
        prompt = UIBuild.BodyText("ForgePrompt", canvas.transform, 22, Color.white, TextAnchor.MiddleCenter);
        prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
        prompt.gameObject.AddComponent<Outline>().effectColor = Color.black;
        prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = Vector2.zero;
        prompt.rectTransform.sizeDelta = new Vector2(500f, 36f);
        prompt.text = "[E] Demirci Usta";
        prompt.enabled = false;
        BuildWindow(canvas);
    }

    void BuildWindow(Canvas canvas)
    {
        window = UIBuild.Panel("ForgeWindow", canvas.transform).gameObject;
        var rt = (RectTransform)window.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(620f, 420f);
        rt.anchoredPosition = Vector2.zero;

        title = UIBuild.Text("Title", window.transform, UIBuild.DefaultFont, 34, FontStyle.Normal, new Color(1f, 0.85f, 0.5f), TextAnchor.UpperCenter);
        UIBuild.Stretch(title.rectTransform, new Vector2(20f, 20f), new Vector2(-20f, -24f));
        title.text = "DEMİRHANE";

        var iconBg = UIBuild.Image("IconBg", window.transform, new Color(0f, 0f, 0f, 0.35f));
        var irt = iconBg.rectTransform;
        irt.anchorMin = irt.anchorMax = new Vector2(0f, 1f);
        irt.pivot = new Vector2(0f, 1f);
        irt.anchoredPosition = new Vector2(40f, -90f);
        irt.sizeDelta = new Vector2(130f, 130f);
        icon = UIBuild.Image("Icon", iconBg.transform, Color.white);
        icon.preserveAspect = true;
        UIBuild.Stretch(icon.rectTransform, new Vector2(18f, 18f), new Vector2(-18f, -18f));

        body = UIBuild.BodyText("Body", window.transform, 22, Color.white, TextAnchor.UpperLeft);
        body.supportRichText = true;
        var brt = body.rectTransform;
        brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 1f);
        brt.offsetMin = new Vector2(195f, 110f); brt.offsetMax = new Vector2(-30f, -90f);

        upgradeBtn = MenuUI.MakeButton("GELİŞTİR", window.transform, UIBuild.DefaultFont, new Vector2(260f, 60f), new Vector2(-150f, -150f), DoUpgrade);
        upgradeLabel = upgradeBtn.GetComponentInChildren<Text>();
        MenuUI.MakeButton("KAPAT", window.transform, UIBuild.DefaultFont, new Vector2(200f, 60f), new Vector2(170f, -150f), () => SetOpen(false));
        window.SetActive(false);
    }

    void SetOpen(bool on)
    {
        if (window == null) return;
        window.SetActive(on);
        UIBlock.SmithOpen = on;
        if (on) Refresh();
    }

    void Refresh()
    {
        var c = PlayerClass.Current;
        var cur = WeaponTier.Current(c);
        var next = WeaponTier.Next(c);
        Sprite s = PlayerClass.UsesBow ? Resources.Load<Sprite>("Weapons/" + cur.sprite) : WeaponTier.Icon(c);
        icon.sprite = s;
        icon.color = cur.tint;
        icon.enabled = s != null;

        var sb = new System.Text.StringBuilder();
        sb.Append("<color=#ffd890>Elindeki:</color> ").Append(cur.name).Append("  (Seviye ").Append(WeaponTier.Tier + 1).Append("/3)\n");
        if (next != null)
        {
            var cost = WeaponTier.CostFor(WeaponTier.Tier + 1);
            sb.Append("\n<color=#ffd890>Sonraki:</color> ").Append(next.name).Append('\n');
            sb.Append("<size=19>").Append(next.desc).Append("</size>\n\n");
            sb.Append("Gereken: ").Append(ItemDB.CostText(cost, true));
            upgradeBtn.interactable = Bag.Has(cost);
            if (upgradeLabel != null) upgradeLabel.text = "GELİŞTİR";
        }
        else
        {
            sb.Append("\nDemirci Usta: \"Bundan iyisini ben de dövemem evlat!\"");
            upgradeBtn.interactable = false;
            if (upgradeLabel != null) upgradeLabel.text = "EN İYİSİ";
        }
        body.text = sb.ToString();
    }

    void DoUpgrade()
    {
        if (!WeaponTier.Upgrade()) { Refresh(); return; }
        GameFx.Shake(0.1f);
        GameFx.HitSpark((Vector2)transform.position + new Vector2(2.4f, -1.4f), 0.6f);
        Sfx.Play("anvil", 1f, 0.9f);
        Sfx.Play("upgrade", 0.8f);
        Notice.Show("Yeni silah: " + WeaponTier.Current(PlayerClass.Current).name + "!");
        var inv = InventoryController.Instance;
        if (inv != null) inv.SendMessage("Refresh", SendMessageOptions.DontRequireReceiver);
        Refresh();
    }

    void Update()
    {
        // örs sesi/kıvılcım ve baca dumanı: canlı görünsün
        if (Time.time >= hammerAt)
        {
            hammerAt = Time.time + Random.Range(1.2f, 2.2f);
            GameFx.HitSpark((Vector2)transform.position + new Vector2(2.4f, -1.35f), 0.25f);
            Sfx.PlayAt("anvil", (Vector2)transform.position + new Vector2(2.4f, -1.35f), 10f, 0.45f, Random.Range(0.95f, 1.1f));
        }
        if (Time.time >= smokeAt)
        {
            smokeAt = Time.time + Random.Range(1.5f, 2.5f);
            GameFx.Smoke((Vector2)transform.position + new Vector2(-1.2f, 1.7f), 0.5f);
        }

        if (prompt == null || player == null) return;
        bool near = Vector2.Distance(player.position, Spot) < 2.2f;

        if (window.activeSelf)
        {
            prompt.enabled = false;
            if (Input.GetKeyDown(KeyCode.Escape)) { UIBlock.EscFrame = Time.frameCount; SetOpen(false); }
            else if (Input.GetKeyDown(Keybinds.Interact) || !near) SetOpen(false);
            else if (Time.frameCount % 15 == 0) Refresh();
            return;
        }

        bool can = near && Time.timeScale > 0f && !UIBlock.Active && !DialogueUI.Showing;
        prompt.enabled = can;
        if (!can) return;
        Vector2 sp = cam.WorldToScreenPoint(Spot + Vector2.up * 1.1f);
        float scale = prompt.canvas != null ? prompt.canvas.scaleFactor : 1f;
        prompt.rectTransform.anchoredPosition = sp / scale;
        if (Input.GetKeyDown(Keybinds.Interact)) SetOpen(true);
    }

    void OnDestroy() { UIBlock.SmithOpen = false; }
}
