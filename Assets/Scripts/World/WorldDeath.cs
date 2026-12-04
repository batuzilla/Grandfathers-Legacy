using System.Collections;
using UnityEngine;

// Açık dünyada ölürsen oyun bitmez: dede seni kaleye taşır, altınının bir kısmını kaybedersin.
public class WorldDeath : MonoBehaviour
{
    [Range(0f, 1f)] public float coinPenalty = 0.25f;
    public string castleScene = "SampleScene";
    public float delay = 1.5f;

    Health player;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.GetComponent<Health>();
        if (player != null) player.OnDied += OnDied;
    }

    void OnDestroy()
    {
        if (player != null) player.OnDied -= OnDied;
    }

    void OnDied()
    {
        StartCoroutine(Return());
    }

    IEnumerator Return()
    {
        yield return new WaitForSeconds(delay);

        // Bu dünyada bir kamp ateşi yaktıysan orada uyanırsın
        if (GameState.CheckpointScene == UnityEngine.SceneManagement.SceneManager.GetActiveScene().name)
        {
            var go = player.gameObject;
            var rb = go.GetComponent<Rigidbody2D>();
            go.transform.position = GameState.CheckpointPos;
            if (rb != null) { rb.position = GameState.CheckpointPos; rb.linearVelocity = Vector2.zero; }
            player.Revive(player.maxHealth * 0.6f);
            var pc = go.GetComponent<PlayerController>(); if (pc != null) pc.enabled = true;
            var bs = go.GetComponent<BowShooter>(); if (bs != null) bs.enabled = true;
            var sr = go.GetComponent<SpriteRenderer>(); if (sr != null) sr.color = Color.white;
            go.transform.localScale = Vector3.one;
            ColdClimate.Warmth = 70f;
            GameFx.Smoke(GameState.CheckpointPos, 1f);
            Notice.Show("Son yaktığın kamp ateşinin başında uyandın.", 3.5f);
            yield break;
        }

        int lost = Mathf.FloorToInt(Coin.Total * coinPenalty);
        Coin.Spend(lost);
        GameState.PlayerHealth = -1f;   // kalede tam canla uyan
        SceneTravel.Go(castleScene, "FromWorld",
            "Ormanda bayıldın... Dede seni kaleye taşıdı." + (lost > 0 ? " (" + lost + " altın kayboldu)" : ""));
    }
}
