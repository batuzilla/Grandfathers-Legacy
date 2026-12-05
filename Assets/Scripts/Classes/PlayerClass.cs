using UnityEngine;
using UnityEngine.SceneManagement;

// Seçili sınıf. Menüde seçilir, sahneler arası kalır, PlayerPrefs'e de yazılır.
public static class PlayerClass
{
    const string PrefKey = "playerClass";
    static ClassDatabase db;
    static string currentId;

    public static ClassDatabase Database
    {
        get { if (db == null) db = Resources.Load<ClassDatabase>("Classes/ClassDatabase"); return db; }
    }

    public static ClassInfo[] All => Database != null ? Database.classes : new ClassInfo[0];

    public static ClassInfo Current
    {
        get
        {
            var all = All;
            if (all.Length == 0) return null;
            if (string.IsNullOrEmpty(currentId)) currentId = PlayerPrefs.GetString(PrefKey, all[0].id);
            foreach (var c in all) if (c.id == currentId) return c;
            return all[0];
        }
    }

    public static void Select(string id)
    {
        currentId = id;
        PlayerPrefs.SetString(PrefKey, id);
        PlayerPrefs.Save();
    }

    public static bool UsesBow => Current == null || Current.attack == AttackStyle.Bow;
    public static float SpeedMul => (Current != null ? Current.speedMul : 1f) * (ClassWeapon.Blocking ? SkillBuffs.BlockSpeed : 1f) * SkillBuffs.Speed;
    public static float DamageMul => (Current != null ? Current.damageMul : 1f) * WeaponTier.DamageMul;
    public static float DamageTakenMul => (Current != null ? Current.damageTakenMul : 1f) * (ClassWeapon.Blocking && Current != null ? (SkillBuffs.BlockDamage >= 0f ? SkillBuffs.BlockDamage : Current.blockDamage) : 1f) * SkillBuffs.DamageTaken;

    // Çantada / yerde silah eşyası yerine sınıfın silah ikonunu göster
    public static Sprite WeaponIcon(Sprite fallback) { var c = Current; return c != null && !UsesBow && WeaponTier.Icon(c) != null ? WeaponTier.Icon(c) : fallback; }

    // Her sahne yüklenince oyuncuya sınıfı uygula (sahne dosyalarına dokunmadan).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p == null) return;
        ApplyTo(p);
    }

    public static void ApplyTo(GameObject player)
    {
        var c = Current;
        if (c == null) return;

        var h = player.GetComponent<Health>();
        if (h != null) h.SetMax(c.maxHealth);

        var skin = player.GetComponent<ClassSkin>();
        if (skin == null) skin = player.AddComponent<ClassSkin>();
        skin.Set(Database.baseSheet, c.sheet);

        var weapon = player.GetComponent<ClassWeapon>();
        if (weapon == null) weapon = player.AddComponent<ClassWeapon>();
        weapon.Setup(c);

        // Yetenekler, ağaç ekranı (K) ve HUD
        if (player.GetComponent<SkillRunner>() == null) player.AddComponent<SkillRunner>();
        if (player.GetComponent<SkillTreeUI>() == null) player.AddComponent<SkillTreeUI>();
        if (player.GetComponent<SkillHud>() == null) player.AddComponent<SkillHud>();
    }
}
