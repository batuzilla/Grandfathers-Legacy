#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Ayı yuvası piksel çizimlerini üretir (16 piksel = 1 birim):
// BearDen.png (açık mağara ağzı), BearDen_Closed.png (kaya ile kapanmış).
// Menü: Tools > Grandfather > Ayı Yuvası Görsellerini Üret
public static class DenArt
{
    const int W = 56, H = 44;
    const string Dir = "Assets/Sprites/Generated/";

    static readonly Color Outline = new Color32(38, 28, 32, 255);
    static readonly Color Dark = new Color32(78, 70, 74, 255);
    static readonly Color Mid = new Color32(116, 106, 104, 255);
    static readonly Color Light = new Color32(158, 146, 136, 255);
    static readonly Color Top = new Color32(192, 180, 164, 255);
    static readonly Color Moss = new Color32(92, 128, 64, 255);
    static readonly Color MossLight = new Color32(128, 164, 80, 255);
    static readonly Color Hole = new Color32(14, 10, 14, 255);
    static readonly Color HoleRim = new Color32(36, 26, 30, 255);
    static readonly Color Dirt = new Color32(104, 74, 52, 255);
    static readonly Color DirtLight = new Color32(138, 100, 66, 255);

    // Kaya yığını: (x, y, yarıçap) — y aşağıdan yukarı
    static readonly float[,] Pile = {
        { 9, 10, 8 }, { 18, 18, 11 }, { 29, 23, 13 }, { 40, 17, 11 }, { 48, 9, 7.5f },
        { 23, 30, 8 }, { 35, 31, 7.5f }, { 14, 8, 7 }, { 43, 8, 7 }
    };

