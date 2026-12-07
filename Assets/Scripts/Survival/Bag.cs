using System;
using System.Collections.Generic;
using UnityEngine;

// Kaynak çantası: odun, taş gibi toplanan malzemeler. Statik olduğu için sahneler arasında kaybolmaz.
public static class Bag
{
    static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
    static readonly List<string> order = new List<string>();   // eklenme sırası (çantadaki dizilim)

    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { counts.Clear(); order.Clear(); Changed = null; }

    public static IList<string> Items { get { return order; } }

    public static int Count(string id)
    {
        if (id == "gold") return Coin.Total;   // altın Coin sisteminde tutuluyor
        int n;
        if (counts.TryGetValue(id, out n) && n > 0) return n;
        // Demir aletler eskisinin yerine de geçer
        if (id == "axe" && counts.TryGetValue("iron_axe", out n) && n > 0) return 1;
        if (id == "pickaxe" && counts.TryGetValue("iron_pickaxe", out n) && n > 0) return 1;
        return 0;
    }

    public static void Add(string id, int amount)
    {
        if (amount <= 0) return;
        if (!counts.ContainsKey(id)) { counts[id] = 0; order.Add(id); }
        counts[id] += amount;
        if (Changed != null) Changed();
    }

    public static bool Has(Cost[] costs)
    {
        foreach (var c in costs) if (Count(c.id) < c.amount) return false;
        return true;
    }

    public static bool Spend(Cost[] costs)
    {
        if (!Has(costs)) return false;
        foreach (var c in costs)
        {
            if (c.id == "gold") { Coin.Spend(c.amount); continue; }
            counts[c.id] -= c.amount;
            if (counts[c.id] <= 0) { counts.Remove(c.id); order.Remove(c.id); }
        }
        if (Changed != null) Changed();
        return true;
    }

    public static void Clear()
    {
        counts.Clear();
        order.Clear();
        if (Changed != null) Changed();
    }
}

[Serializable]
public struct Cost
{
    public string id;
    public int amount;
    public Cost(string id, int amount) { this.id = id; this.amount = amount; }
}

// Eşya isimleri ve ikonları (ikonlar Resources/Items/<id>.png)
public static class ItemDB
{
    static readonly Dictionary<string, string> names = new Dictionary<string, string>
    {
        { "wood", "Odun" },
        { "stone", "Taş" },
        { "stick", "Çalı Çırpı" },
        { "pebble", "Çakıl" },
        { "axe", "Taş Balta" },
        { "pickaxe", "Taş Kazma" },
        { "hide", "Geyik Derisi" },
        { "furcoat", "Kürk Mont" },
        { "gold", "Altın" },
        { "iron", "Demir" },
        { "potato", "Patates" },
        { "iron_axe", "Demir Balta" },
        { "iron_pickaxe", "Demir Kazma" },
        { "whetstone", "Bileği Taşı" },
        { "leather", "Deri Zırh" },
        { "potion", "Şifa İksiri" },
        { "tonic", "Güç Tonu" },
        { "bomb", "Barut Bombası" },
        { "trap", "Ayı Kapanı" },
        { "repair", "Yapıları Onar" },
    };
    static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

    public static string Name(string id)
    {
        string n;
        return names.TryGetValue(id, out n) ? n : id;
    }

    public static Sprite Icon(string id)
    {
        Sprite s;
        if (!icons.TryGetValue(id, out s) || s == null)
        {
            s = Resources.Load<Sprite>("Items/" + id);
            icons[id] = s;
        }
        return s;
    }

    public static string CostText(Cost[] costs, bool colorMissing)
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < costs.Length; i++)
        {
            if (i > 0) sb.Append("   ");
            bool ok = Bag.Count(costs[i].id) >= costs[i].amount;
            if (colorMissing) sb.Append(ok ? "<color=#b8f0a0>" : "<color=#ff8a7a>");
            sb.Append(costs[i].amount).Append(' ').Append(Name(costs[i].id));
            if (colorMissing) sb.Append("</color>");
        }
        return sb.ToString();
    }
}

// Envanter / inşa menüsü açıkken oyunun diğer girdileri (ok atma, duraklatma) devre dışı kalsın
public static class UIBlock
{
    public static bool InventoryOpen;
    public static bool BuildOpen;
    public static bool SkillTreeOpen;
    public static bool ConsoleOpen;
    public static bool SmithOpen;
    public static bool WorkbenchOpen;
    public static bool MapOpen;
    public static int EscFrame = -1;
    public static bool Active { get { return InventoryOpen || BuildOpen || SkillTreeOpen || ConsoleOpen || SmithOpen || WorkbenchOpen || MapOpen; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { InventoryOpen = false; BuildOpen = false; SkillTreeOpen = false; ConsoleOpen = false; SmithOpen = false; WorkbenchOpen = false; MapOpen = false; EscFrame = -1; }
}


// Üretim tarifleri (çantanın ÜRETİM bölümünde listelenir)
public static class Recipes
{
    public class Recipe
    {
        public string result, desc;
        public int amount = 1;
        public bool unique;          // aletler: bir tane yeter
        public Cost[] cost;
    }

    public static readonly Recipe[] All =
    {
        new Recipe { result = "axe",     unique = true, desc = "Ağaç keser.",  cost = new[] { new Cost("stick", 3), new Cost("pebble", 2) } },
        new Recipe { result = "pickaxe", unique = true, desc = "Kaya kırar.",  cost = new[] { new Cost("stick", 3), new Cost("pebble", 3) } },
        new Recipe { result = "furcoat", unique = true, desc = "Soğuğa 10 dk dayanır.", cost = new[] { new Cost("hide", 15) } },
    };

    public static bool CanCraft(Recipe r, out string why)
    {
        why = "";
        if (r.unique && Bag.Count(r.result) > 0) { why = "Zaten var"; return false; }
        if (!Bag.Has(r.cost)) { why = "Malzeme yok"; return false; }
        return true;
    }

    public static bool Craft(Recipe r)
    {
        string why;
        if (!CanCraft(r, out why) || !Bag.Spend(r.cost)) return false;
        Bag.Add(r.result, r.amount);
        return true;
    }
}
