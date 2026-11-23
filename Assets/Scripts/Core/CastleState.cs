using UnityEngine;

// Kale sahnesinin durumunu kaydeder ve geri yükler.
// Oyuncu açık dünyadayken kale "arka planda" savaşmaya devam eder: dönüşte geçen süreye göre
// kaç dalga geldiği, askerlerin kaçını durdurduğu, evin ne kadar hasar aldığı hesaplanır.
// Askerlerin topladığı altınlar avluya bırakılır.
public class CastleState : MonoBehaviour
{
    public WaveSpawner spawner;
    public Health house;
    public SoldierManager barracks;
    public Coin coinPrefab;

    [Header("Yokken simülasyon")]
    public float secondsPerWave = 55f;    // mola + savaş ortalaması
    public float archerPower = 4f;        // dalga başına durdurduğu ayı
    public float guardPower = 3f;
    public float wallPower = 2f;          // sağlam duvarlar da birkaç ayıyı oyalar
    public float damagePerLeak = 12f;     // durdurulamayan ayı başına ev hasarı
    [Range(0f, 1f)] public float minHouseRatio = 0.25f;   // yokken ev bunun altına düşmez
    public int coinsPerBear = 2;
    public Vector2 lootCenter = new Vector2(-0.47f, -3.95f);
    public float lootRadius = 2.2f;
    public int maxCoinObjects = 30;

    void Start()
    {
        if (spawner == null) spawner = FindFirstObjectByType<WaveSpawner>();
        if (house == null) { var go = GameObject.Find("CastleTarget"); if (go != null) house = go.GetComponent<Health>(); }
        if (barracks == null) barracks = FindFirstObjectByType<SoldierManager>();

        if (GameState.CastleSaved && GameState.IntroDone) Restore();
    }

    // ---------------- Kaydet ----------------

    public void Save()
    {
        GameState.CastleSaved = true;
        GameState.LeftCastleAt = Time.time;
        GameState.WaveNumber = spawner != null ? spawner.WaveNumber : 0;
        GameState.HouseHealth = house != null ? house.Current : 0f;

        GameState.WallHealth.Clear();
        foreach (var w in FindObjectsByType<WallSegment>(FindObjectsSortMode.None))
        {
            if (w.name == "Gate") continue;
            var h = w.GetComponent<Health>();
            GameState.WallHealth[Pathfinder.WorldCell(w.transform.position)] = w.IsBroken ? 0f : h.Current;
        }

        if (barracks != null) barracks.SaveTo(GameState.ArcherPosts, GameState.GuardPosts);
    }

    // ---------------- Geri yükle ----------------

    void Restore()
    {
        if (house != null) SetHealth(house, GameState.HouseHealth);

        foreach (var w in FindObjectsByType<WallSegment>(FindObjectsSortMode.None))
        {
            if (w.name == "Gate") continue;
            float hp;
            if (GameState.WallHealth.TryGetValue(Pathfinder.WorldCell(w.transform.position), out hp))
                SetHealth(w.GetComponent<Health>(), hp);
        }

        if (barracks != null)
        {
            foreach (int i in GameState.ArcherPosts) barracks.PlaceInstant(SoldierRole.Archer, i);
            foreach (int i in GameState.GuardPosts) barracks.PlaceInstant(SoldierRole.Guard, i);
        }

        string report = Simulate(Time.time - GameState.LeftCastleAt);
        if (!string.IsNullOrEmpty(report)) Notice.Show(report, 7f);

        if (spawner != null) spawner.ResumeAt(GameState.WaveNumber, spawner.breakTime);
    }

    static void SetHealth(Health h, float target)
    {
        if (h == null) return;
        float dmg = h.Current - target;
        if (dmg > 0.01f) h.TakeDamage(dmg);
    }

    string Simulate(float elapsed)
    {
        int waves = Mathf.FloorToInt(elapsed / secondsPerWave);
        if (waves <= 0 || spawner == null) return "";

        int archers = GameState.ArcherPosts.Count;
        int guards = GameState.GuardPosts.Count;
        float defense = archers * archerPower + guards * guardPower + wallPower;

        int totalBears = 0, killed = 0;
        float houseDamage = 0f;
        for (int i = 1; i <= waves; i++)
        {
            int wave = GameState.WaveNumber + i;
            int regular = Mathf.Max(1, wave - 1);
            int count = spawner.enemyCount + (regular - 1) * spawner.countIncrease;
            int stopped = Mathf.Min(count, Mathf.FloorToInt(defense));
            totalBears += count;
            killed += stopped;
            houseDamage += (count - stopped) * damagePerLeak;
        }
        GameState.WaveNumber += waves;

        // Ev hasarı (yokken kale tamamen düşmez)
        float actualDamage = 0f;
        if (house != null && houseDamage > 0f)
        {
            float floor = house.maxHealth * minHouseRatio;
            actualDamage = Mathf.Min(houseDamage, Mathf.Max(0f, house.Current - floor));
            if (actualDamage > 0f) house.TakeDamage(actualDamage);
        }

        // Altınlar avluya
        int coins = killed * coinsPerBear;
        DropLoot(coins);

        string msg = "Sen yokken " + waves + " dalga geldi. Askerler " + killed + "/" + totalBears + " ayıyı durdurdu";
        msg += coins > 0 ? " ve " + coins + " altın topladı, avluda seni bekliyor!" : ".";
        if (actualDamage > 0f) msg += "\nEv " + Mathf.RoundToInt(actualDamage) + " hasar aldı, marketten onarabilirsin.";
        return msg;
    }

    void DropLoot(int coins)
    {
        if (coins <= 0 || coinPrefab == null) return;
        int objects = Mathf.Min(coins, maxCoinObjects);
        int per = coins / objects;
        int extra = coins - per * objects;
        for (int i = 0; i < objects; i++)
        {
            Vector2 p = lootCenter + Random.insideUnitCircle * lootRadius;
            var c = Instantiate(coinPrefab, p, Quaternion.identity);
            c.value = per + (i < extra ? 1 : 0);
        }
    }
}
