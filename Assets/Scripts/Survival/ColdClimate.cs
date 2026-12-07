using UnityEngine;
using UnityEngine.UI;

// Soğuk iklim (karlı dünya): sıcaklık açıkta düşer, ateş/fener yanında dolar.
// Sıfıra inerse donarsın: canın azalır, ekranın kenarları buz tutar.
public class ColdClimate : MonoBehaviour
{
    public float max = 100f;
    public float drainPerSecond = 1.1f;      // gündüz ~90 sn'de biter
    public float nightMultiplier = 1.6f;
    public float freezeDamage = 4f;          // donarken saniyede
    public float coatMinutes = 10f;          // kürk montla dolu bar kaç dakikada biter

    public static float Warmth = 100f;
    public static float DrainMul = 1f;   // Kurt Ruhu vb.

    Health player;
    Transform playerT;
    Image fill, frost;
    Text label;
    float dmgTimer;
    bool warnedLow, hinted;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) { player = p.GetComponent<Health>(); playerT = p.transform; }
        Warmth = max;
        drainPerSecond *= Difficulty.ColdDrain;
        BuildUI();
        Invoke("Hint", 2.5f);
    }

    void Hint()
    {
        if (hinted || Bag.Count("axe") > 0) return;
        hinted = true;
        Notice.Show("Çok soğuk! Yerdeki çalı çırpı ve çakılları [E] ile topla, çantadan [I] balta ve kazma üret. Odun ve taşla [B] kamp ateşi kur.", 8f);
    }

    void BuildUI()
    {
        var canvas = UIBuild.GetCanvas();
        var bg = UIBuild.Panel("WarmthBar", canvas.transform, "nine_path_bg_2");
        var rt = bg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(440f, 40f);
        rt.anchoredPosition = new Vector2(0f, -18f);
        fill = UIBuild.Image("Fill", bg.transform, new Color(1f, 0.6f, 0.25f));
        var frt = fill.rectTransform;
        frt.anchorMin = new Vector2(0f, 0f); frt.anchorMax = new Vector2(0f, 1f); frt.pivot = new Vector2(0f, 0.5f);
        frt.offsetMin = new Vector2(8f, 8f); frt.offsetMax = new Vector2(8f, -8f);
        label = UIBuild.BodyText("Label", bg.transform, 18, Color.white, TextAnchor.MiddleCenter);
        label.gameObject.AddComponent<Outline>().effectColor = Color.black;
        UIBuild.Stretch(label.rectTransform, Vector2.zero, Vector2.zero);

        // Kenarlardan buz tutan ekran
        int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 0.6f + Mathf.Sqrt(dx * dx + dy * dy) * 0.4f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, d));
                tex.SetPixel(x, y, new Color(0.85f, 0.95f, 1f, a));
            }
        tex.Apply();
        frost = UIBuild.Image("Frost", canvas.transform, new Color(1f, 1f, 1f, 0f));
        frost.sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        frost.raycastTarget = false;
        UIBuild.Stretch(frost.rectTransform, Vector2.zero, Vector2.zero);
        frost.transform.SetAsFirstSibling();
    }

    void Update()
    {
        if (player == null || player.IsDead || Time.timeScale == 0f) { Draw(); return; }

        float heat = HeatSource.WarmthAt(playerT.position);
        bool coat = GameState.Armor == "furcoat";   // kürk giyilmişse (envanterde karakter yuvası)
        float drain = (coat ? max / (coatMinutes * 60f) : drainPerSecond * (Atmosphere.Night > 0.5f ? nightMultiplier : 1f)) * DrainMul;
        float rate = heat > 0f ? heat : -drain;
        Warmth = Mathf.Clamp(Warmth + rate * Time.deltaTime, 0f, max);

        if (Warmth <= 0f)
        {
            dmgTimer += Time.deltaTime;
            if (dmgTimer >= 1f) { dmgTimer = 0f; player.TakeDamage(freezeDamage); }
        }
        else dmgTimer = 0f;

        if (Warmth < max * 0.25f && !warnedLow)
        {
            warnedLow = true;
            Notice.Show("Donuyorsun! Bir ateş yak ya da ateşin yanına koş.", 3f);
        }
        if (Warmth > max * 0.5f) warnedLow = false;
        Draw();
    }

    void Draw()
    {
        if (fill == null) return;
        float k = Warmth / max;
        var parent = (RectTransform)fill.transform.parent;
        fill.rectTransform.sizeDelta = new Vector2((parent.rect.width - 16f) * k, fill.rectTransform.sizeDelta.y);
        fill.color = Color.Lerp(new Color(0.45f, 0.7f, 1f), new Color(1f, 0.6f, 0.25f), k);
        label.text = (GameState.Armor == "furcoat" ? "SICAKLIK (KÜRK)  " : "SICAKLIK  ") + Mathf.CeilToInt(Warmth);
        float a = Mathf.Clamp01(1f - Warmth / (max * 0.35f));
        frost.color = new Color(1f, 1f, 1f, a * 0.85f);
    }
}

// Oyuncu olan her oyun sahnesine çanta, inşa ve toplama sistemlerini ekler.
public static class SurvivalRuntime
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnLoaded;
        Setup();
    }

    static void OnLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) { Setup(); }

    static void Setup()
    {
        if (GameObject.FindGameObjectWithTag("Player") == null) return;
        if (Object.FindFirstObjectByType<InventoryUI>() != null) return;
        var go = new GameObject("Survival");
        go.AddComponent<InventoryUI>();
        go.AddComponent<BuildSystem>();
        go.AddComponent<Harvester>();
    }
}
