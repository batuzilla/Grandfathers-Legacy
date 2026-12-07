using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Envanter sürükle-bırak (Minecraft / Stardew gibi). Çanta açıkken çalışır.
//  - Balta/kazma: çantadan alttaki hızlı slotlara sürükle, seçip elde tut, öyle kullan.
//  - Kürk mont: çantadan karakterin GİYSİ yuvasına sürükle, giy.
//  - Slotlar arasında yer değiştirme (silah dahil), aleti/giysiyi çantaya geri bırakma.
public enum ItemPlace { Bag, Hotbar, Armor }

public class ItemDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    public ItemPlace place;
    public int index;
    public System.Func<string> getId;      // bu yuvadaki eşya (boşsa "")
    public System.Func<Sprite> getIcon;

    static ItemDrag from;
    static Image ghost;

    public void OnBeginDrag(PointerEventData e)
    {
        from = null;
        if (!UIBlock.InventoryOpen || getId == null) return;
        string id = getId();
        if (string.IsNullOrEmpty(id) || !Inventory.CanDrag(place, id)) return;
        from = this;
        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        ghost = UIBuild.Image("DragGhost", canvas.transform, new Color(1f, 1f, 1f, 0.9f));
        ghost.raycastTarget = false;
        ghost.preserveAspect = true;
        ghost.sprite = getIcon != null ? getIcon() : null;
        ghost.rectTransform.sizeDelta = new Vector2(72f, 72f);
        ghost.transform.SetAsLastSibling();
        ghost.rectTransform.position = e.position;
    }

    public void OnDrag(PointerEventData e)
    {
        if (ghost != null) ghost.rectTransform.position = e.position;
    }

    public void OnEndDrag(PointerEventData e)
    {
        if (ghost != null) Destroy(ghost.gameObject);
        ghost = null;
        from = null;
    }

    public void OnDrop(PointerEventData e)
    {
        if (from == null || from == this || !UIBlock.InventoryOpen) return;
        Inventory.Move(from.place, from.index, from.getId(), place, index);
    }
}

public static class Inventory
{
    public static event System.Action Changed;

    public static bool IsTool(string id)
    {
        return id == "axe" || id == "pickaxe" || id == "iron_axe" || id == "iron_pickaxe";
    }

    public static bool IsWearable(string id) { return id == "furcoat"; }

    // Çantada gösterilmeyecek eşyalar: slotlara konmuş aletler ve giyilen giysi
    public static bool Placed(string id)
    {
        if (!string.IsNullOrEmpty(GameState.Armor) && id == GameState.Armor) return true;
        var inv = InventoryController.Instance;
        return inv != null && inv.InHotbar(id);
    }

    public static bool CanDrag(ItemPlace place, string id)
    {
        if (place == ItemPlace.Bag) return IsTool(id) || IsWearable(id);
        return true;
    }

    public static void Move(ItemPlace fromPlace, int fromIndex, string id, ItemPlace toPlace, int toIndex)
    {
        var inv = InventoryController.Instance;
        bool ok = false;
        if (toPlace == ItemPlace.Hotbar && inv != null)
        {
            if (fromPlace == ItemPlace.Hotbar) ok = inv.SwapSlots(fromIndex, toIndex);
            else if (fromPlace == ItemPlace.Bag && IsTool(id)) ok = inv.PlaceTool(toIndex, id);
            else Notice.Show("Alttaki slotlara sadece silah ve aletler konur.", 2.5f);
        }
        else if (toPlace == ItemPlace.Bag)
        {
            if (fromPlace == ItemPlace.Hotbar && inv != null && IsTool(id)) ok = inv.ClearSlot(fromIndex);
            else if (fromPlace == ItemPlace.Hotbar) Notice.Show("Silahın çantaya girmez; başka bir slota taşıyabilirsin.", 2.5f);
            else if (fromPlace == ItemPlace.Armor) { GameState.Armor = ""; ok = true; }
        }
        else if (toPlace == ItemPlace.Armor)
        {
            if (IsWearable(id) && fromPlace == ItemPlace.Bag)
            {
                GameState.Armor = id;
                ok = true;
                Notice.Show(ItemDB.Name(id) + " giyildi! Soğuğa karşı korur.", 2.5f);
            }
            else Notice.Show("Buraya sadece giysi (kürk mont) takılır.", 2.5f);
        }
        if (ok)
        {
            GameAudio.Shoot();
            if (Changed != null) Changed();
        }
    }
}
