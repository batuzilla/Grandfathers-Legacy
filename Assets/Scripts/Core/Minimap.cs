using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Mini harita (sağ alt) + [M] ile tam harita. Her oyun sahnesine kendiliğinden eklenir.
// Ayrı bir kamera sahneyi yukarıdan RenderTexture'a çizer; üstüne oyuncu, düşman, NPC, sandık, yuva ve bölge adları işaretlenir.
public class Minimap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (s.name == "Splash" || s.name == "MainMenu" || FindFirstObjectByType<Minimap>() != null) return;
        new GameObject("Minimap").AddComponent<Minimap>();
    }

    public static bool FullOpen { get; private set; }
    public const int OverlayLayer = 30;
    static readonly string[] OverlayNames = { "Rays", "FogA", "FogB", "NightMist", "Mote", "Sparkle", "Footprint" };
    float nextTag;

    const float MiniSize = 230f, MiniRange = 16f;
    Camera miniCam, fullCam;
    RenderTexture miniRt, fullRt;
    RectTransform miniRoot, fullRoot, miniDots, fullDots;
    Image playerArrowMini, playerArrowFull;
    Transform player;
    Bounds world;
    readonly List<Image> pool = new List<Image>();
    readonly List<Text> labels = new List<Text>();
    int used;
    float nextFull;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        world = WorldBounds();
        BuildCams();
        BuildUi();
        FullOpen = false;
    }

    static Bounds WorldBounds()
    {
        var cb = GameObject.Find("CameraBounds");
        var col = cb != null ? cb.GetComponent<Collider2D>() : null;
        if (col != null) return col.bounds;
        return new Bounds(Vector3.zero, new Vector3(100f, 80f, 1f));
    }

    void BuildCams()
    {
        miniRt = new RenderTexture(256, 256, 16) { filterMode = FilterMode.Point };
        miniCam = MakeCam("MinimapCam", miniRt, MiniRange);
        float aspect = world.size.x / Mathf.Max(1f, world.size.y);
        int fh = 512, fw = Mathf.RoundToInt(fh * aspect);
        fullRt = new RenderTexture(Mathf.Clamp(fw, 256, 1024), fh, 16) { filterMode = FilterMode.Point };
        fullCam = MakeCam("FullmapCam", fullRt, world.size.y * 0.5f);
        fullCam.transform.position = new Vector3(world.center.x, world.center.y, -50f);
        fullCam.enabled = false;
    }

    static Camera MakeCam(string name, RenderTexture rt, float size)
    {
        var go = new GameObject(name);
        var c = go.AddComponent<Camera>();
        c.orthographic = true;
        c.orthographicSize = size;
        c.targetTexture = rt;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
        c.depth = -10;
        c.cullingMask = ~(1 << OverlayLayer);   // güneş huzmesi, sis, yağış haritada görünmesin
        return c;
    }

    void BuildUi()
    {
        var canvas = UIBuild.GetCanvas();
        // Mini harita: sağ alt, çerçeveli
        var frame = UIBuild.Panel("MinimapFrame", canvas.transform, "nine_path_bg");
        miniRoot = frame.rectTransform;
        miniRoot.anchorMin = miniRoot.anchorMax = miniRoot.pivot = new Vector2(1f, 0f);
        miniRoot.anchoredPosition = new Vector2(-20f, 20f);
        miniRoot.sizeDelta = new Vector2(MiniSize + 24f, MiniSize + 24f);
        var raw = new GameObject("Map", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        raw.transform.SetParent(frame.transform, false);
        raw.texture = miniRt;
        raw.raycastTarget = false;
        UIBuild.Stretch(raw.rectTransform, new Vector2(12f, 12f), new Vector2(-12f, -12f));
        miniDots = UIBuild.Rect("Dots", raw.transform);
        UIBuild.Stretch(miniDots, Vector2.zero, Vector2.zero);
        playerArrowMini = Dot(miniDots, new Color(1f, 0.95f, 0.4f), 9f);
        var hint = UIBuild.BodyText("Hint", frame.transform, 16, new Color(1f, 1f, 1f, 0.7f), TextAnchor.UpperRight);
        hint.text = "[M] harita";
        var hrt = hint.rectTransform;
        hrt.anchorMin = hrt.anchorMax = hrt.pivot = new Vector2(1f, 1f);
        hrt.anchoredPosition = new Vector2(-14f, 22f);
        hrt.sizeDelta = new Vector2(200f, 22f);

        // Tam harita: ortada büyük pencere
        var bg = UIBuild.Image("FullmapShade", canvas.transform, new Color(0f, 0f, 0f, 0.7f));
        UIBuild.Stretch(bg.rectTransform, Vector2.zero, Vector2.zero);
        bg.raycastTarget = true;
        fullRoot = bg.rectTransform;
        var win = UIBuild.Panel("FullmapWindow", bg.transform, "nine_path_bg");
        float aspect = world.size.x / Mathf.Max(1f, world.size.y);
        float h = 860f, w = Mathf.Min(1700f, h * aspect);
        h = w / aspect;
        win.rectTransform.anchorMin = win.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        win.rectTransform.sizeDelta = new Vector2(w + 40f, h + 90f);
        var fraw = new GameObject("Map", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        fraw.transform.SetParent(win.transform, false);
        fraw.texture = fullRt;
        fraw.raycastTarget = false;
        var frt = fraw.rectTransform;
        frt.anchorMin = frt.anchorMax = new Vector2(0.5f, 0.5f);
        frt.sizeDelta = new Vector2(w, h);
        frt.anchoredPosition = new Vector2(0f, -18f);
        fullDots = UIBuild.Rect("Dots", fraw.transform);
        UIBuild.Stretch(fullDots, Vector2.zero, Vector2.zero);
        playerArrowFull = Dot(fullDots, new Color(1f, 0.95f, 0.4f), 14f);
        var title = UIBuild.Text("Title", win.transform, null, 34, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.UpperCenter);
        title.text = SaveSystem.SceneLabel(SceneManager.GetActiveScene().name).ToUpperInvariant() + "  ·  HARİTA   <size=18>[M] kapat</size>";
        title.supportRichText = true;
        title.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0f, 1f);
        UIBuild.Stretch(title.rectTransform, new Vector2(20f, 0f), new Vector2(-20f, -14f));
        fullRoot.gameObject.SetActive(false);
    }

    static Image Dot(RectTransform parent, Color c, float size)
    {
        var img = UIBuild.Image("Dot", parent, c);
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
        img.rectTransform.sizeDelta = new Vector2(size, size);
        img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        img.gameObject.AddComponent<Outline>().effectColor = Color.black;
        return img;
    }

    void Update()
    {
        if (player == null) { var p = GameObject.FindGameObjectWithTag("Player"); if (p != null) player = p.transform; return; }
        if (Time.unscaledTime >= nextTag) { nextTag = Time.unscaledTime + 1f; TagOverlays(); }

        bool canToggle = Time.timeScale > 0f && !UIBlock.Active && !DialogueUI.Showing;
        if (Input.GetKeyDown(Keybinds.Map) && (canToggle || FullOpen)) SetFull(!FullOpen);
        else if (FullOpen && Input.GetKeyDown(KeyCode.Escape)) { UIBlock.EscFrame = Time.frameCount; SetFull(false); }

        miniRoot.gameObject.SetActive(!FullOpen && !DialogueUI.Showing);
        miniCam.transform.position = new Vector3(player.position.x, player.position.y, -50f);
        // mini harita kamerası her 3 karede bir çizsin (performans)
        miniCam.enabled = Time.frameCount % 3 == 0 && miniRoot.gameObject.activeSelf;
        if (FullOpen && Time.unscaledTime >= nextFull) { nextFull = Time.unscaledTime + 0.5f; fullCam.Render(); }

        used = 0;
        foreach (var t in labels) t.enabled = false;
        if (FullOpen) DrawMarkers(fullDots, true);
        else if (miniRoot.gameObject.activeSelf) DrawMarkers(miniDots, false);
        for (int i = used; i < pool.Count; i++) pool[i].enabled = false;
    }

    // ekran üstü katmanları (kameraya bağlı) harita kameralarından gizle
    static void TagOverlays()
    {
        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            if (sr.gameObject.layer != OverlayLayer && System.Array.IndexOf(OverlayNames, sr.name) >= 0) sr.gameObject.layer = OverlayLayer;
    }

    void SetFull(bool on)
    {
        FullOpen = on;
        fullRoot.gameObject.SetActive(on);
        UIBlock.MapOpen = on;
        if (on) { nextFull = 0f; Time.timeScale = 0f; }
        else Time.timeScale = 1f;
    }

    // dünya -> harita içi konum (0..1); mini haritada oyuncu merkezli
    Vector2 ToMap(Vector2 w, bool full)
    {
        if (full) return new Vector2((w.x - world.min.x) / world.size.x, (w.y - world.min.y) / world.size.y);
        Vector2 d = (w - (Vector2)player.position) / (MiniRange * 2f);
        return new Vector2(0.5f + d.x, 0.5f + d.y);
    }

    void Mark(RectTransform layer, Vector2 world01Pos, Color c, float size)
    {
        if (world01Pos.x < 0f || world01Pos.x > 1f || world01Pos.y < 0f || world01Pos.y > 1f) return;
        Image d;
        if (used < pool.Count) d = pool[used];
        else { d = Dot(layer, c, size); pool.Add(d); }
        used++;
        d.transform.SetParent(layer, false);
        d.enabled = true;
        d.color = c;
        d.rectTransform.sizeDelta = new Vector2(size, size);
        var r = layer.rect;
        d.rectTransform.anchoredPosition = new Vector2(world01Pos.x * r.width, world01Pos.y * r.height);
    }

    void Label(RectTransform layer, Vector2 p01, string text, int index)
    {
        while (labels.Count <= index)
        {
            var t = UIBuild.BodyText("Lbl", layer, 18, new Color(1f, 0.95f, 0.8f), TextAnchor.MiddleCenter);
            t.gameObject.AddComponent<Outline>().effectColor = Color.black;
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;
            t.rectTransform.sizeDelta = new Vector2(260f, 26f);
            labels.Add(t);
        }
        var l = labels[index];
        l.transform.SetParent(layer, false);
        l.enabled = true;
        l.text = text;
        var r = layer.rect;
        l.rectTransform.anchoredPosition = new Vector2(p01.x * r.width, p01.y * r.height + 16f);
    }

    void DrawMarkers(RectTransform layer, bool full)
    {
        float s = full ? 1.4f : 1f;
        foreach (var e in Enemy.All)
            if (e != null && !e.IsDead) Mark(layer, ToMap(e.transform.position, full), e.GetComponent<BossAnimator>() != null ? new Color(1f, 0.2f, 0.6f) : new Color(1f, 0.25f, 0.2f), (e.GetComponent<BossAnimator>() != null ? 12f : 6f) * s);
        foreach (var c in FindObjectsByType<LootChest>(FindObjectsSortMode.None)) Mark(layer, ToMap(c.transform.position, full), new Color(1f, 0.8f, 0.2f), 8f * s);
        foreach (var n in FindObjectsByType<NpcStation>(FindObjectsSortMode.None)) Mark(layer, ToMap(n.transform.position, full), new Color(0.4f, 0.9f, 1f), 9f * s);
        foreach (var d in BearDen.All) if (d != null) Mark(layer, ToMap(d.transform.position, full), d.Closed ? new Color(0.5f, 0.5f, 0.5f) : new Color(0.75f, 0.45f, 0.25f), 11f * s);
        var forge = GameObject.Find("Demirhane");
        if (forge != null) Mark(layer, ToMap(forge.transform.position, full), new Color(1f, 0.55f, 0.2f), 10f * s);
        var house = GameObject.Find("CastleTarget");
        if (house != null) Mark(layer, ToMap(house.transform.position, full), new Color(0.4f, 1f, 0.4f), 12f * s);

        if (full)
        {
            int li = 0;
            var zones = GameObject.Find("Zones");
            if (zones != null)
                foreach (Transform z in zones.transform) Label(layer, ToMap(z.position, true), z.name.Replace("Zone_", ""), li++);
        }

        var arrow = full ? playerArrowFull : playerArrowMini;
        arrow.transform.SetAsLastSibling();
        var r = layer.rect;
        var pp = ToMap(player.position, full);
        arrow.rectTransform.anchoredPosition = new Vector2(pp.x * r.width, pp.y * r.height);
        arrow.color = Color.Lerp(new Color(1f, 0.95f, 0.4f), Color.white, Mathf.PingPong(Time.unscaledTime * 2f, 1f));
    }

    void OnDestroy()
    {
        if (FullOpen) Time.timeScale = 1f;
        FullOpen = false;
        UIBlock.MapOpen = false;
        if (miniRt != null) miniRt.Release();
        if (fullRt != null) fullRt.Release();
    }
}
