using System.Collections;
using UnityEngine;

// Kale kapısı (portcullis): dalga başlayınca demir parmaklık duvarın içinden aşağı iner,
// yere çarpınca sekip toz kaldırır; dalga bitince titreyip yavaşça yukarı kalkar.
// Kapı bir SpriteMask içinde çizilir, böylece yukarıdayken duvarın içine gizlenmiş görünür.
public class GateController : MonoBehaviour
{
    public WaveSpawner spawner;
    public GameObject gate;
    public Sprite portcullisSprite;

    [Header("Animasyon")]
    public float closeDuration = 0.55f;   // düşüş süresi
    public float openDuration = 1.1f;     // kalkış süresi
    public float liftHeight = 1f;         // açıkken ne kadar yukarıda durur
    public bool reopenAfterWave = false;

    [Header("Ses")]
    public AudioClip slamSfx;

    Vector3 closedPos;
    Collider2D[] gateCols;
    WallSegment gateWall;
    Coroutine anim;

    void Reset()
    {
#if UNITY_EDITOR
        portcullisSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Walls/Portcullis.png");
        slamSfx = EditorClipFinder.Find("Sfx_HouseHit");
#endif
    }

    void Awake()
    {
        if (gate == null) return;
        closedPos = gate.transform.position;
        gateCols = gate.GetComponentsInChildren<Collider2D>(true);
        gateWall = gate.GetComponent<WallSegment>();

        // Oyuncu ve askerler (Friendly katmanı) kapıdan geçebilir, ayılar geçemez.
        // Katman ayarı, collider açılıp kapansa da kaybolmaz (IgnoreCollision'dan farklı olarak).
        int friendly = LayerMask.NameToLayer("Friendly");
        if (friendly >= 0) Physics2D.IgnoreLayerCollision(gate.layer, friendly, true);

        var sr = gate.GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (portcullisSprite != null)
            {
                sr.drawMode = SpriteDrawMode.Simple;
                sr.sprite = portcullisSprite;
            }
            sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            BuildMask(sr.bounds.size);
        }
        gate.SetActive(false);
    }

    // Kapının kapalı halinin kapladığı alan kadar bir maske: dışında kalan kısım görünmez.
    void BuildMask(Vector2 size)
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        var go = new GameObject("GateMask");
        go.transform.position = closedPos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var mask = go.AddComponent<SpriteMask>();
        mask.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }

    void OnEnable()
    {
        if (spawner == null) return;
        spawner.OnWaveStarted += Close;
        spawner.OnWaveEnded += OnWaveEnded;
    }

    void OnDisable()
    {
        if (spawner == null) return;
        spawner.OnWaveStarted -= Close;
        spawner.OnWaveEnded -= OnWaveEnded;
    }

    void OnWaveEnded()
    {
        // Kırılan kapıyı dede her dalganın sonunda onarır
        if (gateWall != null && gateWall.IsBroken)
        {
            gateWall.Repair();
            GameFx.Smoke(closedPos, 1f);
            Notice.Show("Dede kırılan kapıyı onardı.", 3f);
        }
        if (!reopenAfterWave || gate == null || !gate.activeSelf) return;
        Play(Raise());
    }

    void Close()
    {
        if (gate == null || gate.activeSelf) return;
        // Duvar kaydı (yol bulma) kapalı konumda yapılsın diye önce yerinde aktif et.
        gate.transform.position = closedPos;
        gate.SetActive(true);
        IgnorePlayer();
        Play(Drop());
    }

    void Play(IEnumerator routine)
    {
        if (anim != null) StopCoroutine(anim);
        anim = StartCoroutine(routine);
    }

    void SetSolid(bool on)
    {
        bool broken = gateWall != null && gateWall.IsBroken;
        foreach (var c in gateCols) if (c != null) c.enabled = on && !broken;
    }

    IEnumerator Drop()
    {
        Vector3 top = closedPos + Vector3.up * liftHeight;
        SetSolid(false);
        gate.transform.position = top;

        float t = 0f;
        while (t < closeDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / closeDuration);
            float e = k * k;                          // ağırlıkla hızlanarak düşer
            gate.transform.position = Vector3.LerpUnclamped(top, closedPos, e);
            if (k > 0.75f) SetSolid(true);
            yield return null;
        }
        gate.transform.position = closedPos;
        SetSolid(true);

        // Çarpma anı: toz, ekran sarsıntısı, ses
        Vector3 foot = closedPos + Vector3.down * 0.45f;
        GameFx.Smoke(foot + Vector3.left * 1.1f, 0.8f);
        GameFx.Smoke(foot, 0.7f);
        GameFx.Smoke(foot + Vector3.right * 1.1f, 0.8f);
        GameFx.Shake(0.25f);
        if (slamSfx != null) AudioManager.Play(slamSfx, 0.9f);

        // Küçük sekme
        float b = 0f;
        while (b < 0.18f)
        {
            b += Time.deltaTime;
            float k = Mathf.Clamp01(b / 0.18f);
            gate.transform.position = closedPos + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.08f;
            yield return null;
        }
        gate.transform.position = closedPos;
        anim = null;
    }

    IEnumerator Raise()
    {
        // Zincirler gerilir: kısa titreme
        float s = 0f;
        while (s < 0.3f)
        {
            s += Time.deltaTime;
            gate.transform.position = closedPos + new Vector3(Random.Range(-0.025f, 0.025f), 0f, 0f);
            yield return null;
        }
        SetSolid(false);

        Vector3 top = closedPos + Vector3.up * liftHeight;
        float t = 0f;
        while (t < openDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / openDuration);
            float e = k < 0.5f ? 2f * k * k : 1f - Mathf.Pow(-2f * k + 2f, 2f) / 2f;   // yumuşak başla, yumuşak dur
            gate.transform.position = Vector3.Lerp(closedPos, top, e);
            yield return null;
        }

        // Kaydı kapalı konumdan silebilmek için yerine koyup kapat
        gate.transform.position = closedPos;
        gate.SetActive(false);
        anim = null;
    }

    void IgnorePlayer()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;
        var playerCols = player.GetComponentsInChildren<Collider2D>();
        foreach (var g in gateCols)
            foreach (var p in playerCols)
                if (g != null && p != null) Physics2D.IgnoreCollision(g, p, true);
    }
}
