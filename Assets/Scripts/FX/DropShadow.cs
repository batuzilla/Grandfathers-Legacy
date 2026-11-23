using UnityEngine;

// Karakterin ayağının altına yarı saydam gölge koyar; böylece karakterler zemine "basıyor" gibi görünür.
// Gölgenin boyutunu karakterin sprite'ına göre otomatik ayarlar.
[RequireComponent(typeof(SpriteRenderer))]
public class DropShadow : MonoBehaviour
{
    public Sprite shadowSprite;           // Ninja Adventure/Actor/Character/Shadow.png
    [Range(0f, 1f)] public float alpha = 0.55f;
    public float widthFactor = 0.75f;     // gölge genişliği = sprite genişliği x bu değer
    public float footOffset = 0.06f;      // ayak çizgisinden ne kadar yukarı

    SpriteRenderer owner;
    SpriteRenderer shadow;
    bool placed;

    void Reset()
    {
#if UNITY_EDITOR
        shadowSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Ninja Adventure - Asset Pack/Actor/Character/Shadow.png");
#endif
    }

    void Start()
    {
        if (shadowSprite == null) { enabled = false; return; }
        owner = GetComponent<SpriteRenderer>();

        var go = new GameObject("Shadow");
        go.transform.SetParent(transform, false);
        shadow = go.AddComponent<SpriteRenderer>();
        shadow.sprite = shadowSprite;
        shadow.color = new Color(1f, 1f, 1f, alpha);
        shadow.sortingLayerID = owner.sortingLayerID;
        shadow.sortingOrder = owner.sortingOrder - 1;
    }

    // Sprite animasyon scriptleri ilk karede sprite'ı atadığı için yerleşimi LateUpdate'te yapıyoruz.
    void LateUpdate()
    {
        if (placed || owner == null || owner.sprite == null) return;
        Bounds b = owner.sprite.bounds;          // sprite'ın yerel (ölçeksiz) sınırları
        float w = b.size.x * widthFactor;
        float s = w / shadowSprite.bounds.size.x;
        shadow.transform.localScale = new Vector3(s, s, 1f);
        shadow.transform.localPosition = new Vector3(b.center.x, b.min.y + footOffset * b.size.y, 0f);
        placed = true;
    }
}
