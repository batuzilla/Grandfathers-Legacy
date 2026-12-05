using UnityEngine;

// Demirci Usta'nın geliştirdiği silah seviyesi (0: başlangıç, 1, 2). Her sınıfın her seviyesi farklı görünür.
// İsimler ve açıklamalar yapay zekayla yazıldı (oyun sonu listesine girecek).
public static class WeaponTier
{
    public const int Max = 2;
    public static int Tier => Mathf.Clamp(GameState.WeaponTier, 0, Max);
    public static event System.Action Changed;

    static readonly float[] dmg = { 1f, 1.25f, 1.6f };
    public static float DamageMul => dmg[Tier];

    public class Def
    {
        public string name, sprite, desc;
        public Color tint = Color.white;
        public bool glow;
        public float sizeMul = 1f;
    }

    static Def D(string name, string sprite, string desc, Color tint, bool glow = false, float size = 1f)
    {
        return new Def { name = name, sprite = sprite, desc = desc, tint = tint, glow = glow, sizeMul = size };
    }

    static readonly Color W = Color.white;

    public static Def[] For(string classId)
    {
        switch (classId)
        {
            case "warrior": return new[] {
                D("Demir Kılıç", "Sword", "Başlangıç kılıcı.", W),
                D("Çelik Kılıç", "Sword2", "+%25 hasar.", W),
                D("Büyük Kılıç", "BigSword", "+%60 hasar, daha uzun ve geniş savuruş.", W, false, 1.1f) };
            case "archer": return new[] {
                D("Av Yayı", "Bow", "Başlangıç yayı.", W),
                D("Uzun Yay", "Bow2", "+%25 hasar.", W),
                D("Alev Yayı", "Bow2", "+%60 hasar, oklar düşmanı yakar.", new Color(1f, 0.62f, 0.35f), true) };
            case "mage": return new[] {
                D("Buz Asası", "MagicWand", "Başlangıç asası.", W),
                D("Parlayan Buz Asası", "MagicWand", "+%25 hasar, daha güçlü yavaşlatma.", new Color(0.6f, 0.92f, 1f), true),
                D("Buz Mızrağı", "Lance", "+%60 hasar, iri buz topları, en güçlü yavaşlatma.", new Color(0.75f, 0.95f, 1f), true, 0.8f) };
            case "necromancer": return new[] {
                D("Lanetli Kitap", "Book", "Başlangıç kitabı.", W),
                D("Mor Grimuar", "Book", "+%25 hasar, daha fazla can emme.", new Color(0.8f, 0.55f, 1f), true),
                D("Kemik Asa", "Bone", "+%60 hasar, iri ruhlar, en fazla can emme.", new Color(0.92f, 0.85f, 1f), true) };
            case "gunslinger": return new[] {
                D("Altıpatlar", "", "Başlangıç tabancası.", W),
                D("Kara Çelik Altıpatlar", "Revolver2", "+%25 hasar, +1 mermi.", W),
                D("Altın Altıpatlar", "Revolver3", "+%60 hasar, +2 mermi.", W, true) };
            case "berserker": return new[] {
                D("Savaş Baltası", "Axe", "Başlangıç baltası.", W),
                D("Savaş Çekici", "Hammer", "+%25 hasar, daha sert itme.", W),
                D("Ezici Gürz", "Club", "+%60 hasar, en sert itme ve biraz daha geniş savuruş.", W, false, 1.05f) };
        }
        return new[] { D("Silah", "", "", W), D("Silah +1", "", "+%25 hasar.", W), D("Silah +2", "", "+%60 hasar.", W) };
    }

    public static Def Current(ClassInfo c) { return For(c != null ? c.id : "")[Tier]; }
    public static Def Next(ClassInfo c) { return Tier >= Max ? null : For(c != null ? c.id : "")[Tier + 1]; }

    public static Cost[] CostFor(int tier)
    {
        return tier <= 1
            ? new[] { new Cost("iron", 6), new Cost("gold", 80) }
            : new[] { new Cost("iron", 15), new Cost("stone", 10), new Cost("gold", 200) };
    }

    public static bool Upgrade()
    {
        if (Tier >= Max) return false;
        var cost = CostFor(Tier + 1);
        if (!Bag.Spend(cost)) return false;
        GameState.WeaponTier = Tier + 1;
        Changed?.Invoke();
        return true;
    }

    // Seviye 0'da sınıfın kendi sprite'ı, sonra Resources/Weapons/<ad>
    public static Sprite HandSprite(ClassInfo c)
    {
        if (c == null) return null;
        var d = Current(c);
        if (Tier == 0 || string.IsNullOrEmpty(d.sprite)) return c.weaponHand;
        var s = Resources.Load<Sprite>("Weapons/" + d.sprite);
        return s != null ? s : c.weaponHand;
    }

    public static Sprite Icon(ClassInfo c)
    {
        if (c == null) return null;
        return Tier == 0 ? c.weaponIcon : HandSprite(c);
    }

    static bool Is(ClassInfo c, string id) { return c != null && c.id == id; }

    // Seviye bonusları (ClassWeapon kullanır)
    public static float RangeBonus(ClassInfo c) { return Is(c, "warrior") && Tier == 2 ? 0.4f : Is(c, "berserker") && Tier == 2 ? 0.2f : 0f; }
    public static float ArcBonus(ClassInfo c) { return Is(c, "warrior") && Tier == 2 ? 20f : Is(c, "berserker") && Tier == 2 ? 10f : 0f; }
    public static float KnockBonus(ClassInfo c) { return Is(c, "berserker") ? Tier * 1.5f : 0f; }
    public static float SlowBonus(ClassInfo c) { return Is(c, "mage") ? Tier * 0.1f : 0f; }
    public static float LifestealBonus(ClassInfo c) { return Is(c, "necromancer") ? (Tier == 1 ? 0.05f : Tier == 2 ? 0.12f : 0f) : 0f; }
    public static int MagBonus(ClassInfo c) { return Is(c, "gunslinger") ? Tier : 0; }
    public static float ProjScale(ClassInfo c) { return Tier == 2 && (Is(c, "mage") || Is(c, "necromancer")) ? 1.3f : 1f; }
    public static bool FireArrows => Tier == 2 && PlayerClass.UsesBow;
}
