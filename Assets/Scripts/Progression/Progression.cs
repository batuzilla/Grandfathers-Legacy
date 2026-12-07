using System.Collections.Generic;
using UnityEngine;

// Seviye, XP, skill puanı ve öğrenilen yetenekler. Sahneler arası kalır, yeni oyunda sıfırlanır.
// Skill puanı SADECE iki yerden gelir: seviye atlamak ve boss yenmek.
public static class Progression
{
    // ---------- Ayarlar (dengeyi buradan değiştir) ----------
    public const int MaxLevel = 12;          // 11 puan seviyeden
    public const int PointsPerBoss = 1;      // Dead Eye + 3 dünya boss'u = 4 puan  -> toplam ~15 (ağaç 17 puan istiyor)
    public const int RespecGoldPerPoint = 25;
    public const float HealthPerLevel = 8f;   // her seviye azami cana eklenir

    public static float LevelHealthBonus => (Level - 1) * HealthPerLevel;

    public static int XpToNext(int level) { return 40 + 35 * (level - 1); }

    // ---------- Durum ----------
    public static int Level = 1;
    public static int Xp;
    public static int SkillPoints;
    public static bool God;                   // konsoldan: ölümsüz, bekleme süresi yok
    static readonly Dictionary<string, int> ranks = new Dictionary<string, int>();
    static readonly HashSet<string> bossesCounted = new HashSet<string>();

    public static event System.Action Changed;
    public static event System.Action<int> LeveledUp;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Init()
    {
        Changed = null; LeveledUp = null;
        Reset();
        Health.AnyDied -= OnAnyDied;
        Health.AnyDied += OnAnyDied;
    }

    public static void Reset()
    {
        Level = 1; Xp = 0; SkillPoints = 0; God = false;
        ranks.Clear();
        bossesCounted.Clear();
        Changed?.Invoke();
    }

    public static bool IsMaxLevel => Level >= MaxLevel;

    public static void AddXp(int amount)
    {
        if (amount <= 0 || IsMaxLevel) return;
        Xp += Mathf.RoundToInt(amount * SkillBuffs.XpMul);
        while (!IsMaxLevel && Xp >= XpToNext(Level))
        {
            Xp -= XpToNext(Level);
            Level++;
            SkillPoints++;
            LeveledUp?.Invoke(Level);
            Notice.Show("SEVİYE " + Level + "!  +1 yetenek puanı, +" + (int)HealthPerLevel + " azami can  [K] ağacı aç", 4f);
        }
        if (IsMaxLevel) Xp = 0;
        Changed?.Invoke();
    }

    public static void SetLevel(int level)
    {
        level = Mathf.Clamp(level, 1, MaxLevel);
        while (Level < level) { Level++; SkillPoints++; }
        Xp = 0;
        Changed?.Invoke();
    }

    // Boss yenilince (aynı boss iki kez puan vermez)
    public static void BossDefeated(string bossId)
    {
        if (!bossesCounted.Add(bossId)) return;
        SkillPoints += PointsPerBoss;
        AddXp(150);
        Notice.Show("BOSS YENİLDİ!  +" + PointsPerBoss + " yetenek puanı", 4f);
        Changed?.Invoke();
    }

    // ---------- Kayıt ----------
    public static void Export(List<string> ids, List<int> rk, List<string> bosses)
    {
        foreach (var kv in ranks) { ids.Add(kv.Key); rk.Add(kv.Value); }
        bosses.AddRange(bossesCounted);
    }

    public static void Import(int level, int xp, int points, List<string> ids, List<int> rk, List<string> bosses)
    {
        ranks.Clear(); bossesCounted.Clear();
        Level = Mathf.Clamp(level, 1, MaxLevel); Xp = Mathf.Max(0, xp); SkillPoints = Mathf.Max(0, points); God = false;
        for (int i = 0; i < ids.Count && i < rk.Count; i++) if (rk[i] > 0) ranks[ids[i]] = rk[i];
        foreach (var b in bosses) bossesCounted.Add(b);
        Changed?.Invoke();
    }

    public static void AddPoints(int n) { SkillPoints = Mathf.Max(0, SkillPoints + n); Changed?.Invoke(); }

    // ---------- Yetenekler ----------
    public static int Rank(string skillId) { return ranks.TryGetValue(skillId, out var r) ? r : 0; }
    public static bool Has(string skillId) { return Rank(skillId) > 0; }

    public static int SpentPoints
    {
        get { int s = 0; foreach (var kv in ranks) s += kv.Value; return s; }
    }

    public static bool CanLearn(SkillDef s)
    {
        if (s == null || SkillPoints <= 0) return false;
        if (Rank(s.id) >= s.maxRank) return false;
        return RequirementMet(s);
    }

    public static bool RequirementMet(SkillDef s)
    {
        if (s.tier == 0) return true;
        var prev = SkillDefs.At(PlayerClass.Current != null ? PlayerClass.Current.id : "", s.branch, s.tier - 1);
        return prev == null || Has(prev.id);
    }

    public static bool Learn(SkillDef s)
    {
        if (!CanLearn(s)) return false;
        ranks[s.id] = Rank(s.id) + 1;
        SkillPoints--;
        Changed?.Invoke();
        return true;
    }

    public static int RespecCost => SpentPoints * RespecGoldPerPoint;

    public static bool Respec()
    {
        int spent = SpentPoints;
        if (spent == 0) return false;
        if (!God && !Coin.Spend(RespecCost)) return false;
        ranks.Clear();
        SkillPoints += spent;
        Changed?.Invoke();
        return true;
    }

    // ---------- XP kaynakları ----------
    static void OnAnyDied(Health h)
    {
        if (h == null || h.CompareTag("Player")) return;
        if (h.GetComponent<BossAnimator>() != null)
        {
            BossDefeated(h.gameObject.name);
            return;
        }
        if (h.GetComponent<Enemy>() != null)
        {
            float baseHp = h.maxHealth / Mathf.Max(0.01f, Difficulty.EnemyHealth);
            AddXp(Mathf.Max(3, Mathf.RoundToInt(baseHp / 5f)));
        }
        else if (h.GetComponent<Deer>() != null) AddXp(4);
    }
}