    [MenuItem("Tools/Grandfather/Ayı Yuvası Görsellerini Üret")]
    public static void Generate()
    {
        if (!System.IO.Directory.Exists(Dir)) System.IO.Directory.CreateDirectory(Dir);
        Save(Draw(false), "BearDen.png");
        Save(Draw(true), "BearDen_Closed.png");
        Save(Eyes(), "BearDen_Eyes.png");
        AssetDatabase.Refresh();
        foreach (var n in new[] { "BearDen.png", "BearDen_Closed.png", "BearDen_Eyes.png" })
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(Dir + n);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 16;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.spritePivot = new Vector2(0.5f, 0.12f);
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            imp.SetTextureSettings(s);
            imp.SaveAndReimport();
        }
    }

    static void Save(Texture2D t, string name)
    {
        System.IO.File.WriteAllBytes(Dir + name, t.EncodeToPNG());
    }

    static float Hash(int x, int y)
    {
        int h = x * 374761393 + y * 668265263;
        h = (h ^ (h >> 13)) * 1274126177;
        return ((h ^ (h >> 16)) & 1023) / 1023f;
    }

    static Texture2D Draw(bool closed)
    {
        var px = new Color[W * H];
        var inside = new bool[W * H];
        var shade = new float[W * H];

        // Kaya kümeleri: her piksel en öndeki (en aşağıdaki) kayaya aittir, ona göre gölgelenir
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float best = 0f; float light = 0f; bool found = false;
                for (int i = 0; i < Pile.GetLength(0); i++)
                {
                    float dx = x + 0.5f - Pile[i, 0], dy = y + 0.5f - Pile[i, 1], r = Pile[i, 2];
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > r) continue;
                    float front = -Pile[i, 1] + (r - d) * 0.15f;   // aşağıdaki kaya öndedir
                    if (found && front < best) continue;
                    best = front; found = true;
                    float nx = dx / r, ny = dy / r;
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx - ny * ny));
                    light = Mathf.Clamp01(-0.45f * nx + 0.55f * ny + 0.7f * nz);
                    // kaya sınırlarında koyu çizgi
                    if (d > r - 1.1f) light = -1f;
                }
                if (!found) continue;
                inside[y * W + x] = true;
                shade[y * W + x] = light;
            }

        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (!inside[i]) continue;
                float l = shade[i] + (Hash(x, y) - 0.5f) * 0.12f;
                Color c = l < 0f ? Dark : l < 0.45f ? Dark : l < 0.65f ? Mid : l < 0.82f ? Light : Top;
                if (l >= 0f && y > 16 && Hash(x / 3, y / 2 + 7) > 0.72f && l > 0.55f) c = Hash(x, y + 3) > 0.5f ? Moss : MossLight;
                px[i] = c;
            }

        // Mağara ağzı (alt ortada yarım elips)
        float mx = 28.5f, my = 1f, rx = 10.5f, ry = 14f;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = (x + 0.5f - mx) / rx, dy = (y + 0.5f - my) / ry;
                float d = dx * dx + dy * dy;
                if (d > 1f) continue;
                int i = y * W + x;
                if (closed)
                {
                    // ağzı tıkayan küçük kayalar
                    float best = 99f; float lx = 0f, ly = 0f, rr = 1f;
                    float[,] plug = { { 22, 4, 5 }, { 29, 5, 5.5f }, { 35, 4, 4.5f }, { 25, 10, 4.5f }, { 32, 11, 4.5f }, { 28.5f, 15, 3.5f } };
                    for (int k = 0; k < plug.GetLength(0); k++)
                    {
                        float ex = x + 0.5f - plug[k, 0], ey = y + 0.5f - plug[k, 1];
                        float dd = Mathf.Sqrt(ex * ex + ey * ey) / plug[k, 2];
                        if (dd < best) { best = dd; lx = ex; ly = ey; rr = plug[k, 2]; }
                    }
                    if (best > 1f) { px[i] = HoleRim; continue; }
                    float l = Mathf.Clamp01(-0.45f * lx / rr + 0.55f * ly / rr + 0.6f);
                    px[i] = best > 0.82f ? Outline : l < 0.45f ? Dark : l < 0.7f ? Mid : Light;
                    inside[i] = true;
                }
                else
                {
                    px[i] = d > 0.78f ? HoleRim : Hole;
                    inside[i] = true;
                }
            }

        // Önde toprak eşik ve pençe izleri
        for (int x = 15; x < 42; x++)
            for (int y = 0; y < 2; y++)
            {
                int i = y * W + x;
                if (Mathf.Abs(x - 28.5f) < 12f - y * 2) { px[i] = Hash(x, y) > 0.6f ? DirtLight : Dirt; inside[i] = true; }
            }

        // Dış hat
        var outp = (Color[])px.Clone();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (inside[i]) continue;
                bool edge = false;
                for (int k = 0; k < 4 && !edge; k++)
                {
                    int ax = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ay = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (ax < 0 || ay < 0 || ax >= W || ay >= H) continue;
                    if (inside[ay * W + ax]) edge = true;
                }
                outp[i] = edge ? Outline : new Color(0, 0, 0, 0);
            }

        var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Point;
        t.SetPixels(outp);
        t.Apply();
        return t;
    }

    // Karanlıkta parlayan iki kırmızı göz (4x2)
    static Texture2D Eyes()
    {
        var t = new Texture2D(7, 2, TextureFormat.RGBA32, false);
        var clear = new Color(0, 0, 0, 0);
        var red = new Color32(255, 70, 50, 255);
        var hot = new Color32(255, 200, 120, 255);
        for (int x = 0; x < 7; x++) for (int y = 0; y < 2; y++) t.SetPixel(x, y, clear);
        t.SetPixel(0, 0, red); t.SetPixel(1, 0, red); t.SetPixel(1, 1, hot); t.SetPixel(0, 1, red);
        t.SetPixel(5, 0, red); t.SetPixel(6, 0, red); t.SetPixel(5, 1, hot); t.SetPixel(6, 1, red);
        t.Apply();
        return t;
    }
}
#endif
