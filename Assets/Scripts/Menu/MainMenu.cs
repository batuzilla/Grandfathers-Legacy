using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public string gameScene = "SampleScene";
    public string title = "GRANDFATHER LEGACY";
    public string subtitle = "Dedemizden kalan kaleyi koru!";
    public Font font;

    public AudioClip menuMusic;
    public AudioClip clickSfx;

    GameObject mainPanel;
    GameObject settingsPanel, keyPanel, achPanel;
    string waitingKey;
    readonly System.Collections.Generic.Dictionary<string, Text> keyLabels = new System.Collections.Generic.Dictionary<string, Text>();
    Text langLabel, resLabel, fullLabel;
    Text achList;
    GameObject helpPanel;
    NewGameFlow flow;
    GameObject subtitleGo, tipGo;

    // Kayıt yuvaları
    GameObject slotPanel;
    Text slotHeader;
    readonly Text[] slotTexts = new Text[SaveSystem.Slots];
    readonly Button[] slotMain = new Button[SaveSystem.Slots];
    readonly Button[] slotDel = new Button[SaveSystem.Slots];
    bool slotNewMode;
    int confirmSlot = -1, confirmDelete = -1, pendingSlot = -1;
    readonly System.Collections.Generic.List<Button> mainButtons = new System.Collections.Generic.List<Button>();
    Button continueBtn, loadBtn;
    RectTransform mainRect;

    void Reset()
    {
#if UNITY_EDITOR
        menuMusic = EditorClipFinder.Find("Music_Menu");
        clickSfx = EditorClipFinder.Find("Sfx_Click");
#endif
    }

    void Start()
    {
        Time.timeScale = 1f;
        MenuUI.EnsureEventSystem();
        Build();
        AudioManager.Instance.PlayMusic(menuMusic);
    }

    void Build()
    {
        var canvas = UIBuild.GetCanvas();
        MenuUI.ScaleCanvas(canvas);

        // Arka plan: sahnede canlı kale dioraması varsa onu göster, yoksa kayıtlı görüntüye dön
        bool live = GameObject.Find("MenuDiorama") != null;
        if (!live)
        {
            var bg = UIBuild.Image("Background", canvas.transform, new Color(0.07f, 0.08f, 0.13f, 1f));
            UIBuild.Stretch(bg.rectTransform, Vector2.zero, Vector2.zero);
            var shot = Resources.Load<Sprite>("UI/MenuBackground");
            if (shot != null) { bg.sprite = shot; bg.color = Color.white; bg.gameObject.AddComponent<MenuPan>(); }
        }
        var shade = UIBuild.Image("Shade", canvas.transform, new Color(0.03f, 0.03f, 0.08f, live ? 0.18f : 0.45f));
        UIBuild.Stretch(shade.rectTransform, Vector2.zero, Vector2.zero);
        Gradient(canvas.transform, "TopShade", true, 360f);
        Gradient(canvas.transform, "BottomShade", false, 220f);

        // Başlık
        var t = UIBuild.Text("Title", canvas.transform, font, 112, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
        t.text = title;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        var tol = t.gameObject.AddComponent<Outline>(); tol.effectColor = new Color(0.2f, 0.08f, 0f, 1f); tol.effectDistance = new Vector2(4f, -4f);
        var tsh = t.gameObject.AddComponent<Shadow>(); tsh.effectColor = new Color(0f, 0f, 0f, 0.6f); tsh.effectDistance = new Vector2(8f, -8f);
        var trt = t.rectTransform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.anchoredPosition = new Vector2(0f, -90f);
        trt.sizeDelta = new Vector2(1700f, 130f);

        var s = UIBuild.Text("Subtitle", canvas.transform, font, 32, FontStyle.Normal, new Color(0.92f, 0.9f, 0.82f), TextAnchor.MiddleCenter);
        s.text = subtitle;
        subtitleGo = s.gameObject;
        s.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -3f);
        var srt = s.rectTransform;
        srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 1f);
        srt.pivot = new Vector2(0.5f, 1f);
        srt.anchoredPosition = new Vector2(0f, -230f);
        srt.sizeDelta = new Vector2(1200f, 50f);

        // Alt bilgi: dönen ipuçları, sürüm, emeği geçenler
        var tip = UIBuild.BodyText("Tip", canvas.transform, 26, new Color(1f, 0.95f, 0.8f, 0.9f), TextAnchor.LowerCenter);
        tip.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
        tipGo = tip.gameObject;
        var tiprt = tip.rectTransform;
        tiprt.anchorMin = new Vector2(0f, 0f); tiprt.anchorMax = new Vector2(1f, 0f);
        tiprt.pivot = new Vector2(0.5f, 0f);
        tiprt.anchoredPosition = new Vector2(0f, 64f);
        tiprt.sizeDelta = new Vector2(-200f, 40f);

        var credit = UIBuild.BodyText("Credit", canvas.transform, 18, new Color(1f, 1f, 1f, 0.5f), TextAnchor.LowerLeft);
        credit.text = "Görseller: Ninja Adventure & Kenney Tiny Town (CC0)";
        var crt = credit.rectTransform;
        crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0f, 0f);
        crt.anchoredPosition = new Vector2(24f, 16f);
        crt.sizeDelta = new Vector2(800f, 30f);

        var ver = UIBuild.BodyText("Version", canvas.transform, 18, new Color(1f, 1f, 1f, 0.5f), TextAnchor.LowerRight);
        ver.text = "Rüstem Yıldırım  ·  v1.0";
        var vrt = ver.rectTransform;
        vrt.anchorMin = vrt.anchorMax = vrt.pivot = new Vector2(1f, 0f);
        vrt.anchoredPosition = new Vector2(-24f, 16f);
        vrt.sizeDelta = new Vector2(600f, 30f);

        // Ana panel: ahşap çerçeve içinde 4 buton
        var size = new Vector2(420f, 76f);
        mainPanel = UIBuild.Rect("MainPanel", canvas.transform).gameObject;
        var mprt = (RectTransform)mainPanel.transform;
        mprt.anchorMin = mprt.anchorMax = new Vector2(0.5f, 0.5f);
        mprt.sizeDelta = new Vector2(540f, 470f);
        mprt.anchoredPosition = new Vector2(0f, -110f);
        mainRect = mprt;
        var group = mainPanel.AddComponent<CanvasGroup>();
        var box = UIBuild.Panel("Box", mainPanel.transform, "nine_path_bg");
        UIBuild.Stretch(box.rectTransform, Vector2.zero, Vector2.zero);
        var bsize = new Vector2(420f, 70f);
        continueBtn = MenuUI.MakeButton("DEVAM ET", mainPanel.transform, font, bsize, Vector2.zero, Continue);
        mainButtons.Add(continueBtn);
        mainButtons.Add(MenuUI.MakeButton("YENİ OYUN", mainPanel.transform, font, bsize, Vector2.zero, () => OpenSlots(true)));
        loadBtn = MenuUI.MakeButton("YÜKLE", mainPanel.transform, font, bsize, Vector2.zero, () => OpenSlots(false));
        mainButtons.Add(loadBtn);
        mainButtons.Add(MenuUI.MakeButton("NASIL OYNANIR", mainPanel.transform, font, bsize, Vector2.zero, () => Show(helpPanel)));
        mainButtons.Add(MenuUI.MakeButton("BAŞARIMLAR", mainPanel.transform, font, bsize, Vector2.zero, () => { Show(achPanel); RefreshAchievements(); }));
        mainButtons.Add(MenuUI.MakeButton("AYARLAR", mainPanel.transform, font, bsize, Vector2.zero, () => Show(settingsPanel)));
        mainButtons.Add(MenuUI.MakeButton("ÇIKIŞ", mainPanel.transform, font, bsize, Vector2.zero, Quit));

        BuildSlotPanel(canvas.transform, size);

        // Ayarlar
        settingsPanel = Window(canvas.transform, "SettingsPanel", "AYARLAR", new Vector2(900f, 780f));
        var am = AudioManager.Instance;
        MenuUI.MakeSlider("Müzik", settingsPanel.transform, font, am.MusicVolume, new Vector2(0f, 230f), v => AudioManager.Instance.MusicVolume = v);
        MenuUI.MakeSlider("Efekt", settingsPanel.transform, font, am.SfxVolume, new Vector2(0f, 160f), v => AudioManager.Instance.SfxVolume = v);
        langLabel = SettingRow(settingsPanel.transform, "Dil", 75f, () => { Loc.English = !Loc.English; RefreshSettings(); });
        resLabel = SettingRow(settingsPanel.transform, "Çözünürlük", 0f, NextResolution);
        fullLabel = SettingRow(settingsPanel.transform, "Tam ekran", -75f, () => { Screen.fullScreen = !Screen.fullScreen; Invoke("RefreshSettings", 0.1f); });
        SettingRow(settingsPanel.transform, "Tuşlar", -150f, () => Show(keyPanel)).text = "DÜZENLE";
        MenuUI.MakeButton("GERİ", settingsPanel.transform, font, size, new Vector2(0f, -290f), () => Show(null));
        RefreshSettings();

        // Tuş atama
        keyPanel = Window(canvas.transform, "KeyPanel", "TUŞ ATAMA", new Vector2(900f, 860f));
        for (int i = 0; i < Keybinds.Actions.Length; i++)
        {
            string act = Keybinds.Actions[i];
            keyLabels[act] = SettingRow(keyPanel.transform, Keybinds.NameTr(act), 255f - i * 54f, () => { waitingKey = act; RefreshKeys(); }, 50f);
        }
        MenuUI.MakeButton("VARSAYILAN", keyPanel.transform, font, new Vector2(320f, 70f), new Vector2(-180f, -340f), () => { Keybinds.ResetAll(); waitingKey = null; RefreshKeys(); });
        MenuUI.MakeButton("GERİ", keyPanel.transform, font, new Vector2(320f, 70f), new Vector2(180f, -340f), () => { waitingKey = null; Show(settingsPanel); });
        RefreshKeys();

        // Başarımlar
        achPanel = Window(canvas.transform, "AchPanel", "BAŞARIMLAR", new Vector2(1240f, 820f));
        achList = UIBuild.BodyText("List", achPanel.transform, 22, new Color(0.96f, 0.92f, 0.84f), TextAnchor.UpperLeft);
        achList.supportRichText = true;
        UIBuild.Stretch(achList.rectTransform, new Vector2(60f, 130f), new Vector2(-60f, -120f));
        MenuUI.MakeButton("GERİ", achPanel.transform, font, size, new Vector2(0f, -340f), () => Show(null));

        // Nasıl oynanır
        helpPanel = Window(canvas.transform, "HelpPanel", "NASIL OYNANIR", new Vector2(980f, 640f));
        var help = UIBuild.BodyText("Body", helpPanel.transform, 28, new Color(0.96f, 0.92f, 0.84f), TextAnchor.UpperLeft);
        help.supportRichText = true;
        help.text =
            "<color=#ffd25a>WASD / Ok tuşları</color>  —  Yürü\n" +
            "<color=#ffd25a>E</color>  —  Yerdekini al, markete gir\n" +
            "<color=#ffd25a>1-4 / Fare tekerleği</color>  —  Eşya seç (yay seçiliyse elinde)\n" +
            "<color=#ffd25a>Sol tık</color>  —  Saldır (sınıfına göre kılıç, ok, büyü, tabanca...)\n" +
            "<color=#ffd25a>E basılı tut</color>  —  Ağaç, kaya, çalı topla      <color=#ffd25a>B</color>  —  İnşa et\n" +
            "<color=#ffd25a>K</color>  —  Yetenek ağacı      <color=#ffd25a>Q F C X R G</color>  —  Yetenekler\n" +
                "<color=#ffd25a>J</color>  —  Dedenin günlüğü      <color=#ffd25a>H</color>  —  Şifa iksiri / patates\n" +
            "<color=#ffd25a>Y</color>  —  Güç tonu      <color=#ffd25a>Z</color>  —  Bomba fırlat      <color=#ffd25a>T</color>  —  Ayı kapanı kur\n" +
            "<color=#ffd25a>ESC</color>  —  Duraklat\n\n" +
            "Ayılar dalgalar halinde gelir. Dedenin evini koru: etraftan malzeme topla, çit, duvar, kule ve mancınık kur. " +
            "Ayılardan düşen altınla daha güçlü yapılar açılır.";
        var hrt = help.rectTransform;
        hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one;
        hrt.offsetMin = new Vector2(70f, 150f); hrt.offsetMax = new Vector2(-70f, -130f);
        MenuUI.MakeButton("GERİ", helpPanel.transform, font, size, new Vector2(0f, -236f), () => Show(null));

        // Yeni oyun: zorluk ve sınıf seçimi
        flow = new NewGameFlow(canvas.transform, font, () => Show(null), StartGame, Click);

        // Açılış kararması ve canlı süsler
        var fade = UIBuild.Image("Fade", canvas.transform, Color.black);
        UIBuild.Stretch(fade.rectTransform, Vector2.zero, Vector2.zero);
        var fx = canvas.gameObject.AddComponent<MenuFx>();
        fx.title = trt;
        fx.fade = fade;
        fx.tip = tip;
        fx.panel = group;
        fx.tips = new[] {
            "İpucu: Yayı aldığın an eline geçer — sol tıkı basılı tutup bırak, ok fırlasın.",
            "İpucu: Dalgalar arasında kapıdan çıkıp ormanda altın toplayabilirsin.",
            "İpucu: Dalgalar arasında ağaç ve kaya topla, [B] ile üssünü büyüt.",
            "İpucu: Gece çöktüğünde ayılar gelir. Meşaleler yanınca hazır ol!",
            "İpucu: Pazar tezgâhı kurarsan tüccardan duvar tamiri ve asker alabilirsin.",
            "İpucu: Ormanda ölürsen altınlarının bir kısmını kaybedersin."
        };

        Show(null);
    }

    // Ekranın üstünü/altını hafifçe karartan geçiş
    static void Gradient(Transform parent, string name, bool top, float height)
    {
        var tex = new Texture2D(1, 32, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 32; y++)
        {
            float k = y / 31f;
            float a = top ? k : 1f - k;
            tex.SetPixel(0, y, new Color(0.02f, 0.02f, 0.06f, a * a * 0.75f));
        }
        tex.Apply();
        var img = UIBuild.Image(name, parent, Color.white);
        img.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 32), new Vector2(0.5f, 0.5f));
        var rt = img.rectTransform;
        rt.anchorMin = new Vector2(0f, top ? 1f : 0f);
        rt.anchorMax = new Vector2(1f, top ? 1f : 0f);
        rt.pivot = new Vector2(0.5f, top ? 1f : 0f);
        rt.sizeDelta = new Vector2(0f, height);
        rt.anchoredPosition = Vector2.zero;
    }

    GameObject Window(Transform parent, string name, string header, Vector2 size)
    {
        var win = UIBuild.Panel(name, parent, "nine_path_bg");
        var rt = win.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = new Vector2(0f, -110f);
        var h = UIBuild.Text("Header", win.transform, font, 48, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
        h.text = header;
        h.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0f, 1f);
        var hrt = h.rectTransform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 1f);
        hrt.pivot = new Vector2(0.5f, 1f);
        hrt.sizeDelta = new Vector2(size.x - 80f, 70f);
        hrt.anchoredPosition = new Vector2(0f, -40f);
        return win.gameObject;
    }

    void Show(GameObject panel)
    {
        if (panel != null || settingsPanel.activeSelf || helpPanel.activeSelf || slotPanel.activeSelf || keyPanel.activeSelf || achPanel.activeSelf) Click();
        keyPanel.SetActive(panel == keyPanel);
        achPanel.SetActive(panel == achPanel);
        if (flow != null) flow.Close();
        SetFlowChrome(false);
        settingsPanel.SetActive(panel == settingsPanel);
        helpPanel.SetActive(panel == helpPanel);
        slotPanel.SetActive(panel == slotPanel);
        mainPanel.SetActive(panel == null);
        SetFlowChrome(panel == slotPanel);   // yuva penceresi büyük: alt yazılar gizlensin
        if (panel == null) LayoutMain();
    }

    // ---------------- Ayarlar ----------------
    Text SettingRow(Transform parent, string label, float y, System.Action onClick, float h = 62f)
    {
        var l = UIBuild.BodyText("Label", parent, 28, new Color(0.96f, 0.92f, 0.84f), TextAnchor.MiddleLeft);
        l.text = label;
        var lrt = l.rectTransform;
        lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.sizeDelta = new Vector2(360f, h);
        lrt.anchoredPosition = new Vector2(-190f, y);
        var b = MenuUI.MakeButton("-", parent, font, new Vector2(340f, h), new Vector2(200f, y), () => { Click(); onClick(); });
        return b.GetComponentInChildren<Text>();
    }

    void RefreshSettings()
    {
        if (langLabel != null) langLabel.text = Loc.English ? "ENGLISH" : "TÜRKÇE";
        if (resLabel != null) resLabel.text = Screen.width + " x " + Screen.height;
        if (fullLabel != null) fullLabel.text = Screen.fullScreen ? "AÇIK" : "KAPALI";
    }

    void NextResolution()
    {
        var list = Screen.resolutions;
        if (list.Length == 0) return;
        int cur = -1;
        for (int i = 0; i < list.Length; i++) if (list[i].width == Screen.width && list[i].height == Screen.height) cur = i;
        // aynı boyutun farklı yenileme hızlarını atla
        int next = (cur + 1) % list.Length;
        while (next != cur && cur >= 0 && list[next].width == Screen.width && list[next].height == Screen.height) next = (next + 1) % list.Length;
        Screen.SetResolution(list[next].width, list[next].height, Screen.fullScreen);
        Invoke("RefreshSettings", 0.1f);
    }

    void RefreshKeys()
    {
        foreach (var kv in keyLabels)
            kv.Value.text = waitingKey == kv.Key ? "Bir tuşa bas..." : Keybinds.Label(Keybinds.Get(kv.Key));
    }

    void RefreshAchievements()
    {
        var sb = new System.Text.StringBuilder();
        int got = 0;
        foreach (var a in Achievements.All)
        {
            bool on = Achievements.Unlocked(a.id);
            if (on) got++;
            sb.Append(on ? "<color=#ffd25a>★ " : "<color=#8a8a8a>☆ ").Append(Achievements.Name(a)).Append("</color>  <size=18><color=#bbbbbb>").Append(Achievements.Desc(a)).Append("</color></size>\n");
        }
        achList.text = (Loc.English ? "Unlocked: " : "Açılan: ") + got + " / " + Achievements.All.Length + "\n\n" + sb;
    }

    void Update()
    {
        if (waitingKey == null) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { waitingKey = null; RefreshKeys(); return; }
        if (!Input.anyKeyDown) return;
        foreach (KeyCode k in System.Enum.GetValues(typeof(KeyCode)))
        {
            if (k >= KeyCode.Mouse0 && k <= KeyCode.Mouse6) continue;
            if (!Input.GetKeyDown(k)) continue;
            Keybinds.Set(waitingKey, k);
            waitingKey = null;
            RefreshKeys();
            return;
        }
    }

    // Kayıt yoksa DEVAM ET / YÜKLE gizlenir, kalan butonlar ortalanır
    void LayoutMain()
    {
        bool any = SaveSystem.AnyExists;
        continueBtn.gameObject.SetActive(any);
        loadBtn.gameObject.SetActive(any);
        var active = mainButtons.FindAll(b => b.gameObject.activeSelf);
        float step = 84f;
        for (int i = 0; i < active.Count; i++)
            ((RectTransform)active[i].transform).anchoredPosition = new Vector2(0f, ((active.Count - 1) * 0.5f - i) * step);
        mainRect.sizeDelta = new Vector2(540f, active.Count * step + 90f);
    }

    void Continue()
    {
        Click();
        int s = SaveSystem.LatestSlot();
        if (s >= 0) SaveSystem.Load(s);
    }

    // ---------------- Kayıt yuvaları ----------------

    void BuildSlotPanel(Transform canvas, Vector2 size)
    {
        slotPanel = Window(canvas, "SlotPanel", "KAYITLI OYUNLAR", new Vector2(1120f, 700f));
        slotHeader = slotPanel.transform.Find("Header").GetComponent<Text>();
        for (int i = 0; i < SaveSystem.Slots; i++)
        {
            int idx = i;
            var row = UIBuild.Panel("Slot" + i, slotPanel.transform, "nine_path_bg_2");
            var rrt = row.rectTransform;
            rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0.5f);
            rrt.sizeDelta = new Vector2(1000f, 130f);
            rrt.anchoredPosition = new Vector2(0f, 150f - i * 148f);

            var num = UIBuild.Text("Num", row.transform, font, 34, FontStyle.Normal, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
            num.text = "YUVA " + (i + 1);
            num.gameObject.AddComponent<Outline>().effectColor = new Color(0.2f, 0.08f, 0f, 1f);
            PlaceIn(num.rectTransform, new Vector2(-410f, 0f), new Vector2(150f, 60f));

            var info = UIBuild.BodyText("Info", row.transform, 23, new Color(0.96f, 0.92f, 0.84f), TextAnchor.MiddleLeft);
            info.supportRichText = true;
            PlaceIn(info.rectTransform, new Vector2(-90f, 0f), new Vector2(480f, 110f));
            slotTexts[i] = info;

            slotMain[i] = MenuUI.MakeButton("YÜKLE", row.transform, font, new Vector2(210f, 62f), new Vector2(268f, 0f), () => OnSlotMain(idx));
            slotDel[i] = MenuUI.MakeButton("SİL", row.transform, font, new Vector2(110f, 62f), new Vector2(432f, 0f), () => OnSlotDelete(idx));
        }
        MenuUI.MakeButton("GERİ", slotPanel.transform, font, size, new Vector2(0f, -280f), () => Show(null));
    }

    static void PlaceIn(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
    }

    void OpenSlots(bool newGame)
    {
        slotNewMode = newGame;
        confirmSlot = confirmDelete = -1;
        Show(slotPanel);
        RefreshSlots();
    }

    void RefreshSlots()
    {
        slotHeader.text = slotNewMode ? "YENİ OYUN · YUVA SEÇ" : "KAYITLI OYUNLAR";
        for (int i = 0; i < SaveSystem.Slots; i++)
        {
            var d = SaveSystem.Peek(i);
            slotTexts[i].text = SaveSystem.Summary(d);
            string main;
            if (slotNewMode) main = d == null ? "BAŞLA" : confirmSlot == i ? "EMİN MİSİN?" : "ÜZERİNE YAZ";
            else main = "YÜKLE";
            SetLabel(slotMain[i], main);
            slotMain[i].gameObject.SetActive(slotNewMode || d != null);
            slotDel[i].gameObject.SetActive(d != null);
            SetLabel(slotDel[i], confirmDelete == i ? "EMİN?" : "SİL");
        }
    }

    static void SetLabel(Button b, string s)
    {
        var tx = b.GetComponentInChildren<Text>();
        if (tx != null) tx.text = s;
    }

    void OnSlotMain(int i)
    {
        Click();
        bool exists = SaveSystem.Exists(i);
        if (slotNewMode)
        {
            if (exists && confirmSlot != i) { confirmSlot = i; confirmDelete = -1; RefreshSlots(); return; }
            pendingSlot = i;
            slotPanel.SetActive(false);
            SetFlowChrome(true);
            flow.Open();
            return;
        }
        if (exists) SaveSystem.Load(i);
    }

    void OnSlotDelete(int i)
    {
        Click();
        if (confirmDelete != i) { confirmDelete = i; confirmSlot = -1; RefreshSlots(); return; }
        SaveSystem.Delete(i);
        confirmDelete = -1;
        RefreshSlots();
        if (!SaveSystem.AnyExists) Show(null);
    }

    // Seçim ekranındayken alt başlığı ve ipucunu gizle (yer açmak için)
    void SetFlowChrome(bool open)
    {
        if (subtitleGo != null) subtitleGo.SetActive(!open);
        if (tipGo != null) tipGo.SetActive(!open);
    }

    void StartGame()
    {
        GameState.NewGame();
        if (pendingSlot < 0)
            for (int i = 0; i < SaveSystem.Slots; i++) if (!SaveSystem.Exists(i)) { pendingSlot = i; break; }
        SaveSystem.BeginNew(Mathf.Max(0, pendingSlot));
        SceneManager.LoadScene(gameScene);
    }

    void Quit()
    {
        Click();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Click()
    {
        AudioManager.Play(clickSfx);
    }
}
