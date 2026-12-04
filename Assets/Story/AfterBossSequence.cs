using System.Collections;
using UnityEngine;

// Final 1: Dead Eye yenilince dede evden çıkar, torununu tebrik eder,
// altınla asker tutulabileceğini anlatır ve hediye olarak bir okçu ile bir muhafız gönderir.
// Sonra ayıların yuvalarını kurutma görevini verir; dalgalar devam eder.
public class AfterBossSequence : MonoBehaviour
{
    [System.Serializable]
    public class Line
    {
        public bool dede = true;
        [TextArea(2, 4)] public string text;
        public bool sendSoldiersAfter;
    }

    public WaveSpawner spawner;
    public IntroSequence intro;          // dede görseli, yürüme ve diyalog kutusu buradan
    public SoldierManager barracks;
    public float startDelay = 2f;
    public bool giftSoldiers = true;

    public Line[] lines =
    {
        new Line { dede = true,  text = "Evlat! Dead Eye'ı yere serdin. Dedem görse seninle gurur duyardı." },
        new Line { dede = false, text = "Zor oldu dede ama kale hâlâ ayakta." },
        new Line { dede = true,  text = "Ayılar durmayacak. Topladığın altınla asker tutabilirsin; kaleyi onlar savunsun." },
        new Line { dede = true,  text = "İlk ikisi benden. Okçu duvarları korur, muhafız da içeri sızanı karşılar.", sendSoldiersAfter = true },
        new Line { dede = true,  text = "Daha fazlası için markete uğra. Ama asıl iş seni bekliyor: ormandaki ayı yuvalarını bul ve soylarını kurut!" },
        new Line { dede = false, text = "Söz dede. Kale askerlere emanet." },
    };

    public bool Finished { get; private set; }

    void Start()
    {
        if (spawner == null) spawner = FindFirstObjectByType<WaveSpawner>();
        if (intro == null) intro = FindFirstObjectByType<IntroSequence>();
        if (barracks == null) barracks = FindFirstObjectByType<SoldierManager>();
        if (spawner != null) spawner.OnBossDefeated += OnBossDefeated;
    }

    void OnDestroy()
    {
        if (spawner != null) spawner.OnBossDefeated -= OnBossDefeated;
    }

    void OnBossDefeated()
    {
        GameState.BossDefeated = true;
        spawner.HoldWaves = true;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return new WaitForSeconds(startDelay);

        var playerGo = GameObject.FindGameObjectWithTag("Player");
        var controller = playerGo.GetComponent<PlayerController>();
        var shooter = playerGo.GetComponent<BowShooter>();
        var body = playerGo.GetComponent<Rigidbody2D>();
        var animator = playerGo.GetComponent<Animator>();

        if (controller != null) controller.enabled = false;
        if (shooter != null) shooter.enabled = false;
        if (body != null) body.linearVelocity = Vector2.zero;
        if (animator != null) animator.SetFloat("Speed", 0f);

        if (barracks != null) barracks.Unlock();

        // Dede kapıdan çıkıp oyuncunun yanına gelir
        Transform dede = intro.CreateDede();
        Vector2 door = intro.doorPos;
        Vector2 doorFront = door + Vector2.down * 1.2f;
        yield return intro.Walk(dede, doorFront, intro.walkSpeed);
        Vector2 meet = (Vector2)playerGo.transform.position + Vector2.up * 1.6f;
        yield return intro.Walk(dede, meet, intro.walkSpeed);

        foreach (var line in lines)
        {
            string who = line.dede ? intro.dedeName : intro.playerName;
            Sprite face = line.dede ? intro.dedeFace : intro.playerFace;
            yield return intro.dialogue.ShowLine(who, face, line.text);

            if (line.sendSoldiersAfter && giftSoldiers && barracks != null)
            {
                intro.dialogue.Hide();
                barracks.Hire(SoldierRole.Archer);
                yield return new WaitForSeconds(0.4f);
                barracks.Hire(SoldierRole.Guard);
                yield return new WaitForSeconds(1.2f);
            }
        }
        intro.dialogue.Hide();

        yield return intro.Walk(dede, doorFront, intro.walkSpeed);
        yield return intro.Walk(dede, door, intro.walkSpeed);
        Destroy(dede.gameObject);

        if (controller != null) controller.enabled = true;
        if (shooter != null) shooter.enabled = true;

        Finished = true;
        spawner.HoldWaves = false;
        Notice.Show("Ormana giden yol kalenin kuzeyinde. Kapıdan çık, kaleyi dolanıp yeşil oku takip et.", 6f);
    }
}
