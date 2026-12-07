using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Stardew Valley tarzı saat: gün 06:00'da başlar, oyun içi 10 dakika = 7 gerçek saniye.
// 18:00'de hava kararmaya başlar, 20:00'de gece olur. 02:00'ye kadar uyumazsan bayılırsın (altının %10'u gider).
// Evin kapısında [E] ile uyuyunca yeni gün 06:00'da başlar. Her 5. gün gecesi Kanlı Ay doğar (DayNight).
// Saat bütün oyun sahnelerinde işler; diyalog, menü ve duraklatma sırasında durur.
public class GameClock : MonoBehaviour
{
    public const int StartMin = 6 * 60, EndMin = 26 * 60, DayMinutes = EndMin - StartMin;
    public const int DuskMin = 18 * 60, NightMin = 20 * 60;
    public const float SecondsPer10Min = 7f;

    static GameClock inst;
    public static bool Sleeping { get; private set; }

    static readonly string[] DayNames = { "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz" };

    // DayTime: 0 = 06:00, 1 = 02:00
    public static float ExactMinutes { get { return StartMin + GameState.DayTime * DayMinutes; } }
    public static int Minutes { get { return StartMin + Mathf.Clamp(Mathf.FloorToInt(GameState.DayTime * DayMinutes / 10f) * 10, 0, DayMinutes); } }
    public static bool IsNight { get { return ExactMinutes >= NightMin; } }
    public static float Darkness
    {
        get
        {
            float m = ExactMinutes;
            if (m < DuskMin) return 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((m - DuskMin) / (NightMin - DuskMin)));
        }
    }

    // Bu gece Kanlı Ay var mı? (kaçırılan Kanlı Ay bir sonraki gece kalede gelir)
    public static bool BloodTonight { get { return GameState.BloodMoons < GameState.Day / DayNight.BloodMoonEvery; } }
    public static int DaysToBlood
    {
        get
        {
            if (BloodTonight) return 0;
            int r = GameState.Day % DayNight.BloodMoonEvery;
            return DayNight.BloodMoonEvery - r;
        }
    }

    public static string DayName(int day) { return DayNames[(Mathf.Max(1, day) - 1) % 7]; }
    public static string TimeText(int minutes)
    {
        int h = (minutes / 60) % 24, m = minutes % 60;
        return h.ToString("00") + ":" + m.ToString("00");
    }

    static bool InGame
    {
        get
        {
            string s = SceneManager.GetActiveScene().name;
            return s != "MainMenu" && s != "Splash" && GameState.IntroDone;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { inst = null; Sleeping = false; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst != null) return;
        var go = new GameObject("GameClock");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<GameClock>();
    }

    GameObject hud;
    Text dayText, timeText, bloodText;
    Image fade;
    Text card;
    bool wakeAtHouse;

    void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Saat kutusu (sağ üst)
        var box = UIBuild.Image("ClockBox", transform, new Color(0.1f, 0.07f, 0.05f, 0.72f));
        box.gameObject.AddComponent<Outline>().effectColor = new Color(0.85f, 0.6f, 0.25f, 0.8f);
        box.raycastTarget = false;
        hud = box.gameObject;
        var rt = box.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-20f, -64f);
        rt.sizeDelta = new Vector2(300f, 78f);

        dayText = UIBuild.BodyText("Day", box.transform, 26, new Color(1f, 0.85f, 0.45f), TextAnchor.UpperLeft);
        dayText.gameObject.AddComponent<Outline>().effectColor = Color.black;
        dayText.supportRichText = true;
        UIBuild.Stretch(dayText.rectTransform, new Vector2(18f, 30f), new Vector2(-120f, -8f));
        timeText = UIBuild.BodyText("Time", box.transform, 28, Color.white, TextAnchor.UpperRight);
        timeText.gameObject.AddComponent<Outline>().effectColor = Color.black;
        UIBuild.Stretch(timeText.rectTransform, new Vector2(150f, 30f), new Vector2(-18f, -8f));
        bloodText = UIBuild.BodyText("Blood", box.transform, 17, new Color(0.95f, 0.9f, 0.8f), TextAnchor.LowerCenter);
        bloodText.supportRichText = true;
        UIBuild.Stretch(bloodText.rectTransform, new Vector2(10f, 6f), new Vector2(-10f, -46f));

        // Uyku karartması ve gün kartı
        fade = UIBuild.Image("SleepFade", transform, new Color(0f, 0f, 0f, 0f));
        fade.raycastTarget = false;
        UIBuild.Stretch(fade.rectTransform, Vector2.zero, Vector2.zero);
        card = UIBuild.BodyText("DayCard", fade.transform, 64, new Color(1f, 0.92f, 0.75f, 0f), TextAnchor.MiddleCenter);
        card.supportRichText = true;
        UIBuild.Stretch(card.rectTransform, Vector2.zero, Vector2.zero);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        if (wakeAtHouse && s.name == "SampleScene") StartCoroutine(PlaceAtHouse());
    }

    IEnumerator PlaceAtHouse()
    {
        wakeAtHouse = false;
        yield return null;
        yield return null;
        MovePlayerToHouse();
    }

    static void MovePlayerToHouse()
    {
        var pl = GameObject.FindGameObjectWithTag("Player");
        var ce = FindFirstObjectByType<CastleExtras>();
        if (pl == null || ce == null) return;
        Vector2 p = ce.Door + new Vector2(0f, -0.9f);
        var rb = pl.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.position = p; rb.linearVelocity = Vector2.zero; }
        pl.transform.position = p;
    }

    void Update()
    {
        bool game = InGame;
        hud.SetActive(game && !DialogueUI.Showing && !Sleeping);
        if (!game) return;

        bool run = !Sleeping && !SceneTravel.Busy && Time.timeScale > 0f && !DialogueUI.Showing;
        // Kanlı Ay temizlenmeden gece bitmez (01:50'de bekler)
        float holdAt = (EndMin - 10 - StartMin) / (float)DayMinutes;
        if (run && DayNight.BloodMoonActive && GameState.DayTime >= holdAt) run = false;
        if (run)
        {
            float before = ExactMinutes;
            GameState.DayTime += Time.deltaTime / (DayMinutes / 10f * SecondsPer10Min);
            float now = ExactMinutes;
            if (before < DuskMin && now >= DuskMin && BloodTonight)
                Notice.Show("Bu gece Kanlı Ay doğacak! Kaleye dön ve hazırlan.", 4f);
            if (before < NightMin && now >= NightMin && !BloodTonight)
                Notice.Show("Gece çöktü. Ayılar karanlıkta daha cesur olur.");
            if (before < 24 * 60 && now >= 24 * 60)
                Notice.Show("Gece yarısı oldu. Saat 02:00'ye kadar uyumazsan yorgunluktan bayılırsın!", 4f);
            if (GameState.DayTime >= 1f) { GameState.DayTime = 1f; StartCoroutine(Night(true)); }
        }
        UpdateHud();
    }

    void UpdateHud()
    {
        int min = Minutes;
        bool night = min >= NightMin || min < StartMin;
        dayText.text = "<b>" + DayName(GameState.Day) + ". " + GameState.Day + "</b>";
        timeText.text = TimeText(min);
        timeText.color = night ? new Color(0.7f, 0.78f, 1f) : Color.white;
        int d = DaysToBlood;
        bloodText.text = DayNight.BloodMoonActive ? "<color=#ff6060>KANLI AY! Sürüyü ve lideri yok et</color>"
            : d == 0 ? "<color=#ff8080>Bu gece Kanlı Ay!</color>"
            : "Kanlı Ay'a " + d + " gün";
    }

    // Evin kapısından uyu
    public static void Sleep()
    {
        if (inst == null || Sleeping) return;
        inst.StartCoroutine(inst.Night(false));
    }

    IEnumerator Night(bool passedOut)
    {
        Sleeping = true;
        if (passedOut) Notice.Show("Gözlerin kapanıyor...", 2f);
        yield return Fade(0f, 1f, passedOut ? 1.6f : 1f);

        int loss = 0;
        if (passedOut)
        {
            loss = Mathf.Min(Coin.Total / 10, 300);
            if (loss > 0) Coin.Spend(loss);
        }
        GameState.Day++;
        GameState.DayTime = 0f;
        HealPlayer();

        card.text = DayName(GameState.Day) + ". " + GameState.Day + "\n<size=30>" + (DaysToBlood == 0 ? "Bu gece Kanlı Ay doğacak!" : "Kanlı Ay'a " + DaysToBlood + " gün") + "</size>";
        yield return FadeCard(0f, 1f, 0.5f);
        yield return new WaitForSecondsRealtime(1.6f);

        string msg = passedOut
            ? "Yorgunluktan bayıldın... Dede seni bulup eve taşıdı." + (loss > 0 ? " (-" + loss + " altın)" : "")
            : "Günaydın! Dinlenmiş olarak uyandın.";
        if (SceneManager.GetActiveScene().name != "SampleScene")
        {
            wakeAtHouse = true;
            SceneTravel.Go("SampleScene", "FromWorld", msg);
            yield return new WaitForSecondsRealtime(0.6f);
            while (SceneTravel.Busy) yield return null;
        }
        else
        {
            MovePlayerToHouse();
            Notice.Show(msg, 4f);
            SaveSystem.Save();   // yeni gün: otomatik kayıt
        }
        yield return FadeCard(1f, 0f, 0.4f);
        yield return Fade(1f, 0f, 0.8f);
        Sleeping = false;
    }

    static void HealPlayer()
    {
        var pl = GameObject.FindGameObjectWithTag("Player");
        var h = pl != null ? pl.GetComponent<Health>() : null;
        if (h != null && !h.IsDead) h.Heal(h.maxHealth);
    }

    IEnumerator Fade(float a, float b, float time)
    {
        float t = 0f;
        while (t < time) { t += Time.unscaledDeltaTime; fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(a, b, t / time)); yield return null; }
        fade.color = new Color(0f, 0f, 0f, b);
    }

    IEnumerator FadeCard(float a, float b, float time)
    {
        float t = 0f;
        var c = card.color;
        while (t < time) { t += Time.unscaledDeltaTime; c.a = Mathf.Lerp(a, b, t / time); card.color = c; yield return null; }
        c.a = b; card.color = c;
    }
}
