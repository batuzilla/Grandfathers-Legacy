using System.Collections.Generic;
using UnityEngine;

// Oyuncunun animasyonları Knight sheet'ini kullanıyor.
// Bu bileşen her kare, gösterilen sprite'ı seçili sınıfın sheet'indeki aynı kareyle değiştirir.
// Ninja Adventure karakterlerinin hepsi aynı 64x112 düzeni kullandığı için kareler birebir denk gelir.
// Animator ve diğer pozlar (yay çekme vb.) değiştirildikten SONRA çalışsın diye en son sırada.
[DefaultExecutionOrder(10000)]
public class ClassSkin : MonoBehaviour
{
    Texture2D from, to;
    readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
    readonly Dictionary<long, Sprite> cache = new Dictionary<long, Sprite>();

    public void Set(Texture2D baseSheet, Texture2D classSheet)
    {
        from = baseSheet;
        to = (classSheet == baseSheet) ? null : classSheet;
        cache.Clear();
        renderers.Clear();
        GetComponentsInChildren(true, renderers);
    }

    void LateUpdate()
    {
        if (to == null || from == null) return;
        for (int i = 0; i < renderers.Count; i++)
        {
            var sr = renderers[i];
            if (sr == null) continue;
            var s = sr.sprite;
            if (s == null || s.texture != from) continue;
            sr.sprite = Map(s);
        }
    }

    Sprite Map(Sprite s)
    {
        var r = s.rect;
        long key = ((long)(int)r.x << 48) | ((long)(int)r.y << 32) | ((long)(int)r.width << 16) | (long)(int)r.height;
        if (cache.TryGetValue(key, out var mapped)) return mapped;
        // Sınıf sheet'i daha yüksek çözünürlüklü olabilir (ör. 64x64 kareler): kareler oranla eşlenir, dünyadaki boyut aynı kalır
        float k = from.width > 0 ? (float)to.width / from.width : 1f;
        var tr = new Rect(r.x * k, r.y * k, r.width * k, r.height * k);
        if (tr.xMax > to.width + 0.01f || tr.yMax > to.height + 0.01f) { cache[key] = s; return s; }
        var pivot = new Vector2(s.pivot.x / r.width, s.pivot.y / r.height);
        mapped = Sprite.Create(to, tr, pivot, s.pixelsPerUnit * k, 0, SpriteMeshType.FullRect);
        mapped.name = s.name + "_skin";
        cache[key] = mapped;
        return mapped;
    }
}
