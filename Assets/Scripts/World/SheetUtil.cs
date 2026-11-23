using System.Collections.Generic;
using UnityEngine;

public static class SheetUtil
{
    // Aynı sprite sheet'i her düşman/duman için tekrar kesmek yerine bir kere kesip saklıyoruz.
    // Sprite.Create ile üretilen sprite'lar otomatik silinmediği için önbelleksiz hali RAM'i şişiriyordu.
    static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearCache() { cache.Clear(); }

    public static Sprite[] Slice(Texture2D tex, int cellW, int cellH, float ppu = 16f)
    {
        string key = tex.GetInstanceID() + "_" + cellW + "_" + cellH + "_" + ppu;
        Sprite[] cached;
        if (cache.TryGetValue(key, out cached) && cached.Length > 0 && cached[0] != null) return cached;

        tex.filterMode = FilterMode.Point;
        int cols = tex.width / cellW;
        int rows = tex.height / cellH;
        var result = new Sprite[cols * rows];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var rect = new Rect(c * cellW, tex.height - (r + 1) * cellH, cellW, cellH);
                result[r * cols + c] = Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f), ppu);
            }
        cache[key] = result;
        return result;
    }
}
