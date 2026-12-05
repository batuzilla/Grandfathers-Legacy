using System;
using UnityEngine;

public class Health : MonoBehaviour
{
    public float maxHealth = 100f;
    public float Current { get; private set; }
    public bool IsDead { get; private set; }

    public event Action<float, float> OnChanged;
    public event Action OnDied;
    public static event Action<Health> AnyDied;   // XP, lanet bulaşması, cesetten iskelet vb.

    [Header("Yetenek kancaları")]
    public float incomingMul = 1f;      // lanet vb. (düşmanlar için)
    public float shield;                // önce bu erir (Ruh Kalkanı)
    public Func<Health, float, float> filter;   // son söz: hasarı değiştirebilir (Ölümsüz, dokunulmazlık)

    bool isPlayer;
    bool difficultyApplied;

    void Awake()
    {
        Current = maxHealth;
        isPlayer = CompareTag("Player");
    }

    void Start()
    {
        // Zorluk: düşman ve boss canı (bir kez uygulanır)
        if (!difficultyApplied && !isPlayer && (GetComponent<Enemy>() != null || GetComponent<BossAnimator>() != null))
        {
            difficultyApplied = true;
            float ratio = maxHealth > 0f ? Current / maxHealth : 1f;
            maxHealth *= Difficulty.EnemyHealth;
            Current = maxHealth * ratio;
            OnChanged?.Invoke(Current, maxHealth);
        }
    }

    // Sınıf seçimi gibi durumlarda azami canı değiştirir, mevcut can oranını korur.
    public void SetMax(float newMax)
    {
        if (newMax <= 0f) return;
        float ratio = maxHealth > 0f ? Current / maxHealth : 1f;
        maxHealth = newMax;
        Current = IsDead ? 0f : Mathf.Max(1f, maxHealth * ratio);
        OnChanged?.Invoke(Current, maxHealth);
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;
        if (isPlayer)
        {
            if (Progression.God || Time.time < SkillBuffs.InvulnUntil) return;
            amount *= Difficulty.PlayerDamageTaken * PlayerClass.DamageTakenMul;
        }
        amount *= incomingMul;
        if (shield > 0f)
        {
            float absorbed = Mathf.Min(shield, amount);
            shield -= absorbed;
            amount -= absorbed;
        }
        if (filter != null) amount = filter(this, amount);
        if (amount <= 0f) return;
        Current = Mathf.Max(0f, Current - amount);
        OnChanged?.Invoke(Current, maxHealth);
        if (Current <= 0f)
        {
            IsDead = true;
            OnDied?.Invoke();
            AnyDied?.Invoke(this);
        }
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        OnChanged?.Invoke(Current, maxHealth);
    }

    public void Revive(float health)
    {
        IsDead = false;
        Current = Mathf.Clamp(health, 1f, maxHealth);
        OnChanged?.Invoke(Current, maxHealth);
    }
}
