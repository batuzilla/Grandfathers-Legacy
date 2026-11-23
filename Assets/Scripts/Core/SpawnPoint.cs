using UnityEngine;

// Sahneye girişte oyuncunun konacağı nokta. Sahne açılınca GameState.SpawnId ile eşleşen nokta kullanılır.
// Ayrıca oyuncunun kayıtlı canını ve envanterini geri yükler ve bekleyen bildirimi gösterir.
public class SpawnPoint : MonoBehaviour
{
    public string id = "FromCastle";

    void Start()
    {
        if (string.IsNullOrEmpty(GameState.SpawnId) || GameState.SpawnId != id) return;

        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            p.transform.position = transform.position;
            var rb = p.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.position = transform.position; rb.linearVelocity = Vector2.zero; }

            var h = p.GetComponent<Health>();
            if (h != null && GameState.PlayerHealth > 0f) h.Revive(GameState.PlayerHealth);
        }

        if (!string.IsNullOrEmpty(GameState.PendingMessage))
        {
            Notice.Show(GameState.PendingMessage, 5f);
            GameState.PendingMessage = "";
        }
        GameState.SpawnId = "";
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
    }
}
