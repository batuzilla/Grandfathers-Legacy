using UnityEngine;

// Yay eldeyken farenin olduğu yöne döner: yayın sırtı hedefe, kirişi oyuncuya bakar.
// Yukarı nişan alınca yay karakterin arkasında, diğer yönlerde önünde çizilir.
[RequireComponent(typeof(BowShooter))]
public class BowAim : MonoBehaviour
{
    public float holdDistance = 0.38f;   // yayın gövdeden uzaklığı
    public float holdHeight = -0.12f;    // el hizası (gövde merkezinin biraz altı)

    BowShooter shooter;
    SpriteRenderer body;
    Transform pivot;
    SpriteRenderer bowSr;

    void Start()
    {
        shooter = GetComponent<BowShooter>();
        body = GetComponent<SpriteRenderer>();
        var inv = InventoryController.Instance;
        if (inv != null && inv.weaponPivot != null) pivot = inv.weaponPivot.transform;
        else pivot = transform.Find("WeaponPivot");
        if (pivot == null) { enabled = false; return; }

        pivot.localPosition = new Vector3(0f, holdHeight, 0f);
        if (pivot.childCount > 0)
        {
            var bow = pivot.GetChild(0);
            bow.localPosition = new Vector3(holdDistance, 0f, 0f);
            bow.localRotation = Quaternion.Euler(0f, 0f, 90f);   // sprite'ta yayın sırtı aşağı bakıyor; +x'e çevir
            bowSr = bow.GetComponent<SpriteRenderer>();
        }
    }

    void LateUpdate()
    {
        if (!pivot.gameObject.activeInHierarchy) return;
        Vector2 d = shooter.AimDir;
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        pivot.localRotation = Quaternion.Euler(0f, 0f, angle);
        if (bowSr != null && body != null)
            bowSr.sortingOrder = d.y > 0.35f ? body.sortingOrder - 1 : body.sortingOrder + 1;
    }
}
