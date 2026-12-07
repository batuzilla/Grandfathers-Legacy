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
    public static float DamageMul => (Current != null ? Current.damageMul : 1f) * WeaponTier.DamageMul * Consumables.DamageMul;
    public static float DamageTakenMul => (Current != null ? Current.damageTakenMul : 1f) * (ClassWeapon.Blocking && Current != null ? (SkillBuffs.BlockDamage >= 0f ? SkillBuffs.BlockDamage : Current.blockDamage) : 1f) * SkillBuffs.DamageTaken * Consumables.DamageTakenMul;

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

    // Harita törpüleme: eski kutu collider ayakların altına taşıyordu ve köşelere takılıyordu.
    // Ayak hizasında yatay, yuvarlak kapsül + sürtünmesiz malzeme: duvar ve ağaç kenarlarında kayarak ilerler.
    static PhysicsMaterial2D slippery;
    static void FixBody(GameObject player)
    {
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            if (slippery == null) slippery = new PhysicsMaterial2D("PlayerSlide") { friction = 0f, bounciness = 0f };
            rb.sharedMaterial = slippery;
        }
        if (player.GetComponent<CapsuleCollider2D>() != null) return;
        foreach (var box in player.GetComponents<BoxCollider2D>())
            if (!box.isTrigger) box.enabled = false;
        var cap = player.AddComponent<CapsuleCollider2D>();
        cap.direction = CapsuleDirection2D.Horizontal;
        cap.size = new Vector2(0.56f, 0.34f);
        cap.offset = new Vector2(0f, -0.31f);
        cap.sharedMaterial = slippery;
    }

    public static void ApplyTo(GameObject player)
    {
        var c = Current;
        if (c == null) return;

        FixBody(player);

        var h = player.GetComponent<Health>();
        if (h != null) h.SetMax(c.maxHealth);

        var skin = player.GetComponent<ClassSkin>();
        if (skin == null) skin = player.AddComponent<ClassSkin>();
        // Deneme: Resources/Skins/<sınıf id> varsa yüksek çözünürlüklü (gotik) sheet onu kullanır
        var hiRes = Resources.Load<Texture2D>("Skins/" + c.id);
        skin.Set(Database.baseSheet, hiRes != null ? hiRes : c.sheet);

        var weapon = player.GetComponent<ClassWeapon>();
        if (weapon == null) weapon = player.AddComponent<ClassWeapon>();
        weapon.Setup(c);

        // Yetenekler, ağaç ekranı (K) ve HUD
        if (player.GetComponent<SkillRunner>() == null) player.AddComponent<SkillRunner>();
        if (player.GetComponent<SkillTreeUI>() == null) player.AddComponent<SkillTreeUI>();
        if (player.GetComponent<SkillHud>() == null) player.AddComponent<SkillHud>();
    }
}
