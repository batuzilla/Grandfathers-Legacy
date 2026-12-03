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

    // ---------- Oyuncu ----------
    public static float PlayerHealth = -1f;     // -1: kayıt yok
    public static Sprite[] Inventory;
    public static int[] InventoryCounts;
    public static int InventorySelected;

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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init() { NewGame(); }

    // Ana menüden "Oyna" veya "Yeniden dene" denince çağrılır.
    public static void NewGame()
    {
        IntroDone = false;
        BossDefeated = false;
        ClosedDens.Clear();
        EndingDone = false;
        PlayerHealth = -1f;
        Inventory = null;
        InventoryCounts = null;
        InventorySelected = 0;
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
