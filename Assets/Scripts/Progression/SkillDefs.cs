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

        // ================= ALDRIC (Savaşçı) =================
        branchNames["warrior"] = new[] { "KALKAN", "KILIÇ USTASI", "KOMUTAN" };
        trees["warrior"] = new[]
        {
            S("war_stance", 0, 0, SkillKind.Passive, "Sağlam Duruş", "Kalkan hasarın %80'ini engeller ve kalkanla daha az yavaşlarsın.", "DefenseUpgrade"),
            S("war_bash", 0, 1, SkillKind.Active, "Kalkan Darbesi", "Önündeki düşmanları kalkanla iter ve 1.5 sn sersemletir.", "Punch", 8f, KeyCode.Q),
            S("war_thorns", 0, 2, SkillKind.Passive, "Diken Zırh", "Kalkanla engellediğin hasarın %30'u saldırana geri döner.", "Armor"),
            S("war_laststand", 0, 3, SkillKind.Passive, "Son Kale", "Canın %25'in altına inince 5 sn boyunca %50 az hasar alırsın. 60 sn'de bir.", "Guard"),
            S("war_unbreak", 0, 4, SkillKind.Ultimate, "Yıkılmaz", "6 sn hiç hasar almazsın ve yakındaki tüm düşmanlar sana saldırmaya gelir.", "Counter", 70f, KeyCode.R),

            S("war_sharp", 1, 0, SkillKind.Passive, "Keskin Kılıç", "Kılıç hasarın %15 artar.", "AttackUpgrade"),
            S("war_lunge", 1, 1, SkillKind.Active, "Hamle", "İmlece doğru atılırsın, yolundaki ve vardığın yerdeki düşmanlara vurursun.", "Cut", 7f, KeyCode.F),
            S("war_combo", 1, 2, SkillKind.Passive, "Kombo", "Her 3. kılıç vuruşun çift hasar verir.", "MagicWeapon"),
            S("war_bleed", 1, 3, SkillKind.Passive, "Kanama", "Kılıç vuruşların düşmanı 3 sn kanatır.", "Kunai"),
            S("war_storm", 1, 4, SkillKind.Ultimate, "Kılıç Fırtınası", "4 sn boyunca kılıçlar etrafında döner, yakındaki herkese sürekli vurur.", "Shuriken", 55f, KeyCode.G),

            S("war_shout", 2, 0, SkillKind.Active, "Savaş Narası", "8 sn boyunca sen ve çağırdığın muhafız %25 daha fazla hasar verir.", "Sing", 25f, KeyCode.C),
            S("war_endure", 2, 1, SkillKind.Passive, "Dayanıklılık", "Azami canın 30 artar.", "Heal"),
            S("war_breath", 2, 2, SkillKind.Passive, "İkinci Nefes", "5 sn hasar almazsan canın saniyede 3 dolar.", "Sun"),
            S("war_guard", 2, 3, SkillKind.Active, "Muhafız Çağır", "20 sn yanında savaşan bir şövalye çağırır.", "Helmet", 35f, KeyCode.X),
            S("war_hero", 2, 4, SkillKind.Passive, "Kahramanlık", "Her düşman öldürdüğünde 3 sn %20 hızlanır ve %20 fazla hasar verirsin.", "Upgrade"),
        };

        // ================= VESPER (Okçu) =================
        branchNames["archer"] = new[] { "AVCI", "YAĞMUR", "İZCİ" };
        trees["archer"] = new[]
        {
            S("arc_eye", 0, 0, SkillKind.Passive, "Keskin Göz", "Atışların %10 ihtimalle kritik vurur (2 kat hasar).", "Vision"),
            S("arc_pierce", 0, 1, SkillKind.Passive, "Delici Ok", "Okların bir düşmanın içinden geçip arkasındakine de vurur.", "Arrow"),
            S("arc_snipe", 0, 2, SkillKind.Active, "Nişancı Atışı", "Çok hızlı, 3 kat hasarlı ve iki düşmanı delen bir ok atar.", "Kunai", 6f, KeyCode.Q),
            S("arc_weak", 0, 3, SkillKind.Passive, "Zayıf Nokta", "Canı yarının altındaki düşmanlara %30 fazla hasar verirsin.", "Downgrade"),
            S("arc_death", 0, 4, SkillKind.Ultimate, "Ölüm Oku", "Düz bir çizgideki herkesi delip geçen dev bir ok (6 kat hasar).", "BookLight", 50f, KeyCode.R),

            S("arc_multi", 1, 0, SkillKind.Passive, "Çoklu Atış", "Her 4. atışın 3 ok olur.", "Shuriken"),
            S("arc_rain", 1, 1, SkillKind.Active, "Ok Yağmuru", "İmleçteki alana 3 sn boyunca ok yağar.", "Rain", 12f, KeyCode.F),
            S("arc_fire", 1, 2, SkillKind.Passive, "Ateşli Oklar", "Okların düşmanı 3 sn yakar.", "OrbFire"),
            S("arc_explode", 1, 3, SkillKind.Active, "Patlayan Ok", "Çarptığı yerde patlayan ve etrafa hasar veren bir ok atar.", "Explosion", 9f, KeyCode.C),
            S("arc_sky", 1, 4, SkillKind.Ultimate, "Gökten Ölüm", "İmleçteki büyük bir alana 5 sn boyunca yoğun ok yağmuru.", "Moon", 60f, KeyCode.G),

            S("arc_swift", 2, 0, SkillKind.Passive, "Hafif Adım", "%10 daha hızlı yürürsün.", "Boot"),
            S("arc_roll", 2, 1, SkillKind.Active, "Takla", "İmlece doğru takla atarsın, takla sırasında hasar almazsın.", "BookWind", 5f, KeyCode.X),
            S("arc_camo", 2, 2, SkillKind.Passive, "Kamuflaj", "Takladan sonra 2 sn düşmanlar seni göremez.", "Camouflage"),
            S("arc_reward", 2, 3, SkillKind.Passive, "Avcının Ödülü", "Geyiklerden 2 kat deri, düşmanlardan %25 fazla XP alırsın.", "Harvest"),
            S("arc_wind", 2, 4, SkillKind.Passive, "Rüzgâr Gibi", "Taklanın bekleme süresi yarıya iner ve takladan sonra 2 sn %30 hızlanırsın.", "Upgrade"),
        };

        // ================= ISOLDE (Büyücü) =================
        branchNames["mage"] = new[] { "BUZ", "ATEŞ", "ŞİMŞEK" };
        trees["mage"] = new[]
        {
            S("mag_cold", 0, 0, SkillKind.Passive, "Derin Soğuk", "Buz topunun yavaşlatması %45'ten %60'a çıkar.", "Snow"),
            S("mag_ring", 0, 1, SkillKind.Active, "Buz Halkası", "Etrafındaki düşmanları 2 sn dondurur.", "BookIce", 10f, KeyCode.Q),
            S("mag_brittle", 0, 2, SkillKind.Passive, "Kırılgan", "Donmuş düşmanlar 2 kat hasar alır.", "OrbWater"),
            S("mag_icearmor", 0, 3, SkillKind.Passive, "Buz Zırhı", "%15 az hasar alırsın ve sana vuran düşman yavaşlar.", "Armor"),
            S("mag_blizzard", 0, 4, SkillKind.Ultimate, "Kar Fırtınası", "İmleçte 6 sn süren, hasar veren ve yavaşlatan bir fırtına.", "Mist", 55f, KeyCode.R),

            S("mag_ignite", 1, 0, SkillKind.Passive, "Tutuşturma", "Büyülerin düşmanı 3 sn yakar.", "OrbFire"),
            S("mag_fireball", 1, 1, SkillKind.Active, "Ateş Topu", "Çarptığı yerde patlayan büyük bir ateş topu.", "Fireball", 8f, KeyCode.F),
            S("mag_spread", 1, 2, SkillKind.Passive, "Alev Yayılımı", "Yanan bir düşman ölünce ateş yanındakilere sıçrar.", "BookFire"),
            S("mag_inferno", 1, 3, SkillKind.Passive, "Cehennem", "Yanma hasarı 2 katına çıkar.", "Alchemy"),
            S("mag_meteor", 1, 4, SkillKind.Ultimate, "Meteor", "İmleçteki alana 1.5 sn sonra dev bir meteor düşer.", "RockSpike", 60f, KeyCode.G),

            S("mag_static", 2, 0, SkillKind.Passive, "Statik", "Her 4. büyün çarptığı yerden 2 düşmana şimşek sıçratır.", "BookThunder"),
            S("mag_blink", 2, 1, SkillKind.Active, "Işınlanma", "İmlece ışınlanırsın (en fazla 6 birim).", "Permutation", 6f, KeyCode.X),
            S("mag_shock", 2, 2, SkillKind.Active, "Şimşek Kalkanı", "6 sn boyunca yanına gelen düşmanlara elektrik çarpar.", "OrbLight", 18f, KeyCode.C),
            S("mag_overload", 2, 3, SkillKind.Passive, "Aşırı Yük", "%15 daha hızlı büyü yaparsın.", "Upgrade"),
            S("mag_arcane", 2, 4, SkillKind.Passive, "Arkan Ustası", "Tüm yeteneklerin bekleme süresi %20 kısalır.", "LuckUpgrade"),
        };

        // ================= HANK (Tetikçi) =================
        branchNames["gunslinger"] = new[] { "KESKİN NİŞANCI", "SİLAHŞOR", "KANUN KAÇAĞI" };
        trees["gunslinger"] = new[]
        {
            S("gun_steady", 0, 0, SkillKind.Passive, "Sabit El", "%10 kritik vuruş ve %20 daha hızlı mermi.", "Vision"),
            S("gun_deadeye", 0, 1, SkillKind.Active, "Ölü Göz", "3 sn boyunca zaman yavaşlar ve her vuruşun kritik olur.", "Counter", 30f, KeyCode.Q),
            S("gun_head", 0, 2, SkillKind.Passive, "Kafa Vuruşu", "Kritik vuruşların 2.5 kat hasar verir.", "Ring"),
            S("gun_pierce", 0, 3, SkillKind.Passive, "Delici Mermi", "Mermilerin bir düşmanı delip arkasındakine de vurur.", "Kunai"),
            S("gun_last", 0, 4, SkillKind.Ultimate, "Son Mermi", "Herkesi delen dev bir atış (5 kat hasar). Canı %35'in altındaki düşmanı anında öldürür.", "Death", 45f, KeyCode.V),

            S("gun_reload", 1, 0, SkillKind.Passive, "Hızlı Doldurma", "Şarjörü %40 daha hızlı doldurursun.", "Repair"),
            S("gun_fan", 1, 1, SkillKind.Active, "Yelpaze Ateşi", "Şarjördeki tüm mermileri bir anda yelpaze şeklinde boşaltır.", "Shuriken", 8f, KeyCode.F),
            S("gun_bigmag", 1, 2, SkillKind.Passive, "Büyük Şarjör", "Şarjörün 6'dan 8 mermiye çıkar.", "Scroll"),
            S("gun_hot", 1, 3, SkillKind.Passive, "Sıcak Namlu", "Art arda isabet ettikçe ateş hızın artar (en fazla %40).", "OrbFire"),
            S("gun_storm", 1, 4, SkillKind.Ultimate, "Kurşun Yağmuru", "4 sn boyunca mermi harcamadan etrafına durmadan ateş edersin.", "Rain", 55f, KeyCode.G),

            S("gun_dynamite", 2, 0, SkillKind.Active, "Dinamit", "İmlece dinamit atarsın, kısa süre sonra patlar.", "Explosion", 10f, KeyCode.C),
            S("gun_roll", 2, 1, SkillKind.Active, "Yuvarlanma", "İmlece doğru yuvarlanırsın, bu sırada hasar almazsın.", "Boot", 5f, KeyCode.X),
            S("gun_bounty", 2, 2, SkillKind.Passive, "Ödül Avcısı", "Topladığın altın %30 artar.", "Money"),
            S("gun_dirty", 2, 3, SkillKind.Passive, "Kirli Numara", "Dinamit patladığı yerdekileri 2 sn sersemletir.", "Mist"),
            S("gun_legend", 2, 4, SkillKind.Passive, "Efsane", "Her düşman öldürdüğünde şarjörüne anında 1 mermi gelir.", "Amulet"),
        };

        // ================= ULFRIC (Berserker) =================
        branchNames["berserker"] = new[] { "ÖFKE", "KASAP", "VAHŞİ" };
        trees["berserker"] = new[]
        {
            S("ber_anger", 0, 0, SkillKind.Passive, "Kızgınlık", "Öfke bonusun %60'tan %90'a çıkar.", "AttackUpgrade"),
            S("ber_cry", 0, 1, SkillKind.Active, "Savaş Çığlığı", "Etrafındaki düşmanlar 2 sn korkup senden kaçar.", "Sing", 14f, KeyCode.Q),
            S("ber_thirst", 0, 2, SkillKind.Passive, "Kana Susamış", "Her düşman öldürdüğünde canının %8'i dolar.", "Heal"),
            S("ber_defy", 0, 3, SkillKind.Passive, "Ölüme Meydan", "Canın %30'un altındayken %25 az hasar alırsın.", "DefenseUpgrade"),
            S("ber_frenzy", 0, 4, SkillKind.Ultimate, "Çılgınlık", "8 sn boyunca iki kat hızlı saldırır ve %50 fazla hasar verirsin.", "BookFire", 60f, KeyCode.R),

            S("ber_heavy", 1, 0, SkillKind.Passive, "Ağır Balta", "Balta hasarın %15 artar.", "Upgrade"),
            S("ber_throw", 1, 1, SkillKind.Active, "Balta Fırlat", "Gidip geri dönen bir balta fırlatırsın, yolundaki herkese vurur.", "Hook", 7f, KeyCode.F),
            S("ber_slam", 1, 2, SkillKind.Active, "Yere Vur", "Baltayı yere vurursun: etrafa hasar ve 1.2 sn sersemletme.", "RockSpike", 10f, KeyCode.C),
            S("ber_execute", 1, 3, SkillKind.Passive, "İnfaz", "Canı %20'nin altındaki düşmanlara 2 kat hasar verirsin.", "Death"),
            S("ber_whirl", 1, 4, SkillKind.Ultimate, "Kasırga", "5 sn boyunca dönerek ilerler, etrafındaki herkese vurursun.", "BookWind", 55f, KeyCode.G),

            S("ber_hide", 2, 0, SkillKind.Passive, "Kalın Deri", "Azami canın 40 artar.", "Armor"),
            S("ber_leap", 2, 1, SkillKind.Active, "Atılma", "İmlece zıplarsın, indiğin yerdeki düşmanlara hasar verirsin.", "Boot", 8f, KeyCode.X),
            S("ber_wolf", 2, 2, SkillKind.Passive, "Kurt Ruhu", "%10 daha hızlısın ve soğukta %30 daha yavaş donarsın.", "Moon"),
            S("ber_regen", 2, 3, SkillKind.Passive, "Yenilenme", "4 sn hasar almazsan canın saniyede 4 dolar.", "Potion"),
            S("ber_undying", 2, 4, SkillKind.Passive, "Ölümsüz Öfke", "Ölümcül bir darbe aldığında 4 sn ölmezsin. 3 dakikada bir çalışır.", "Amulet"),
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
