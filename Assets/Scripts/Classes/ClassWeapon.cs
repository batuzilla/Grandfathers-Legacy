using UnityEngine;
using UnityEngine.UI;

// Sınıfa göre temel saldırı: kılıç, balta, büyü, ruh, tabanca. (Okçu mevcut BowShooter'ı kullanır.)
// Silah, envanterdeki "silah" eşyası elde olduğunda (WeaponPivot açıkken) çalışır.
// Ara sahneler BowShooter'ı kapattığında bu da saldırmaz.
[DefaultExecutionOrder(500)]
public class ClassWeapon : MonoBehaviour
{
    public static bool Blocking { get; private set; }

    // Skill tree için kancalar
    public static event System.Action<ClassWeapon> Attacked;
    public float bonusDamageMul = 1f;
    public float bonusSpeedMul = 1f;    // saldırı hızı
    public float bonusLifesteal;        // Ruh Emme vb.
    public int splitEvery;              // >0: her N. mermi üçe bölünür (Ruh Fırtınası)
    public System.Action<Enemy, Vector2, float> ExtraHit;   // (düşman, nokta, hasar) Çürüme vb.
    int shotCount;
    public int comboEvery;              // her N. kılıç vuruşu 2 kat (Kombo)
    public float bonusSlow;             // Derin Soğuk
    public float bonusRage;             // Kızgınlık
    public int bonusMagazine;           // Büyük Şarjör
    public float reloadMul = 1f;        // Hızlı Doldurma
    public float projSpeedMul = 1f;     // Sabit El
    public int projPierce;              // Delici Mermi
    public bool infiniteAmmo;           // Kurşun Yağmuru vb.
    int swingCount;

    public int MagSize => c != null && c.magazine > 0 ? c.magazine + bonusMagazine + WeaponTier.MagBonus(c) : 0;
    public void AddAmmo(int n) { if (c != null && c.magazine > 0) ammo = Mathf.Min(MagSize, ammo + n); }
    public void EmptyMag() { ammo = 0; StartReload(); }
    public void FullMag() { ammo = MagSize; reloadEnd = -1f; }

    public ClassInfo Info => c;
    public int Ammo => ammo;
    public bool Reloading => reloadEnd > 0f;

    ClassInfo c;
    bool built;
    BowShooter shooter;
    Health health;
    SpriteRenderer body;
    Transform pivot, handRoot;
    SpriteRenderer hand;
    float handScale = 1f;
    Sprite[] slash, projFrames, impact;
    Sprite[] pose;
    float nextAttack, swingT = -1f, poseT, recoil;
    bool swingFlip;
    int ammo;
    float reloadEnd = -1f;
    Text ammoText;

    const float SwingTime = 0.16f;

    public void Setup(ClassInfo info) { c = info; built = false; }

    void OnEnable() { WeaponTier.Changed += OnTierChanged; }
    void OnDestroy() { WeaponTier.Changed -= OnTierChanged; }
    void OnTierChanged() { built = false; }
    float sparkleAt;

    Vector2 Aim => shooter != null ? shooter.AimDir : Vector2.right;

    void Build()
    {
        built = true;
        shooter = GetComponent<BowShooter>();
        health = GetComponent<Health>();
        body = GetComponent<SpriteRenderer>();
        var inv = InventoryController.Instance;
        pivot = inv != null && inv.weaponPivot != null ? inv.weaponPivot.transform : transform.Find("WeaponPivot");

        if (handRoot != null) Destroy(handRoot.gameObject);
        handRoot = null; hand = null;
        if (ammoText != null) ammoText.gameObject.SetActive(false);
        if (c == null || c.attack == AttackStyle.Bow) return;

        if (pivot != null && c.weaponHand != null)
        {
            handRoot = new GameObject("ClassHandRoot").transform;
            handRoot.SetParent(pivot, false);
            var go = new GameObject("ClassHand");
            go.transform.SetParent(handRoot, false);
            hand = go.AddComponent<SpriteRenderer>();
            var hs = WeaponTier.HandSprite(c);
            hand.sprite = hs;
            hs.texture.filterMode = FilterMode.Point;
            handScale = hs.pixelsPerUnit / 16f * WeaponTier.Current(c).sizeMul;   // tüm oyun 16 piksel = 1 birim
        }

        slash = Combat.Frames(c.slashSheet, c.slashCell, c.slashCell);
        projFrames = Combat.Frames(c.projectileSheet, c.projectileCellW, c.projectileCellH);
        impact = Combat.Frames(c.impactSheet, c.impactCell, c.impactCell);

        // Saldırı pozu: temel sheet'in 5. satırı (ClassSkin bunu sınıfın görünüşüne çevirir)
        var db = PlayerClass.Database;
        var baseSheet = db != null ? db.baseSheet : null;
        pose = null;
        if (baseSheet != null && body != null && body.sprite != null)
        {
            pose = new Sprite[4];
            float ppu = body.sprite.pixelsPerUnit;
            var r = body.sprite.rect;
            var pv = new Vector2(body.sprite.pivot.x / r.width, body.sprite.pivot.y / r.height);
            const int cell = 16, row = 4;
            for (int col = 0; col < 4; col++)
                pose[col] = Sprite.Create(baseSheet, new Rect(col * cell, baseSheet.height - (row + 1) * cell, cell, cell), pv, ppu);
        }

        ammo = MagSize;
        reloadEnd = -1f;
        if (c.magazine > 0) BuildAmmoUI();
    }

