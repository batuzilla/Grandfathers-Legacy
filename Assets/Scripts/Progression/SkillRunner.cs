using System.Collections.Generic;
using UnityEngine;

// Oyuncunun yetenekleri: tuşla aktif yetenek kullanma, bekleme süreleri, pasiflerin uygulanması.
// Sınıfa özel davranış ClassSkillSet alt sınıflarında (ör. NecromancerSkills).
public class SkillRunner : MonoBehaviour
{
    public static SkillRunner Instance;
    static readonly Dictionary<string, float> readyAt = new Dictionary<string, float>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { readyAt.Clear(); }

    public ClassWeapon Weapon { get; private set; }
    public Health Health { get; private set; }
    public string ClassId { get; private set; }
    BowShooter shooter;
    ClassSkillSet impl;
    Camera cam;

    void Start()
    {
        Instance = this;
        Weapon = GetComponent<ClassWeapon>();
        Health = GetComponent<Health>();
        shooter = GetComponent<BowShooter>();
        cam = Camera.main;
        ClassId = PlayerClass.Current != null ? PlayerClass.Current.id : "";
        impl = ClassSkillSet.Create(ClassId, this);
        Progression.Changed += ApplyPassives;
        ApplyPassives();
    }

    void OnDestroy()
    {
        Progression.Changed -= ApplyPassives;
        if (impl != null) impl.Dispose();
        if (Instance == this) Instance = null;
    }

    void ApplyPassives() { if (impl != null) impl.ApplyPassives(); }

    public Vector2 MouseWorld
    {
        get
        {
            if (cam == null) cam = Camera.main;
            if (cam == null) return transform.position;
            var m = Input.mousePosition;
            m.z = Mathf.Abs(cam.transform.position.z);
            return cam.ScreenToWorldPoint(m);
        }
    }

    public float Remaining(SkillDef s)
    {
        if (s == null || Progression.God) return 0f;
        return readyAt.TryGetValue(s.id, out var t) ? Mathf.Max(0f, t - Time.time) : 0f;
    }

    void Update()
    {
        if (impl == null) return;
        impl.Tick();

        if (Time.timeScale == 0f || UIBlock.Active) return;
        if (shooter != null && !shooter.enabled) return;   // ara sahne
        if (Health != null && Health.IsDead) return;

        foreach (var s in SkillDefs.For(ClassId))
        {
            if (!s.IsActive || s.key == KeyCode.None || !Progression.Has(s.id)) continue;
            if (Input.GetKeyDown(s.key)) TryCast(s);
        }
    }

    public void TryCast(SkillDef s)
    {
        if (Remaining(s) > 0f)
        {
            FloatingText.Spawn((Vector2)transform.position + Vector2.up, Mathf.CeilToInt(Remaining(s)) + " sn", new Color(1f, 1f, 1f, 0.8f), 40);
            return;
        }
        if (impl.Cast(s)) readyAt[s.id] = Time.time + s.cooldown;
    }
}

// Sınıfa özel yetenek davranışı
public abstract class ClassSkillSet
{
    protected SkillRunner r;
    protected ClassSkillSet(SkillRunner runner) { r = runner; }

    public static ClassSkillSet Create(string classId, SkillRunner runner)
    {
        switch (classId)
        {
            case "necromancer": return new NecromancerSkills(runner);
            default: return null;   // diğer sınıflar sırayla eklenecek
        }
    }

    public virtual void ApplyPassives() { }
    public virtual void Tick() { }
    public abstract bool Cast(SkillDef s);
    public virtual void Dispose() { }

    protected static bool Has(string id) { return Progression.Has(id); }
    protected static int Rank(string id) { return Progression.Rank(id); }
    protected static float DamageMul => PlayerClass.DamageMul;
}
