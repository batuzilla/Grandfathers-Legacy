using UnityEngine;

// Oyuncu bu alana girince başka sahneye geçer (ör. kalenin kuzey patikası -> açık dünya).
// requiresBoss açıksa Dead Eye yenilene kadar geçit kapalıdır, oyuncu geri itilir.
[RequireComponent(typeof(BoxCollider2D))]
public class SceneExit : MonoBehaviour
{
    public string targetScene = "OpenWorld";
    public string targetSpawn = "FromCastle";
    public bool requiresBoss = true;
    [TextArea(1, 2)] public string lockedMessage = "Dede: \"Önce kaleyi savunmalısın evlat!\"";
    [TextArea(1, 2)] public string arriveMessage = "";
    public Vector2 pushBack = new Vector2(0f, -1.2f);

    float nextWarn;

    void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || SceneTravel.Busy) return;

        if (requiresBoss && !GameState.BossDefeated)
        {
            var rb = other.attachedRigidbody;
            if (rb != null) rb.position += pushBack;
            if (Time.time >= nextWarn)
            {
                nextWarn = Time.time + 2f;
                Notice.Show(lockedMessage);
            }
            return;
        }

        SceneTravel.Go(targetScene, targetSpawn, arriveMessage);
    }

    void OnDrawGizmos()
    {
        var box = GetComponent<BoxCollider2D>();
        if (box == null) return;
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.35f);
        Gizmos.DrawCube(transform.position + (Vector3)box.offset, box.size);
    }
}
