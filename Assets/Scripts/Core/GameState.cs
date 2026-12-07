using System.Collections.Generic;
using UnityEngine;

// Sahneler arası taşınan oyun durumu (kale <-> açık dünya).
// Static olduğu için sahne değişince silinmez; yeni oyunda NewGame() ile sıfırlanır.
public static class GameState
{
    // ---------- Hikaye ----------
    public static bool IntroDone;        // giriş + öğretici + ayı sahnesi bitti
    public static bool BossDefeated;     // Dead Eye yenildi (açık dünya kapısı açılır)
    public static readonly HashSet<string> ClosedDens = new HashSet<string>();   // Final 3: kapatılan ayı yuvaları
    public static bool EndingDone;       // final sahnesi oynandı
    public static readonly HashSet<string> ClearedWorlds = new HashSet<string>();   // içi temizlenen yuva dünyaları (kalkan düşer)

    // ---------- Oyuncu ----------
    public static float PlayerHealth = -1f;     // -1: kayıt yok
    public static Sprite[] Inventory;
    public static int[] InventoryCounts;
    public static int InventorySelected;
    public static string[] InventoryKeys;      // diskten yüklenen el çantası (sprite yerine anahtar: bow/arrow/isim)
    public static float PlaySeconds;           // toplam oynama süresi (kayıt yuvasında gösterilir)

    // ---------- Sahne geçişi ----------
    public static string SpawnId = "";          // yeni sahnede oyuncunun doğacağı SpawnPoint
    public static string PendingMessage = "";   // yeni sahne açılınca gösterilecek bildirim

    // ---------- Kale (oyuncu dışarıdayken) ----------
    public static bool CastleSaved;
    public static float LeftCastleAt;
    public static int WaveNumber;
    public static float HouseHealth;
    public static readonly Dictionary<Vector2Int, float> WallHealth = new Dictionary<Vector2Int, float>();
    public static readonly List<int> ArcherPosts = new List<int>();
    public static readonly List<int> GuardPosts = new List<int>();

    // ---------- Hayatta kalma ----------
    public class PlacedBuild { public string scene, id; public Vector2 pos; }
    public static readonly Dictionary<string, HashSet<Vector3Int>> RemovedTiles = new Dictionary<string, HashSet<Vector3Int>>();   // kesilen ağaç / kırılan kaya (z=1 kaya)
    public static readonly List<PlacedBuild> Placed = new List<PlacedBuild>();
    public static string CheckpointScene = "";
    public static bool StarterKitGiven;   // kalede ilk malzemeler verildi mi
    public static bool MerchantArrived;   // Tüccar Dayı dükkânını kurdu mu
    public static Vector2 MerchantPos;
    public static bool BridgeRepaired;
    public static bool SmithArrived;      // Demirci Usta köye yerleşti mi
    public static int WeaponTier;         // demircide geliştirilen silah seviyesi (0-2)
    public static int Day = 1;            // gece-gündüz döngüsü
    public static float DayTime;          // 0..1 (0 = 06:00, 1 = 02:00, bkz. GameClock)
    public static string Armor = "";     // giyilen zırh (envanterdeki karakter yuvası): "furcoat"
    public static int BloodMoons;         // atlatılan Kanlı Ay sayısı
    public static int HouseLevel = 1;     // ev seviyesi (1-3): yeni yapılar açar
    public static readonly HashSet<int> JournalPages = new HashSet<int>();      // bulunan dede günlüğü sayfaları
    public static readonly HashSet<string> QuestsDone = new HashSet<string>();
    public static readonly HashSet<string> Villagers = new HashSet<string>();
    public static readonly HashSet<string> TipsShown = new HashSet<string>();   // gösterilen öğretici ipuçları   // köye yerleşen NPC'ler (farmer, hunter, healer)
    public static readonly Dictionary<int, float> FarmPlantedAt = new Dictionary<int, float>();   // tarla no -> ekim zamanı (Time.time)
    public static int Harvests;    // kuzey nehrindeki köprü tamir edildi mi
    public static Vector2 CheckpointPos;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init() { NewGame(); }

    // Ana menüden "Oyna" veya "Yeniden dene" denince çağrılır.
    public static void NewGame()
    {
        IntroDone = false;
        BossDefeated = false;
        ClosedDens.Clear();
        EndingDone = false;
        ClearedWorlds.Clear();
        RemovedTiles.Clear();
        Placed.Clear();
        CheckpointScene = "";
        Bag.Clear();
        PlayerHealth = -1f;
        Inventory = null;
        InventoryCounts = null;
        InventorySelected = 0;
        InventoryKeys = null;
        PlaySeconds = 0f;
        SpawnId = "";
        PendingMessage = "";
        CastleSaved = false;
        LeftCastleAt = 0f;
        WaveNumber = 0;
        HouseHealth = 0f;
        WallHealth.Clear();
        ArcherPosts.Clear();
        GuardPosts.Clear();
        Coin.ResetTotal();
        Progression.Reset();
        StarterKitGiven = false;
        MerchantArrived = false;
        BridgeRepaired = false;
        SmithArrived = false;
        WeaponTier = 0;
        Day = 1;
        DayTime = 0f;
        Armor = "";
        BloodMoons = 0;
        HouseLevel = 1;
        JournalPages.Clear();
        QuestsDone.Clear();
        Villagers.Clear();
        TipsShown.Clear();
        FarmPlantedAt.Clear();
        Harvests = 0;
        SoldierManager.ResetForNewGame();
    }

    // Sahne değişmeden önce oyuncunun canını ve envanterini kaydeder.
    public static void SavePlayer()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
        {
            var h = p.GetComponent<Health>();
            if (h != null) PlayerHealth = h.IsDead ? -1f : h.Current;
        }
        if (InventoryController.Instance != null) InventoryController.Instance.SaveTo();
    }
}
