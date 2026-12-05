using System.Collections.Generic;
using UnityEngine;

// Yeteneklerin kullandığı görseller (ikonlar, iskelet sheet'leri, efektler). Build'e girsinler diye tek bir asset'te tutuluyor.
// Assets/Resources/Skills/SkillAssets.asset
[CreateAssetMenu(menuName = "Grandfather/Skill Assets")]
public class SkillAssets : ScriptableObject
{
    [System.Serializable]
    public class Entry { public string key; public Object asset; }
    public List<Entry> entries = new List<Entry>();

    static SkillAssets instance;
    Dictionary<string, Object> map;

    public static SkillAssets Instance
    {
        get { if (instance == null) instance = Resources.Load<SkillAssets>("Skills/SkillAssets"); return instance; }
    }

    public static T Get<T>(string key) where T : Object
    {
        var i = Instance;
        if (i == null || string.IsNullOrEmpty(key)) return null;
        if (i.map == null)
        {
            i.map = new Dictionary<string, Object>();
            foreach (var e in i.entries) if (e != null && !string.IsNullOrEmpty(e.key)) i.map[e.key] = e.asset;
        }
        return i.map.TryGetValue(key, out var o) ? o as T : null;
    }

    public static Sprite Icon(string name, bool disabled = false)
    {
        var s = disabled ? Get<Sprite>("icon/" + name + "Disabled") : null;
        return s != null ? s : Get<Sprite>("icon/" + name);
    }
}
