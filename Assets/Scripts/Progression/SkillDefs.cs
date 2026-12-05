using System.Collections.Generic;
using UnityEngine;

public enum SkillKind { Passive, Active, Ultimate }

public class SkillDef
{
    public string id, name, desc, icon;
    public int branch, tier, maxRank = 1;
    public SkillKind kind;
    public float cooldown;
    public KeyCode key = KeyCode.None;

    public bool IsActive => kind != SkillKind.Passive;
}

// Her sınıfın skill ağacı: 3 dal x 5 kademe. Bir kademeyi almak için aynı daldaki öncekini almış olmak gerekir.
// Metinler yapay zekayla yazıldı (oyun sonunda yapılacak listeye girecek).
public static class SkillDefs
{
    static readonly Dictionary<string, SkillDef[]> trees = new Dictionary<string, SkillDef[]>();
    static readonly Dictionary<string, string[]> branchNames = new Dictionary<string, string[]>();

    static SkillDefs()
    {
        branchNames["necromancer"] = new[] { "ÖLÜ ORDUSU", "LANET", "RUH HASADI" };
        trees["necromancer"] = new[]
        {
            // ---- Ölü Ordusu ----
            S("nec_skeleton", 0, 0, SkillKind.Active, "İskelet Çağır", "Yanında savaşan bir iskelet çağırır (25 sn). Her seviye bir iskelet daha ekler.", "Necromancy", 16f, KeyCode.Q, 3),
            S("nec_bonearmor", 0, 1, SkillKind.Passive, "Kemik Zırh", "İskeletlerin canı ve hasarı %30 artar.", "DefenseUpgrade"),
            S("nec_archer", 0, 2, SkillKind.Passive, "İskelet Okçu", "Çağırdığın ilk iskelet uzaktan ok atan bir okçu olur.", "Arrow"),
            S("nec_rise", 0, 3, SkillKind.Passive, "Cesetten Doğuş", "Ölen düşmanlardan %15 ihtimalle kendiliğinden bir iskelet kalkar.", "BookDeath"),
            S("nec_giant", 0, 4, SkillKind.Ultimate, "Kemik Dev", "15 saniyeliğine etrafına alan hasarı veren dev bir iskelet çağırır.", "BookRock", 75f, KeyCode.R),

            // ---- Lanet ----
            S("nec_rot", 1, 0, SkillKind.Passive, "Çürüme", "Ruhların çarptığı düşman 3 saniye boyunca zehir hasarı alır.", "Mist"),
            S("nec_curse", 1, 1, SkillKind.Active, "Zayıflık Laneti", "Fare imlecindeki alana lanet atar: düşmanlar 6 sn boyunca %25 fazla hasar alır ve yavaşlar.", "Downgrade", 12f, KeyCode.F),
            S("nec_contagion", 1, 2, SkillKind.Passive, "Bulaşıcı Lanet", "Lanetli bir düşman ölünce lanet yakınındaki düşmanlara geçer.", "Permutation"),
            S("nec_fear", 1, 3, SkillKind.Passive, "Korku", "Lanetli düşmanlar zaman zaman dehşete kapılıp 1.5 sn senden kaçar.", "Vision"),
            S("nec_doom", 1, 4, SkillKind.Ultimate, "Ölüm Hükmü", "İmlece en yakın düşmanı işaretler. 6 sn içinde canı %30'un altına düşerse anında ölür. Boss'larda süre sonunda büyük hasar verir.", "Death", 40f, KeyCode.G),

            // ---- Ruh Hasadı ----
            S("nec_drain", 2, 0, SkillKind.Passive, "Ruh Emme", "Can çalma %25'ten %35'e çıkar.", "Heal"),
            S("nec_shield", 2, 1, SkillKind.Active, "Ruh Kalkanı", "8 saniyeliğine 40 hasar emen bir kalkan açar.", "Guard", 20f, KeyCode.C),
            S("nec_explode", 2, 2, SkillKind.Active, "Ceset Patlatma", "İmlece en yakın cesedi patlatır, etrafına büyük hasar verir.", "Explosion", 5f, KeyCode.X),
            S("nec_storm", 2, 3, SkillKind.Passive, "Ruh Fırtınası", "Her 5. ruh atışı üçe bölünür.", "OrbDarkness"),
            S("nec_undying", 2, 4, SkillKind.Passive, "Ölümsüz", "Ölümcül bir darbe aldığında 1 canla kalır ve 3 sn hasar almazsın. 3 dakikada bir çalışır.", "Amulet"),
        };
    }

    static SkillDef S(string id, int branch, int tier, SkillKind kind, string name, string desc, string icon, float cd = 0f, KeyCode key = KeyCode.None, int maxRank = 1)
    {
        return new SkillDef { id = id, branch = branch, tier = tier, kind = kind, name = name, desc = desc, icon = icon, cooldown = cd, key = key, maxRank = maxRank };
    }

    public static SkillDef[] For(string classId)
    {
        return classId != null && trees.TryGetValue(classId, out var t) ? t : new SkillDef[0];
    }

    public static string[] Branches(string classId)
    {
        return classId != null && branchNames.TryGetValue(classId, out var b) ? b : new[] { "", "", "" };
    }

    public static SkillDef At(string classId, int branch, int tier)
    {
        foreach (var s in For(classId)) if (s.branch == branch && s.tier == tier) return s;
        return null;
    }

    public static SkillDef Get(string id)
    {
        foreach (var kv in trees) foreach (var s in kv.Value) if (s.id == id) return s;
        return null;
    }
}
