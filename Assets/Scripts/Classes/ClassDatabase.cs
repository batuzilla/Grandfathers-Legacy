using UnityEngine;

public enum AttackStyle { Bow, Melee, Projectile, Gun }

// Bir sınıfın verisi (isim, açıklama, istatistik, görünüş, silah).
[System.Serializable]
public class ClassInfo
{
    public string id;               // "warrior", "archer" ... (kayıt ve skill tree için sabit anahtar)
    public string heroName;         // Aldric
    public string title;            // SAVAŞÇI
    [TextArea] public string description;
    public string weapon;           // Kılıç ve kalkan
    public Color tint = Color.white;

    [Header("İstatistikler")]
    public float maxHealth = 100f;
    public float speedMul = 1f;       // yürüme hızı çarpanı
    public float damageMul = 1f;      // verdiği hasar çarpanı
    public float damageTakenMul = 1f; // aldığı hasar çarpanı (zırh)

    [Header("Kart puanları (1-5)")]
    [Range(1, 5)] public int starHealth = 3;
    [Range(1, 5)] public int starDamage = 3;
    [Range(1, 5)] public int starSpeed = 3;
    [Range(1, 5)] public int starEase = 3;   // ne kadar kolay oynanır

    [Header("Görünüş (Ninja Adventure 64x112 sprite sheet)")]
    public Texture2D sheet;
    public Sprite face;

    [Header("Silah: genel")]
    public AttackStyle attack = AttackStyle.Bow;
    public Sprite weaponIcon;              // çantada ve yerde görünen
    public Sprite weaponHand;              // elde tutulan
    public float handAngle = 0f;           // sprite'ı nişan yönüne çevirmek için
    public float handDistance = 0.4f;
    public float handSize = 1f;             // eldeki silahın boyu
    public bool handUpright;               // kitap gibi hep dik dursun (nişanla dönmesin)
    [TextArea] public string attackHint;   // öğreticide gösterilir
    public float attackDamage = 20f;
    public float attackCooldown = 0.5f;
    public float knockback = 4f;
    public AudioClip attackSfx;
    public AudioClip hitSfx;

    [Header("Silah: yakın dövüş")]
    public float meleeRange = 1.3f;
    public float meleeArc = 110f;
    public Texture2D slashSheet;           // tek satır, kare hücreler
    public int slashCell = 32;
    public float slashScale = 1.3f;
    public bool canBlock;                  // sağ tık: kalkan
    [Range(0f, 1f)] public float blockDamage = 0.3f;
    public float rageBonus;                // can azaldıkça hasar artışı (0.6 = can 0'a yakınken +%60)

    [Header("Silah: mermi / büyü")]
    public Texture2D projectileSheet;      // tek satır
    public int projectileCellW = 16;
    public int projectileCellH = 16;
    public Color projectileTint = Color.white;
    public float projectileSpeed = 10f;
    public float projectileScale = 1f;
    public float projectileLife = 1.6f;
    public Texture2D impactSheet;
    public int impactCell = 32;
    public int magazine;                   // >0 ise şarjörlü (R ile doldur)
    public float reloadTime = 1.4f;
    public float lifesteal;                // verilen hasarın can olarak dönen oranı
    public float slowOnHit;                // vurulan düşmanı yavaşlatma oranı
    public float slowSeconds = 2f;
}

[CreateAssetMenu(menuName = "Grandfather/Class Database")]
public class ClassDatabase : ScriptableObject
{
    public Texture2D baseSheet;     // oyuncu prefab'ının animasyonlarındaki sheet (Knight)
    public ClassInfo[] classes;
}
