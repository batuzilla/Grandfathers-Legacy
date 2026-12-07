using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    public Sprite itemSprite;
    private bool playerInRange = false;

    void Start()
    {
        // Yerdeki yay, seçilen sınıfın silahı olarak görünsün
        var inv = InventoryController.Instance;
        if (inv != null && itemSprite == inv.bowSprite)
        {
            var sr = GetComponent<SpriteRenderer>();
            var icon = PlayerClass.WeaponIcon(itemSprite);
            if (sr != null && icon != itemSprite)
            {
                // Yay 100 PPU; silah görseli farklı PPU'daysa (altıpatlar 16) aynı PPU ile yeniden oluştur ki dev görünmesin.
                // Ölçeğe dokunmuyoruz: alma alanı (collider) aynı kalsın.
                float oldPpu = sr.sprite != null ? sr.sprite.pixelsPerUnit : icon.pixelsPerUnit;
                if (!Mathf.Approximately(oldPpu, icon.pixelsPerUnit))
                {
                    var r = icon.rect;
                    icon = Sprite.Create(icon.texture, r, new Vector2(icon.pivot.x / r.width, icon.pivot.y / r.height), oldPpu);
                }
                icon.texture.filterMode = FilterMode.Point;
                sr.sprite = icon;
            }
        }
    }

    void Update()
    {
        if (playerInRange && Input.GetKeyDown(Keybinds.Interact))
        {
            bool added = InventoryController.Instance.AddItem(itemSprite);
            if (added)
            {
                Destroy(gameObject);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = true;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = false;
        }
    }
}