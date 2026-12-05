using System.Collections;
using UnityEngine;

// İlk dalga bitince Tüccar Dayı güneyden yürüyerek gelir, evin yanına dükkânını kurar.
// Sonraki girişlerde dükkân ve tüccar yerinde durur.
public class MerchantArrival : MonoBehaviour
{
    public DialogueUI dialogue;
    public WaveSpawner spawner;
    public IntroSequence intro;        // yürüme yardımcısı için

    public Texture2D merchantSheet;
    public Sprite merchantFace;
    public Sprite playerFace;
    public string merchantName = "Tüccar Dayı";
    public string playerName = "Ben";

    public Vector2 enterFrom = new Vector2(-0.5f, -15f);
    public Vector2 preferredSpot = new Vector2(-4.5f, -1.5f);
    public float walkSpeed = 2.2f;

    [System.Serializable]
    public class Line { public bool merchant = true; [TextArea(2, 4)] public string text; }

    // Metinler yapay zekayla yazıldı (oyun sonunda yapılacak listeye girecek).
    public Line[] arrivalLines =
    {
        new Line { merchant = true,  text = "Selamün aleyküm evlat! Ayılarla nasıl kapıştığını tepeden izledim, maşallah sana." },
        new Line { merchant = false, text = "Aleyküm selam dayı. Sen kimsin, nereden çıktın?" },
        new Line { merchant = true,  text = "Ben gezgin tüccarım. Yollar tekin değil, bu ev de sağlam duruyor. Dükkânımı tam buraya açıyorum!" },
        new Line { merchant = true,  text = "Evini, duvarlarını benden tamir ettirirsin. Asker de bulurum, iksir de. Kesende altın olsun yeter." },
        new Line { merchant = false, text = "Anlaştık dayı, hoş geldin!" },
    };
    public Line[] afterLines =
    {
        new Line { merchant = true, text = "Dükkân açıldı! Yanıma gel, [E] ile alışveriş yapalım." },
    };

    Transform merchant;

    void Start()
    {
        if (spawner == null) spawner = FindFirstObjectByType<WaveSpawner>();
        if (GameState.MerchantArrived)
        {
            BuildingParts.Market(GameState.MerchantPos);
            merchant = CreateMerchant(StandPos(GameState.MerchantPos));
            return;
        }
        if (spawner != null) spawner.OnWaveEnded += OnWaveEnded;
    }

    void OnDestroy()
    {
        if (spawner != null) spawner.OnWaveEnded -= OnWaveEnded;
    }

    void OnWaveEnded()
    {
        if (GameState.MerchantArrived || spawner.WaveNumber < 1) return;
        spawner.OnWaveEnded -= OnWaveEnded;
        StartCoroutine(Arrive());
    }

    static Vector2 StandPos(Vector2 spot) { return spot + new Vector2(1.9f, -0.6f); }

    // Dükkân için evin yakınında boş bir yer bul
    Vector2 FindSpot()
    {
        var candidates = new[]
        {
            preferredSpot, new Vector2(3.5f, -1.5f), new Vector2(-5f, 1.5f), new Vector2(4f, 1.5f),
            new Vector2(-4.5f, -4.5f), new Vector2(3.5f, -4.5f), new Vector2(-7f, -1f), new Vector2(6f, -1f),
        };
        foreach (var c in candidates)
        {
            bool free = true;
            foreach (var h in Physics2D.OverlapBoxAll(c, new Vector2(3.2f, 2.2f), 0f))
            {
                if (h.isTrigger) continue;
                if (h.CompareTag("Player") || h.GetComponent<Enemy>() != null) continue;
                free = false; break;
            }
            if (free) return c;
        }
        return preferredSpot;
    }

    IEnumerator Arrive()
    {
        if (spawner != null) spawner.HoldWaves = true;
        yield return new WaitForSeconds(2.5f);

        var playerGo = GameObject.FindGameObjectWithTag("Player");
        var controller = playerGo != null ? playerGo.GetComponent<PlayerController>() : null;
        var shooter = playerGo != null ? playerGo.GetComponent<BowShooter>() : null;
        var body = playerGo != null ? playerGo.GetComponent<Rigidbody2D>() : null;
        var animator = playerGo != null ? playerGo.GetComponent<Animator>() : null;
        if (controller != null) controller.enabled = false;
        if (shooter != null) shooter.enabled = false;
        if (body != null) body.linearVelocity = Vector2.zero;
        if (animator != null) animator.SetFloat("Speed", 0f);

        Vector2 spot = FindSpot();
        merchant = CreateMerchant(enterFrom);
        Vector2 stand = StandPos(spot);
        yield return Walk(merchant, new Vector2(enterFrom.x, stand.y), walkSpeed);
        yield return Walk(merchant, stand, walkSpeed);

        foreach (var l in arrivalLines)
            yield return dialogue.ShowLine(l.merchant ? merchantName : playerName, l.merchant ? merchantFace : playerFace, l.text);
        dialogue.Hide();

        // Dükkân kurulur
        GameFx.Smoke(spot, 2.2f);
        GameFx.Shake(0.1f);
        yield return new WaitForSeconds(0.25f);
        BuildingParts.Market(spot);
        GameState.MerchantArrived = true;
        GameState.MerchantPos = spot;
        yield return new WaitForSeconds(0.6f);

        foreach (var l in afterLines)
            yield return dialogue.ShowLine(l.merchant ? merchantName : playerName, l.merchant ? merchantFace : playerFace, l.text);
        dialogue.Hide();

        if (controller != null) controller.enabled = true;
        if (shooter != null) shooter.enabled = true;
        if (spawner != null) spawner.HoldWaves = false;
    }

    Transform CreateMerchant(Vector2 pos)
    {
        var go = new GameObject("TuccarDayi");
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 2;
        var a = go.AddComponent<DirectionalSheetAnimator>();
        a.sheet = merchantSheet;
        a.downColumn = 0;
        a.upColumn = 1;
        a.leftColumn = 2;
        a.rightColumn = 3;
        a.walkFrames = 4;
        return go.transform;
    }

    IEnumerator Walk(Transform t, Vector2 to, float speed)
    {
        if (intro != null) { yield return intro.Walk(t, to, speed); yield break; }
        while (t != null && Vector2.Distance(t.position, to) > 0.05f)
        {
            t.position = Vector2.MoveTowards(t.position, to, speed * Time.deltaTime);
            yield return null;
        }
    }
}
