#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Çöl ve volkan dünyalarının dokuları: kar dokusunun (TilesetFloor/TilesetNature düzeni) karlı parçaları yerine
// Ninja Adventure paketinin gerçek çöl / volkan parçaları konur. Kurucu aynı karo adlarını kullandığı için
// harita kodu değişmeden temaya uygun görünür. Kaynaklar: TilesetFloor (kum, toprak, lav), TilesetDesert (palmiye, kemik),
// TilesetNature (kaya, kuru ağaç, kristal). Hepsi CC0.
public static class BiomeArt
{
    const string TS = "Assets/Sprites/Ninja Adventure - Asset Pack/Backgrounds/Tilesets/";

    static Texture2D Load(string p)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        t.LoadImage(File.ReadAllBytes(p));
        return t;
    }

    // Üstten ölçülen dikdörtgenle oku / yaz
    static Color[] Get(Texture2D t, int x, int yTop, int w, int h) { return t.GetPixels(x, t.height - yTop - h, w, h); }
    static void Put(Texture2D t, int x, int yTop, int w, int h, Color[] px) { t.SetPixels(x, t.height - yTop - h, w, h, px); }

    // ------------------------------------------------------------------ zemin
    // Kar bloğu (satır 14-20, sütun 0-10) ve buz gölü (satır 21-25) yerine temaya ait blok
    public static void Floor(string dst, bool desert)
    {
        var f = Load(TS + "TilesetFloor.png");
        var src = Load(TS + "TilesetFloor.png");
        // zemin rengi (taban karosu) ve göl kenarı için örnek
        for (int r = 14; r <= 20; r++)
            for (int c = 0; c <= 10; c++)
            {
                var px = desert ? Get(src, c * 16, (r - 14) * 16, 16, 16) : Get(src, (c + 11) * 16, r * 16, 16, 16);
                if (!desert) for (int i = 0; i < px.Length; i++) px[i] = Basalt(px[i]);
                Put(f, c * 16, r * 16, 16, 16, px);
            }
        Color ground = Avg(Get(f, 0, 19 * 16, 16, 16));
        for (int r = 21; r <= 25; r++)
            for (int c = 0; c <= 10; c++)
            {
                if (r * 16 + 16 > f.height) continue;
                var px = desert ? Get(src, c * 16, r * 16, 16, 16) : Get(src, (c + 11) * 16, r * 16, 16, 16);
                for (int i = 0; i < px.Length; i++) px[i] = LakePixel(px[i], ground, desert);
                Put(f, c * 16, r * 16, 16, 16, px);
            }
        f.Apply();
        File.WriteAllBytes(dst, f.EncodeToPNG());
    }

    static Color Avg(Color[] px)
    {
        Color s = Color.clear; int n = 0;
        foreach (var p in px) if (p.a > 0.5f) { s += p; n++; }
        return n > 0 ? s / n : Color.gray;
    }

    // Göl karosunun beyaz kenarı zemine karışsın; içi çölde vaha suyu, volkanda lav
    static Color LakePixel(Color c, Color ground, bool desert)
    {
        if (c.a < 0.01f) return c;
        float h, s, v; Color.RGBToHSV(c, out h, out s, out v);
        Color o;
        if (s < 0.14f) o = Color.Lerp(ground * 0.72f, ground, Mathf.InverseLerp(0.6f, 1f, v));   // kenar: zemin tonu
        else if (desert)
        {
            float lum = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
            o = Color.Lerp(new Color(0.05f, 0.42f, 0.5f), new Color(0.42f, 0.88f, 0.86f), Mathf.InverseLerp(0.45f, 0.95f, lum));
        }
        else o = Color.Lerp(c, new Color(1f, 0.35f, 0.05f), 0.25f);   // lav: biraz daha kızıl
        o.a = c.a;
        return o;
    }

    // Toprak -> koyu bazalt / kül
    static Color Basalt(Color c)
    {
        if (c.a < 0.01f) return c;
        float lum = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
        var o = Color.Lerp(new Color(0.09f, 0.07f, 0.08f), new Color(0.42f, 0.33f, 0.32f), Mathf.Clamp01(lum * 1.35f));
        o.a = c.a;
        return o;
    }

    // Kömürleşmiş (ağaç) ve bazalt (kaya) ve ateş (kristal) boyaları
    static Color Charred(Color c)
    {
        if (c.a < 0.01f) return c;
        float lum = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
        var o = Color.Lerp(new Color(0.06f, 0.04f, 0.04f), new Color(0.38f, 0.2f, 0.14f), Mathf.Clamp01(lum * 1.4f));
        o.a = c.a; return o;
    }
    static Color Fire(Color c)
    {
        if (c.a < 0.01f) return c;
        float lum = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
        var o = Color.Lerp(new Color(0.45f, 0.06f, 0.02f), new Color(1f, 0.72f, 0.25f), Mathf.Clamp01(lum * 1.2f));
        o.a = c.a; return o;
    }

    // ------------------------------------------------------------------ 18'lik kenar boşluklu zemin (karo dikişi olmasın)
    public static void Pad(string floorPath, string dst)
    {
        var f = Load(floorPath);
        int cols = f.width / 16, rows = f.height / 16;
        var o = new Texture2D(cols * 18, rows * 18, TextureFormat.RGBA32, false);
        var clear = new Color[o.width * o.height];
        o.SetPixels(clear);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var px = Get(f, c * 16, r * 16, 16, 16);
                var big = new Color[18 * 18];
                for (int y = 0; y < 18; y++)
                    for (int x = 0; x < 18; x++)
                    {
                        int sx = Mathf.Clamp(x - 1, 0, 15), sy = Mathf.Clamp(y - 1, 0, 15);
                        big[y * 18 + x] = px[sy * 16 + sx];
                    }
                Put(o, c * 18, r * 18, 18, 18, big);
            }
        o.Apply();
        File.WriteAllBytes(dst, o.EncodeToPNG());
    }

    // ------------------------------------------------------------------ doğa (ağaç, kaya, süs)
    // Hedef: SnowWorldBuilder.NatureRects (alttan ölçülü). Kaynak: üstten ölçülü dikdörtgen + boya
    class Src { public string tex; public int x, y, w, h; public System.Func<Color, Color> paint; public Src(string t, int x, int y, int w, int h, System.Func<Color, Color> p = null) { tex = t; this.x = x; this.y = y; this.w = w; this.h = h; paint = p; } }

    static readonly Dictionary<string, RectInt> Rects = new Dictionary<string, RectInt>
    {
        { "PineGreenSnow", new RectInt(128, 304, 32, 32) }, { "PineSnow", new RectInt(160, 304, 32, 32) },
        { "SnowBush", new RectInt(192, 304, 32, 32) }, { "DeadTree", new RectInt(64, 304, 32, 32) },
        { "PineGroupSnow", new RectInt(128, 208, 64, 48) }, { "PineGroupGreen", new RectInt(64, 208, 64, 48) },
        { "WhiteTree", new RectInt(96, 0, 48, 48) }, { "SnowBushCluster", new RectInt(128, 256, 64, 48) },
        { "SnowRock", new RectInt(32, 112, 32, 32) }, { "TealRock", new RectInt(0, 112, 32, 32) },
        { "SmallSnowRock", new RectInt(64, 128, 16, 16) }, { "Snowball", new RectInt(80, 128, 16, 16) },
        { "IceShard", new RectInt(112, 128, 16, 16) }, { "TealPebble", new RectInt(128, 128, 16, 16) },
        { "IceCrystals", new RectInt(144, 128, 16, 16) }, { "FrostGrass", new RectInt(128, 112, 16, 16) },
        { "FrostSprig", new RectInt(144, 112, 16, 16) }, { "Stump", new RectInt(192, 112, 16, 16) },
    };

    const string N = TS + "TilesetNature.png", D = TS + "TilesetDesert.png";

    public static void Nature(string dst, bool desert)
    {
        var map = desert ? DesertMap() : VolcanoMap();
        var o = Load(N);
        var texCache = new Dictionary<string, Texture2D>();
        foreach (var kv in map)
        {
            RectInt r; if (!Rects.TryGetValue(kv.Key, out r)) continue;
            var s = kv.Value;
            Texture2D st; if (!texCache.TryGetValue(s.tex, out st)) { st = Load(s.tex); texCache[s.tex] = st; }
            var px = Get(st, s.x, s.y, s.w, s.h);
            if (s.paint != null) for (int i = 0; i < px.Length; i++) px[i] = s.paint(px[i]);
            RemoveSlivers(px, s.w, s.h);
            // hedefi temizle, kaynağı alt-ortaya hizala
            o.SetPixels(r.x, r.y, r.width, r.height, new Color[r.width * r.height]);
            int w = Mathf.Min(s.w, r.width), h = Mathf.Min(s.h, r.height);
            int ox = r.x + (r.width - w) / 2, oy = r.y;
            var cut = new Color[w * h];
            int sx0 = (s.w - w) / 2;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) cut[y * w + x] = px[y * s.w + sx0 + x];
            o.SetPixels(ox, oy, w, h, cut);
            // 1 px boş kenar: komşu parçanın kenarı sızmasın (karo dikiş çizgisi)
            for (int y = r.y; y < r.y + r.height; y++) { o.SetPixel(r.x, y, Color.clear); o.SetPixel(r.x + r.width - 1, y, Color.clear); }
        }
        o.Apply();
        File.WriteAllBytes(dst, o.EncodeToPNG());
    }

    // Kaynak dikdörtgene komşu parçadan sızan 1-2 piksellik ince çizgileri sil
    static void RemoveSlivers(Color[] px, int w, int h)
    {
        var seen = new bool[px.Length];
        var stack = new Stack<int>();
        var comp = new List<int>();
        for (int i = 0; i < px.Length; i++)
        {
            if (seen[i] || px[i].a < 0.05f) continue;
            comp.Clear(); stack.Push(i); seen[i] = true;
            int minX = w, maxX = -1, minY = h, maxY = -1;
            while (stack.Count > 0)
            {
                int k = stack.Pop(); comp.Add(k);
                int x = k % w, y = k / w;
                if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int n = ny * w + nx;
                    if (seen[n] || px[n].a < 0.05f) continue;
                    seen[n] = true; stack.Push(n);
                }
            }
            bool thin = (maxX - minX) <= 1 || (maxY - minY) <= 1;
            bool edge = minX == 0 || maxX == w - 1;
            if (thin || (edge && comp.Count < 10)) foreach (var k in comp) px[k] = Color.clear;
        }
    }

    static Dictionary<string, Src> DesertMap()
    {
        System.Func<Color, Color> dark = c => new Color(c.r * 0.82f, c.g * 0.8f, c.b * 0.78f, c.a);
        System.Func<Color, Color> dry = c => { float h, s, v; Color.RGBToHSV(c, out h, out s, out v); if (h > 0.15f && h < 0.45f) { float l = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b; var o = Color.Lerp(new Color(0.35f, 0.24f, 0.12f), new Color(0.86f, 0.7f, 0.42f), Mathf.Clamp01(l * 1.3f)); o.a = c.a; return o; } return c; };
        return new Dictionary<string, Src>
        {
            { "PineSnow", new Src(N, 208, 128, 32, 32) },            // kum kayası (orman duvarı, kazma ile taş)
            { "PineGreenSnow", new Src(D, 160, 160, 32, 32) },       // palmiye (balta ile odun)
            { "DeadTree", new Src(N, 64, 0, 32, 32) },               // kuru ağaç
            { "SnowBush", new Src(D, 128, 160, 32, 32, dry) },            // kuru dikenli çalı
            { "PineGroupSnow", new Src(N, 192, 80, 64, 48) },        // kaya kümesi
            { "PineGroupGreen", new Src(D, 160, 64, 64, 48) },       // palmiye kümesi
            { "WhiteTree", new Src(N, 336, 160, 32, 48) },           // uzun kum kayası
            { "SnowBushCluster", new Src(D, 160, 112, 64, 48) },     // palmiye kümesi 2
            { "SnowRock", new Src(N, 208, 128, 32, 32, dark) },
            { "TealRock", new Src(N, 208, 128, 32, 32, c => new Color(c.r * 0.9f, c.g * 0.85f, c.b * 0.8f, c.a)) },
            { "SmallSnowRock", new Src(N, 240, 288, 16, 16) },       // çakıl
            { "TealPebble", new Src(N, 256, 288, 16, 16) },
            { "Snowball", new Src(D, 304, 176, 16, 16) },            // kemik
            { "IceShard", new Src(D, 256, 176, 16, 16) },            // kafatası / kemik
            { "IceCrystals", new Src(N, 0, 224, 16, 16) },           // altın kristal
            { "FrostGrass", new Src(N, 192, 176, 16, 16) },          // kuru ot
            { "FrostSprig", new Src(N, 208, 176, 16, 16, dry) },     // kuru dal
        };
    }

    static Dictionary<string, Src> VolcanoMap()
    {
        System.Func<Color, Color> basalt = c => Basalt(c), charred = c => Charred(c), fire = c => Fire(c);
        System.Func<Color, Color> ember = c => { var b = Basalt(c); return new Color(Mathf.Min(1f, b.r * 1.5f + 0.05f), b.g * 0.9f, b.b * 0.8f, b.a); };
        return new Dictionary<string, Src>
        {
            { "PineSnow", new Src(N, 256, 128, 32, 32, basalt) },    // bazalt kaya (duvar, kazma ile taş)
            { "PineGreenSnow", new Src(N, 64, 0, 32, 32, charred) }, // yanık ağaç (balta ile odun)
            { "DeadTree", new Src(N, 64, 0, 32, 32, charred) },
            { "SnowBush", new Src(N, 112, 224, 32, 32, fire) },      // kor çalısı
            { "PineGroupSnow", new Src(N, 256, 80, 64, 48, basalt) },
            { "PineGroupGreen", new Src(N, 0, 80, 64, 48, charred) },// yanık orman
            { "WhiteTree", new Src(N, 336, 224, 32, 48, basalt) },
            { "SnowBushCluster", new Src(N, 192, 80, 64, 48, ember) },
            { "SnowRock", new Src(N, 256, 128, 32, 32, ember) },
            { "TealRock", new Src(N, 256, 128, 32, 32, basalt) },
            { "SmallSnowRock", new Src(N, 288, 144, 16, 16, basalt) },
            { "TealPebble", new Src(N, 240, 288, 16, 16, basalt) },
            { "Snowball", new Src(D, 304, 176, 16, 16) },            // kemik
            { "IceShard", new Src(N, 0, 224, 16, 16, fire) },        // ateş kristali
            { "IceCrystals", new Src(N, 0, 240, 16, 16, fire) },
            { "FrostGrass", new Src(N, 192, 176, 16, 16, fire) },    // kor otu
            { "FrostSprig", new Src(N, 208, 176, 16, 16, charred) }, // kömür dal
            { "Stump", new Src(N, 192, 208, 16, 16, charred) },
        };
    }

    // Önizleme: Temp/biome_<ad>.png
    [MenuItem("Tools/Grandfather/Biyom Dokularını Üret (önizleme)")]
    public static void Preview()
    {
        Floor("Temp/biome_desert_floor.png", true); Floor("Temp/biome_volcano_floor.png", false);
        Nature("Temp/biome_desert_nature.png", true); Nature("Temp/biome_volcano_nature.png", false);
    }
}
#endif
