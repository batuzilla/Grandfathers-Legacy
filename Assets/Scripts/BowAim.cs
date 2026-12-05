using UnityEngine;

// Yay eldeyken: omuz hizasında, kol boyu ileride, nişan yönüne dik tutulur (gerçek okçu duruşu).
// Germe sırasında yaya ok yerleşir ve kiriş oyuncuya doğru çekilir; bırakınca kiriş seker.
[RequireComponent(typeof(BowShooter))]
public class BowAim : MonoBehaviour
{
    public float holdDistance = 0.42f;   // kol boyu
    public float holdHeight = 0.06f;     // omuz / göğüs hizası
    public float maxPull = 0.3f;         // kirişin en fazla geri çekilmesi
    public Color stringColor = new Color(0.93f, 0.9f, 0.82f, 1f);

    const float Px = 1f / 16f;           // bir oyun pikseli
    BowShooter shooter;
    SpriteRenderer body;
    Transform pivot;
    SpriteRenderer bowSr;
    SpriteRenderer nocked;
    LineRenderer bowString;
    float snap;                          // bırakınca kirişin titremesi
    int shownTier = 0;

    void Start()
    {
        shooter = GetComponent<BowShooter>();
        body = GetComponent<SpriteRenderer>();
        var inv = InventoryController.Instance;
        pivot = inv != null && inv.weaponPivot != null ? inv.weaponPivot.transform : transform.Find("WeaponPivot");
        if (pivot == null || pivot.childCount == 0) { enabled = false; return; }

        // Yayın kendisi artık kaymıyor; germe hissini kiriş ve ok veriyor
        shooter.pullDistance = 0f;
        shooter.kickDistance = 0.03f;
        shooter.Shot += () => snap = 1f;

        pivot.localPosition = new Vector3(0f, holdHeight, 0f);
        var bow = pivot.GetChild(0);
        bow.localPosition = new Vector3(holdDistance, 0f, 0f);
        bow.localRotation = Quaternion.Euler(0f, 0f, 90f);   // sprite'ta yayın sırtı aşağıda: +x'e (hedefe) çevir
        bowSr = bow.GetComponent<SpriteRenderer>();
        if (bowSr != null) bowSr.sprite = WithoutString(bowSr.sprite);   // düz kirişi sil, yerine gerilen kiriş çizilecek

        // Yaya yerleşen ok
        if (shooter.arrowPrefab != null)
        {
            var arrowSr = shooter.arrowPrefab.GetComponentInChildren<SpriteRenderer>();
            var go = new GameObject("NockedArrow");
            go.transform.SetParent(pivot, false);
            nocked = go.AddComponent<SpriteRenderer>();
            nocked.sprite = arrowSr != null ? arrowSr.sprite : null;
            go.transform.localScale = Vector3.one * (arrowSr != null ? arrowSr.transform.lossyScale.x : 6.25f);
            nocked.enabled = false;
        }

        // Kiriş: üst uç -> çekme noktası -> alt uç
        var sgo = new GameObject("BowString");
        sgo.transform.SetParent(pivot, false);
        bowString = sgo.AddComponent<LineRenderer>();
        bowString.useWorldSpace = false;
        bowString.positionCount = 3;
        bowString.widthMultiplier = Px * 0.9f;
        bowString.numCapVertices = 0;
        bowString.sharedMaterial = Mats.Unlit;
        bowString.startColor = bowString.endColor = stringColor;
    }

    // Yay sprite'ındaki düz kirişi (üstteki iki satırın ortası) siler
    static Sprite WithoutString(Sprite src)
    {
        if (src == null || !src.texture.isReadable) return src;
        var r = src.rect;
        int w = (int)r.width, h = (int)r.height;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.SetPixels(src.texture.GetPixels((int)r.x, (int)r.y, w, h));
        for (int x = 2; x < w - 2; x++)
            for (int y = h - 2; y < h; y++)
                tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(src.pivot.x / w, src.pivot.y / h), src.pixelsPerUnit);
    }

    void LateUpdate()
    {
        if (pivot == null || !pivot.gameObject.activeInHierarchy) return;

        Vector2 d = shooter.AimDir;
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        pivot.localRotation = Quaternion.Euler(0f, 0f, angle);

        // Okçu değilse yayı gizle (eldeki silahı ClassWeapon çizer)
        bool bow = PlayerClass.UsesBow;
        if (bowSr != null) bowSr.enabled = bow;
        if (bowString != null) bowString.enabled = bow;
        if (!bow) { if (nocked != null) nocked.enabled = false; return; }

        // Demirci seviyesi: yay görünüşü
        if (bowSr != null && shownTier != WeaponTier.Tier)
        {
            shownTier = WeaponTier.Tier;
            var def = WeaponTier.Current(PlayerClass.Current);
            var s = Resources.Load<Sprite>("Weapons/" + def.sprite);
            if (s != null) bowSr.sprite = WithoutString(s);
        }
        if (bowSr != null)
        {
            var def = WeaponTier.Current(PlayerClass.Current);
            bowSr.color = def.glow ? Color.Lerp(def.tint, Color.white, 0.2f + 0.2f * Mathf.Sin(Time.time * 5f)) : def.tint;
        }

        // Yukarı nişan alınca yay karakterin arkasında kalır
        int order = d.y > 0.35f ? body.sortingOrder - 1 : body.sortingOrder + 1;
        if (bowSr != null) bowSr.sortingOrder = order;

        // Kiriş ve ok (pivot uzayında, +x hedef yönü)
        float stringX = holdDistance - 2.5f * Px;    // kiriş yayın iç kenarında
        float tip = 6f * Px;                         // kirişin bağlandığı uçlar
        float pull = 0f;
        if (shooter.Drawing) pull = maxPull * Mathf.SmoothStep(0f, 1f, shooter.DrawProgress);

        snap = Mathf.MoveTowards(snap, 0f, Time.deltaTime * 6f);
        float wobble = Mathf.Sin(Time.time * 70f) * snap * 0.06f;
        Vector3 nock = new Vector3(stringX - pull + wobble, 0f, 0f);

        bowString.sortingOrder = order;
        bowString.SetPosition(0, new Vector3(stringX, tip, 0f));
        bowString.SetPosition(1, nock);
        bowString.SetPosition(2, new Vector3(stringX, -tip, 0f));

        if (nocked != null)
        {
            nocked.enabled = shooter.Drawing;
            nocked.sortingOrder = order + 1;
            // okun kuyruğu kirişte, ucu yayın önünde
            float half = nocked.sprite != null ? nocked.sprite.bounds.extents.x * nocked.transform.localScale.x : 0.4f;
            nocked.transform.localPosition = new Vector3(nock.x + half - Px, 0f, 0f);
            nocked.transform.localRotation = Quaternion.identity;
        }
    }
}
