using UnityEngine;

public enum DifficultyLevel { Easy = 0, Normal = 1, Hard = 2 }

// Merkezi zorluk sistemi.
// KURAL: Bundan sonra eklenen her sistem sayıları doğrudan yazmak yerine buradan okur.
//   - Hazır çarpanlar: PlayerDamageTaken, EnemyHealth, ColdDrain, Loot, EnemyCount, EnemySpeed, CraftCost
//   - Yeni bir şeye özel değer lazımsa: Difficulty.Pick(kolay, orta, zor)
//     ör. kurt sürüsü boyutu = Difficulty.Pick(2, 3, 5);
public static class Difficulty
{
    const string PrefKey = "difficulty";

    static DifficultyLevel level = DifficultyLevel.Normal;
    static bool loaded;

    public static DifficultyLevel Level
    {
        get { if (!loaded) Load(); return level; }
        set { level = value; loaded = true; PlayerPrefs.SetInt(PrefKey, (int)value); PlayerPrefs.Save(); }
    }

    static void Load()
    {
        loaded = true;
        level = (DifficultyLevel)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 1), 0, 2);
    }

    public static float Pick(float easy, float normal, float hard)
    {
        switch (Level) { case DifficultyLevel.Easy: return easy; case DifficultyLevel.Hard: return hard; default: return normal; }
    }

    public static int Pick(int easy, int normal, int hard)
    {
        switch (Level) { case DifficultyLevel.Easy: return easy; case DifficultyLevel.Hard: return hard; default: return normal; }
    }

    // ---------- Hazır çarpanlar ----------
    public static float PlayerDamageTaken => Pick(0.6f, 1f, 1.5f);   // oyuncunun aldığı tüm hasar (düşman, donma)
    public static float EnemyHealth       => Pick(0.75f, 1f, 1.4f);  // düşman ve boss canı
    public static float EnemySpeed        => Pick(0.9f, 1f, 1.1f);   // yeni düşmanlar kullanmalı
    public static float EnemyCount        => Pick(0.75f, 1f, 1.3f);  // dalga / sürü büyüklüğü
    public static float ColdDrain         => Pick(0.7f, 1f, 1.3f);   // sıcaklığın düşme hızı
    public static float Loot              => Pick(1.25f, 1f, 0.85f); // altın / ganimet miktarı
    public static float CraftCost         => Pick(0.8f, 1f, 1.2f);   // üst seviye tarifler için

    public static string Name(DifficultyLevel l)
    {
        switch (l) { case DifficultyLevel.Easy: return "KOLAY"; case DifficultyLevel.Hard: return "ZOR"; default: return "ORTA"; }
    }

    public static string Description(DifficultyLevel l)
    {
        switch (l)
        {
            case DifficultyLevel.Easy:
                return "Hikâyenin ve keşfin tadını çıkar.\nDüşmanlar daha az vurur, soğuk daha yavaş işler, ganimet bol.";
            case DifficultyLevel.Hard:
                return "Her hata pahalıya patlar.\nDüşmanlar daha sert ve dayanıklı, soğuk acımasız, ganimet kıt.";
            default:
                return "Oyunun tasarlandığı denge.\nHazırlıklı olursan hayatta kalırsın.";
        }
    }

    public static Color Tint(DifficultyLevel l)
    {
        switch (l)
        {
            case DifficultyLevel.Easy: return new Color(0.55f, 0.9f, 0.55f);
            case DifficultyLevel.Hard: return new Color(1f, 0.45f, 0.4f);
            default: return new Color(1f, 0.85f, 0.4f);
        }
    }
}
