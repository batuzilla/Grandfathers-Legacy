using System.Collections.Generic;
using UnityEngine;

// Açık dünyadaki ayı bölgeleri: her bölgede belirli sayıda ayı dolaşır,
// ölenlerin yerine bir süre sonra yenisi gelir. (Final 3'te bölgeler ayı yuvasına bağlanacak.)
public class WorldBearSpawner : MonoBehaviour
{
    [System.Serializable]
    public class Zone
    {
        public string name = "Bölge";
        public Vector2 center;
        public float radius = 4f;
        public int count = 3;
        public float respawnDelay = 30f;
        [HideInInspector] public List<Enemy> alive = new List<Enemy>();
        [HideInInspector] public float nextSpawn;
    }

    public Enemy bearPrefab;
    public float detectRange = 6f;
    public Zone[] zones;

    void Start()
    {
        if (GameState.ClosedDens.Count >= BearDen.TotalDens) { enabled = false; return; }   // yuvalar bitti: orman sakin
        foreach (var z in zones)
            for (int i = 0; i < z.count; i++) Spawn(z);
    }

    void Update()
    {
        if (GameState.ClosedDens.Count >= BearDen.TotalDens) return;
        foreach (var z in zones)
        {
            z.alive.RemoveAll(e => e == null || e.IsDead);
            if (z.alive.Count >= z.count) { z.nextSpawn = Time.time + z.respawnDelay; continue; }
            if (Time.time >= z.nextSpawn)
            {
                Spawn(z);
                z.nextSpawn = Time.time + z.respawnDelay;
            }
        }
    }

    void Spawn(Zone z)
    {
        if (bearPrefab == null) return;
        Vector2 p = z.center + Random.insideUnitCircle * z.radius * 0.7f;
        var e = Instantiate(bearPrefab, p, Quaternion.identity);
        e.castleTarget = null;
        e.wanderRadius = z.radius;
        e.detectRange = detectRange;
        z.alive.Add(e);

        var hp = e.GetComponent<Health>();
        float last = hp.Current;
        hp.OnChanged += (c, m) => { if (c < last) GameAudio.EnemyHit(); last = c; };
        hp.OnDied += () => GameAudio.EnemyDie();
    }

    void OnDrawGizmosSelected()
    {
        if (zones == null) return;
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.8f);
        foreach (var z in zones) Gizmos.DrawWireSphere(z.center, z.radius);
    }
}
