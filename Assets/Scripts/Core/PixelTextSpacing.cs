using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Piksel fontun boşluk karakteri çok dar (kelimeler birbirine yapışıyor).
// Bu efekt her boşluktan sonraki harfleri biraz sağa iter ve satırı yeniden hizalar.
[RequireComponent(typeof(Text))]
public class PixelTextSpacing : BaseMeshEffect
{
    [Range(0f, 1f)] public float extraSpace = 0.22f;   // font boyutunun oranı olarak ek boşluk

    static readonly List<UIVertex> verts = new List<UIVertex>();
    static readonly List<int> lineStarts = new List<int>();
    static readonly List<float> lineShifts = new List<float>();

    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive()) return;
        var text = GetComponent<Text>();
        if (text == null || string.IsNullOrEmpty(text.text)) return;

        verts.Clear();
        vh.GetUIVertexStream(verts);   // üçgen akışı: harf başına 6 köşe
        int quads = verts.Count / 6;
        if (quads == 0) return;

        float extra = text.fontSize * extraSpace;
        string s = text.text;
        int q = 0, pending = 0;
        float shift = 0f, lineY = float.NaN;
        lineStarts.Clear();
        lineShifts.Clear();

        for (int i = 0; i < s.Length && q < quads; i++)
        {
            char c = s[i];
            if (text.supportRichText && c == '<')
            {
                int close = s.IndexOf('>', i);
                if (close > i && IsTag(s.Substring(i + 1, close - i - 1))) { i = close; continue; }
            }
            if (c == ' ' || c == ' ') { pending++; continue; }
            if (char.IsWhiteSpace(c)) { pending = 0; continue; }

            float y = verts[q * 6].position.y;
            for (int k = 1; k < 6; k++) y = Mathf.Min(y, verts[q * 6 + k].position.y);
            if (float.IsNaN(lineY) || Mathf.Abs(y - lineY) > text.fontSize * 0.6f)
            {
                if (lineStarts.Count > 0) lineShifts.Add(shift);
                lineStarts.Add(q);
                shift = 0f;
                pending = 0;
                lineY = y;
            }
            shift += pending * extra;
            pending = 0;
            for (int k = 0; k < 6; k++)
            {
                var v = verts[q * 6 + k];
                v.position.x += shift;
                verts[q * 6 + k] = v;
            }
            q++;
        }
        if (lineStarts.Count > 0) lineShifts.Add(shift);

        // Ortalı / sağa dayalı satırları yeniden hizala
        float align = 0f;
        switch (text.alignment)
        {
            case TextAnchor.UpperCenter: case TextAnchor.MiddleCenter: case TextAnchor.LowerCenter: align = 0.5f; break;
            case TextAnchor.UpperRight: case TextAnchor.MiddleRight: case TextAnchor.LowerRight: align = 1f; break;
        }
        if (align > 0f)
        {
            for (int l = 0; l < lineStarts.Count; l++)
            {
                int end = l + 1 < lineStarts.Count ? lineStarts[l + 1] : quads;
                float dx = -lineShifts[l] * align;
                for (int qq = lineStarts[l]; qq < end; qq++)
                    for (int k = 0; k < 6; k++)
                    {
                        var v = verts[qq * 6 + k];
                        v.position.x += dx;
                        verts[qq * 6 + k] = v;
                    }
            }
        }

        // Harf sayısından fazla köşe (Outline/Shadow sonradan eklenir) yoksa olduğu gibi kalır
        vh.Clear();
        vh.AddUIVertexTriangleStream(verts);
    }

    static bool IsTag(string t)
    {
        if (t.StartsWith("/")) t = t.Substring(1);
        int eq = t.IndexOf('=');
        if (eq >= 0) t = t.Substring(0, eq);
        return t == "b" || t == "i" || t == "color" || t == "size" || t == "material" || t == "quad";
    }
}