    void BuildAmmoUI()
    {
        if (ammoText == null)
        {
            var canvas = UIBuild.GetCanvas();
            ammoText = UIBuild.Text("AmmoText", canvas.transform, UIBuild.DefaultFont, 26, FontStyle.Normal, new Color(1f, 0.9f, 0.6f), TextAnchor.MiddleCenter);
            ammoText.gameObject.AddComponent<Outline>().effectColor = Color.black;
            var rt = ammoText.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 150f);
            rt.sizeDelta = new Vector2(500f, 36f);
        }
        ammoText.gameObject.SetActive(true);
    }

    void OnDisable() { Blocking = false; WeaponTier.Changed -= OnTierChanged; }

    void Update()
    {
        Blocking = false;
        if (!built) Build();
        if (c == null || c.attack == AttackStyle.Bow) return;

        bool inHand = pivot != null && pivot.gameObject.activeInHierarchy;

        if (reloadEnd > 0f && Time.time >= reloadEnd)
        {
            reloadEnd = -1f;
            ammo = MagSize;
        }
        if (ammoText != null)
        {
            ammoText.enabled = inHand && !DialogueUI.Showing;
            ammoText.text = Reloading ? "DOLDURULUYOR..." : "MERMİ " + ammo + "/" + MagSize + "   [R]";
        }

        if (Time.timeScale == 0f || UIBlock.Active) return;
        if (shooter != null && !shooter.enabled) return;   // ara sahne
        if (health != null && health.IsDead) return;
        if (!inHand) return;

        Blocking = c.canBlock && Input.GetMouseButton(1);

        if (c.magazine > 0 && Input.GetKeyDown(KeyCode.R) && ammo < MagSize && !Reloading) StartReload();

        if (!Blocking && Input.GetMouseButton(0) && Time.time >= nextAttack) Attack();
    }

    void StartReload()
    {
        if (Reloading) return;
        reloadEnd = Time.time + c.reloadTime * reloadMul;
    }

    float RageMul()
    {
        float rage = c.rageBonus + bonusRage;
        if (rage <= 0f || health == null || health.maxHealth <= 0f) return 1f;
        return 1f + rage * (1f - health.Current / health.maxHealth);
    }

    void Attack()
    {
        if (c.attack == AttackStyle.Gun)
        {
            if (Reloading) return;
            if (ammo <= 0) { StartReload(); return; }
        }

        nextAttack = Time.time + c.attackCooldown / Mathf.Max(0.1f, bonusSpeedMul);
        Vector2 aim = Aim;
        Vector2 origin = (Vector2)transform.position + new Vector2(0f, 0.06f);
        float dmg = c.attackDamage * PlayerClass.DamageMul * RageMul() * bonusDamageMul;
        int order = body != null ? body.sortingOrder + 2 : 10;
        poseT = 0.18f;

        System.Action<Enemy, Vector2> onHit = (e, p) =>
        {
            float ls = c.lifesteal + bonusLifesteal + WeaponTier.LifestealBonus(c);
            if (ls > 0f && health != null) health.Heal(dmg * ls);
            ExtraHit?.Invoke(e, p, dmg);
            float slow = c.slowOnHit + bonusSlow + WeaponTier.SlowBonus(c);
            if (slow > 0f && e != null) EnemySlow.Apply(e, Mathf.Min(0.9f, slow), c.slowSeconds);
            if (c.hitSfx != null) AudioManager.Play(c.hitSfx, 0.6f);
        };

        switch (c.attack)
        {
            case AttackStyle.Melee:
            {
                swingT = 0f;
                swingFlip = !swingFlip;
                swingCount++;
                if (comboEvery > 0 && swingCount % comboEvery == 0)
                {
                    dmg *= 2f;
                    FloatingText.Spawn(origin + Vector2.up, "KOMBO!", new Color(1f, 0.6f, 0.3f), 45);
                }
                float ang = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
                float range = c.meleeRange + WeaponTier.RangeBonus(c);
                Combat.PlayFx(slash, origin + aim * (range * 0.5f), ang, c.slashScale * (range / c.meleeRange), 22f, Color.white, order, swingFlip);
                int n = Combat.Arc(origin, aim, range, c.meleeArc + WeaponTier.ArcBonus(c), dmg, c.knockback + WeaponTier.KnockBonus(c), onHit);
                if (n > 0) GameFx.Shake(0.08f);
                break;
            }
            case AttackStyle.Projectile:
                shotCount++;
                if (splitEvery > 0 && shotCount % splitEvery == 0)
                {
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector2 d2 = Quaternion.Euler(0f, 0f, k * 15f) * aim;
                        Fire(origin + d2 * 0.5f, d2, dmg, onHit);
                    }
                }
                else Fire(origin + aim * 0.5f, aim, dmg, onHit);
                break;
            case AttackStyle.Gun:
                if (!infiniteAmmo) ammo--;
                recoil = 1f;
                Fire(origin + aim * 0.6f, aim, dmg, onHit);
                GameFx.Shake(0.05f);
                if (ammo <= 0) StartReload();
                break;
        }

        if (c.attackSfx != null) AudioManager.Play(c.attackSfx, 0.8f);
        if (shooter != null) shooter.NotifyShot();   // öğretici "saldır" adımı için
        Attacked?.Invoke(this);
    }

    // Sınıfın mermisini at (yetenekler de kullanır)
    public ClassProjectile Fire(Vector2 pos, Vector2 dir, float dmg, System.Action<Enemy, Vector2> onHit = null, float scale = 1f)
    {
        if (c == null) return null;
        var pr = ClassProjectile.Spawn(pos, dir, c, projFrames, impact, dmg, onHit);
        if (projSpeedMul != 1f) pr.SpeedUp(projSpeedMul);
        pr.pierce += projPierce;
        scale *= WeaponTier.ProjScale(c);
        if (scale != 1f) pr.transform.localScale *= scale;
        return pr;
    }

    // Yeteneklerin silahla ateş etmesi için (mermi harcamadan)
    public float BaseDamage => c != null ? c.attackDamage * PlayerClass.DamageMul * RageMul() * bonusDamageMul : 0f;
    public void Recoil() { recoil = 1f; poseT = 0.15f; }

    void LateUpdate()
    {
        if (c == null || c.attack == AttackStyle.Bow || body == null) return;

        // Saldırı pozu
        if (poseT > 0f && pose != null)
        {
            poseT -= Time.deltaTime;
            Vector2 d = Aim;
            int col = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x > 0f ? 3 : 2) : (d.y > 0f ? 1 : 0);
            body.flipX = false;
            body.sprite = pose[col];
        }

        if (hand == null || handRoot == null) return;
        Vector2 aim = Aim;

        // BowAim pivot'u nişan yönüne döndürüyor (+x = hedef). Sola nişanda silah ters durmasın diye aynala.
        handRoot.localScale = new Vector3(1f, aim.x < 0f ? -1f : 1f, 1f);

        float rest = c.attack == AttackStyle.Melee ? 40f : 0f;
        float swing = rest;
        if (swingT >= 0f)
        {
            swingT += Time.deltaTime;
            float k = Mathf.Clamp01(swingT / SwingTime);
            float e = 1f - (1f - k) * (1f - k);
            float half = c.meleeArc * 0.5f;
            swing = swingFlip ? Mathf.Lerp(half, -half, e) : Mathf.Lerp(-half, half, e);
            if (k >= 1f) { swingT = -1f; }
        }

        recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime * 8f);
        float dist = c.handDistance - recoil * 0.1f;
        var ht = hand.transform;
        ht.localPosition = Quaternion.Euler(0f, 0f, swing) * new Vector3(dist, 0f, 0f);
        ht.localRotation = Quaternion.Euler(0f, 0f, swing + c.handAngle + recoil * 20f);
        ht.localScale = Vector3.one * (handScale * c.handSize);
        if (c.handUpright) ht.rotation = Quaternion.identity;

        hand.sortingLayerID = body.sortingLayerID;
        hand.sortingOrder = aim.y > 0.35f ? body.sortingOrder - 1 : body.sortingOrder + 1;
        var td = WeaponTier.Current(c);
        Color tint = td.tint;
        if (td.glow) tint = Color.Lerp(tint, Color.white, 0.2f + 0.2f * Mathf.Sin(Time.time * 5f));
        hand.color = Blocking ? new Color(0.7f, 0.85f, 1f) : tint;
        if (td.glow && Time.time >= sparkleAt && pivot != null && pivot.gameObject.activeInHierarchy)
        {
            sparkleAt = Time.time + Random.Range(0.35f, 0.7f);
            GameFx.HitSpark((Vector2)ht.position + Random.insideUnitCircle * 0.15f, 0.18f);
        }
    }
}
