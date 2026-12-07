using System.Collections.Generic;
using UnityEngine;

// Asker kışlası: boss yenilince açılır. Marketten tutulan okçu ve muhafızları
// güney yolundan yürüterek boş nöbet noktalarına yerleştirir.
public class SoldierManager : MonoBehaviour
{
    public static SoldierManager Instance { get; private set; }
    public static bool Unlocked { get; private set; }

    public Soldier archerPrefab;
    public Soldier guardPrefab;

    [Header("Nöbet noktaları")]
    public Vector2[] archerPosts =
    {
        new Vector2(-5.47f, 7.05f), new Vector2(4.53f, 7.05f),
        new Vector2(-9.47f, -5.95f), new Vector2(7.53f, -5.95f),
    };
    public Vector2[] guardPosts =
    {
        new Vector2(-0.47f, -0.95f), new Vector2(-5.47f, 0.05f), new Vector2(4.53f, 0.05f),
    };

    [Header("Askerlerin geldiği yer (kale kapısının iç tarafı)")]
    public Vector2 entryPoint = new Vector2(-0.47f, -5.2f);

    readonly Dictionary<int, Soldier> archers = new Dictionary<int, Soldier>();
    readonly Dictionary<int, Soldier> guards = new Dictionary<int, Soldier>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Unlocked = false; }

    public static void ResetForNewGame() { Unlocked = false; }
    public static void SetUnlocked(bool v) { Unlocked = v; }   // kayıttan yükleme

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Unlock()
    {
        Unlocked = true;
    }

    public int Count(SoldierRole role)
    {
        return role == SoldierRole.Archer ? archers.Count : guards.Count;
    }

    public int Capacity(SoldierRole role)
    {
        return role == SoldierRole.Archer ? archerPosts.Length : guardPosts.Length;
    }

    public bool HasFreePost(SoldierRole role)
    {
        return Count(role) < Capacity(role);
    }

    // Boş bir noktaya asker gönderir. Başarılıysa true.
    public bool Hire(SoldierRole role)
    {
        var posts = role == SoldierRole.Archer ? archerPosts : guardPosts;
        var taken = role == SoldierRole.Archer ? archers : guards;
        var prefab = role == SoldierRole.Archer ? archerPrefab : guardPrefab;
        if (prefab == null) return false;

        for (int i = 0; i < posts.Length; i++)
        {
            if (taken.ContainsKey(i)) continue;

            Vector2 spawn = entryPoint + new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(-0.4f, 0.4f));
            var s = Instantiate(prefab, spawn, Quaternion.identity);
            s.SetPost(posts[i]);
            taken[i] = s;
            IgnoreFriendlyCollisions(s);
            GameFx.Smoke(spawn, 0.6f);
            return true;
        }
        return false;
    }

    // Kale kaydı: hangi nöbet noktalarında asker var
    public void SaveTo(List<int> archerPostsOut, List<int> guardPostsOut)
    {
        archerPostsOut.Clear(); archerPostsOut.AddRange(archers.Keys);
        guardPostsOut.Clear(); guardPostsOut.AddRange(guards.Keys);
    }

    // Kaleye dönünce askerleri yürütmeden doğrudan noktalarına koy
    public void PlaceInstant(SoldierRole role, int postIndex)
    {
        var posts = role == SoldierRole.Archer ? archerPosts : guardPosts;
        var taken = role == SoldierRole.Archer ? archers : guards;
        var prefab = role == SoldierRole.Archer ? archerPrefab : guardPrefab;
        if (prefab == null || postIndex < 0 || postIndex >= posts.Length || taken.ContainsKey(postIndex)) return;
        var s = Instantiate(prefab, posts[postIndex], Quaternion.identity);
        s.SetPost(posts[postIndex]);
        taken[postIndex] = s;
        IgnoreFriendlyCollisions(s);
    }

    public void OnSoldierDied(Soldier s)
    {
        Remove(archers, s);
        Remove(guards, s);
    }

    static void Remove(Dictionary<int, Soldier> map, Soldier s)
    {
        int key = -1;
        foreach (var kv in map) if (kv.Value == s) { key = kv.Key; break; }
        if (key >= 0) map.Remove(key);
    }

    // Askerler oyuncuyu itmesin ve kapalı kale kapısından geçebilsin.
    static void IgnoreFriendlyCollisions(Soldier s)
    {
        var mine = s.GetComponentsInChildren<Collider2D>();
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) Ignore(mine, player.GetComponentsInChildren<Collider2D>());

        var gate = FindFirstObjectByType<GateController>();
        if (gate != null && gate.gate != null) Ignore(mine, gate.gate.GetComponentsInChildren<Collider2D>(true));

        foreach (var other in Soldier.All)
            if (other != null && other != s) Ignore(mine, other.GetComponentsInChildren<Collider2D>());
    }

    static void Ignore(Collider2D[] a, Collider2D[] b)
    {
        foreach (var x in a) foreach (var y in b) if (x != null && y != null) Physics2D.IgnoreCollision(x, y, true);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        foreach (var p in archerPosts) Gizmos.DrawWireSphere(p, 0.4f);
        Gizmos.color = Color.yellow;
        foreach (var p in guardPosts) Gizmos.DrawWireSphere(p, 0.4f);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(entryPoint, 0.5f);
    }
}
