using System.Collections;
using UnityEngine;

// Final 3 sonu: üç ayı yuvası da kapandıktan sonra oyuncu kaleye dönünce oynar.
// Dalgalar durur, kalan ayılar kaçar, dede evden çıkıp torunuyla konuşur, kutlama ve zafer ekranı.
public class EndingSequence : MonoBehaviour
{
    [System.Serializable]
    public class Line
    {
        public bool dede = true;
        [TextArea(2, 4)] public string text;
    }

    public IntroSequence intro;
    public WaveSpawner spawner;
    public GameOverUI gameOver;
    public float startDelay = 1.2f;

    public Line[] lines =
    {
        new Line { dede = true,  text = "Evlat... Ormandan gelen bu sessizlik... Yoksa sen?" },
        new Line { dede = false, text = "Üç yuvayı da kapattım dede. Ayılar bir daha gelmeyecek." },
        new Line { dede = true,  text = "Dedem bu kaleyi bana emanet ettiğinde, bir gün bu günü göreceğimi hiç düşünmezdim." },
        new Line { dede = true,  text = "Artık kale senin evlat. Onu benden de iyi korudun." },
        new Line { dede = true,  text = "Bu gece meşaleleri korkudan değil, bayram için yakacağız!" },
        new Line { dede = false, text = "Dedenin kalesi... artık hepimizin kalesi." },
    };

    void Start()
    {
        if (GameState.ClosedDens.Count < BearDen.TotalDens || GameState.EndingDone) return;
        if (intro == null) intro = FindFirstObjectByType<IntroSequence>();
        if (spawner == null) spawner = FindFirstObjectByType<WaveSpawner>();
        if (gameOver == null) gameOver = FindFirstObjectByType<GameOverUI>();
        if (spawner != null) spawner.HoldWaves = true;

        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        yield return new WaitForSeconds(startDelay);

        // Kalan ayılar kaçar
        foreach (var e in Enemy.All.ToArray())
            if (e != null && !e.IsDead)
            {
                GameFx.Smoke(e.transform.position, 0.8f);
                Destroy(e.gameObject);
            }

        var playerGo = GameObject.FindGameObjectWithTag("Player");
        var controller = playerGo.GetComponent<PlayerController>();
        var shooter = playerGo.GetComponent<BowShooter>();
        var body = playerGo.GetComponent<Rigidbody2D>();
        var animator = playerGo.GetComponent<Animator>();
        if (controller != null) controller.enabled = false;
        if (shooter != null) shooter.enabled = false;
        if (body != null) body.linearVelocity = Vector2.zero;
        if (animator != null) animator.SetFloat("Speed", 0f);

        // Oyuncu ormandan kuzey kapısının dışına gelir; final konuşması avluda, evin önünde olsun
        Vector2 yard = intro.doorPos + Vector2.down * 3.2f;
        GameFx.Smoke(playerGo.transform.position, 0.8f);
        playerGo.transform.position = yard;
        if (body != null) body.position = yard;
        GameFx.Smoke(yard, 0.8f);
        yield return new WaitForSeconds(0.6f);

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
        }
        intro.dialogue.Hide();

        GameState.EndingDone = true;

        // Kutlama: kale üstünde havai fişek gibi patlamalar
        Vector2 c = playerGo.transform.position;
        for (int i = 0; i < 9; i++)
        {
            Vector2 p = c + new Vector2(Random.Range(-7f, 7f), Random.Range(2f, 6f));
            GameFx.Explosion(p, Random.Range(1.2f, 2f));
            GameFx.Shake(0.08f);
            yield return new WaitForSeconds(0.35f);
        }

        if (gameOver != null)
            gameOver.Victory("ZAFER!", "Üç ayı yuvasını kapattın, kale artık güvende.\nDedenin mirası sende yaşıyor.");
    }
}
