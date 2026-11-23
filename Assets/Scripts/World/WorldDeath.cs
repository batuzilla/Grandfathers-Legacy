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
        int lost = Mathf.FloorToInt(Coin.Total * coinPenalty);
        Coin.Spend(lost);
        GameState.PlayerHealth = -1f;   // kalede tam canla uyan
        SceneTravel.Go(castleScene, "FromWorld",
            "Ormanda bayıldın... Dede seni kaleye taşıdı." + (lost > 0 ? " (" + lost + " altın kayboldu)" : ""));
    }
}
