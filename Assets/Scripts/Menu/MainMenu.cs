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
    GameObject settingsPanel;
    GameObject helpPanel;
    NewGameFlow flow;
    GameObject subtitleGo, tipGo;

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
        mprt.anchoredPosition = new Vector2(0f, -150f);
        var group = mainPanel.AddComponent<CanvasGroup>();
        var box = UIBuild.Panel("Box", mainPanel.transform, "nine_path_bg");
        UIBuild.Stretch(box.rectTransform, Vector2.zero, Vector2.zero);
        MenuUI.MakeButton("OYNA", mainPanel.transform, font, size, new Vector2(0f, 147f), Play);
        MenuUI.MakeButton("NASIL OYNANIR", mainPanel.transform, font, size, new Vector2(0f, 49f), () => Show(helpPanel));
        MenuUI.MakeButton("AYARLAR", mainPanel.transform, font, size, new Vector2(0f, -49f), () => Show(settingsPanel));
        MenuUI.MakeButton("ÇIKIŞ", mainPanel.transform, font, size, new Vector2(0f, -147f), Quit);

        // Ayarlar
        settingsPanel = Window(canvas.transform, "SettingsPanel", "AYARLAR", new Vector2(820f, 470f));
        var am = AudioManager.Instance;
        MenuUI.MakeSlider("Müzik", settingsPanel.transform, font, am.MusicVolume, new Vector2(0f, 40f), v => AudioManager.Instance.MusicVolume = v);
        MenuUI.MakeSlider("Efekt", settingsPanel.transform, font, am.SfxVolume, new Vector2(0f, -40f), v => AudioManager.Instance.SfxVolume = v);
        MenuUI.MakeButton("GERİ", settingsPanel.transform, font, size, new Vector2(0f, -160f), () => Show(null));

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
                "<color=#ffd25a>J</color>  —  Dedenin günlüğü      <color=#ffd25a>H</color>  —  Patates ye (+30 can)\n" +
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
        if (panel != null || settingsPanel.activeSelf || helpPanel.activeSelf) Click();
        if (flow != null) flow.Close();
        SetFlowChrome(false);
        settingsPanel.SetActive(panel == settingsPanel);
        helpPanel.SetActive(panel == helpPanel);
        mainPanel.SetActive(panel == null);
    }

    void Play()
    {
        Click();
        mainPanel.SetActive(false);
        SetFlowChrome(true);
        flow.Open();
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
