using UnityEngine;
using UnityEngine.UI;

// Arayüzü kodla kurmak için yardımcılar. Tüm yazılar piksel fontla, paneller Ninja Adventure ahşap temasıyla çizilir.
public static class UIBuild
{
    // 1 sprite pikseli = 4 arayüz birimi (1920x1080 referansta net piksel görünüm)
    public const float PixelScale = 4f;

    static Font font;

    // Ninja Adventure piksel fontu (Assets/Resources/Fonts/PixelFont.ttf)
    public static Font DefaultFont
    {
        get
        {
            if (font == null)
            {
                font = Resources.Load<Font>("Fonts/PixelFont");
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                else
                {
                    SetPoint(font);
                    Font.textureRebuilt += SetPoint;
                }
            }
            return font;
        }
    }

    static void SetPoint(Font f)
    {
        if (f != null && f.material != null && f.material.mainTexture != null)
            f.material.mainTexture.filterMode = FilterMode.Point;
    }

    // Kendi ayrı canvas'ı olan sistemler (HUD, yetenek ağacı, konsol) ortak canvas sanılmasın
    static bool IsPrivate(Canvas c)
    {
        string n = c.name;
        // Sahneler arası yaşayan (DontDestroyOnLoad) canvas'lar ortak arayüz için kullanılmaz: üstüne kurulan pencereler sahne değişince kopyalanırdı
        if (c.gameObject.scene.name == "DontDestroyOnLoad") return true;
        return n == "SkillHudCanvas" || n == "SkillTreeCanvas" || n == "DevConsoleCanvas";
    }

    public static Canvas GetCanvas()
    {
        foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.renderMode != RenderMode.WorldSpace && c.name != "SceneTravel" && !IsPrivate(c)) return c;

        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        return canvas;
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static Image Image(string name, Transform parent, Color color)
    {
        var img = Rect(name, parent).gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // Temalı, dokuz parçalı (kenarları bozulmadan uzayan) panel. sprite: Resources/UI içindeki ad
    public static Image Panel(string name, Transform parent, string sprite = "nine_path_bg")
    {
        var img = Image(name, parent, Color.white);
        Skin(img, sprite);
        return img;
    }

    public static void Skin(Image img, string sprite)
    {
        var sp = Resources.Load<Sprite>("UI/" + sprite);
        if (sp == null) return;
        img.sprite = sp;
        img.type = UnityEngine.UI.Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f / PixelScale;
        img.color = Color.white;
    }

    // Uzun yazılar (diyalog, öğretici, açıklamalar) için okunaklı, pürüzsüz font.
    static Font readable;
    public static Font ReadableFont
    {
        get
        {
            if (readable == null) readable = Resources.Load<Font>("Fonts/ReadableFont");
            return readable != null ? readable : DefaultFont;
        }
    }

    public static Text BodyText(string name, Transform parent, int size, Color color, TextAnchor anchor)
    {
        var t = Rect(name, parent).gameObject.AddComponent<Text>();
        t.font = ReadableFont;
        t.fontSize = size;
        t.fontStyle = FontStyle.Normal;
        t.color = color;
        t.alignment = anchor;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 1.05f;
        return t;
    }

    public static Text Text(string name, Transform parent, Font font, int size, FontStyle style, Color color, TextAnchor anchor)
    {
        var t = Rect(name, parent).gameObject.AddComponent<Text>();
        bool legacy = font == null || font.name == "LegacyRuntime" || font.name == "Arial";
        t.font = legacy ? DefaultFont : font;
        // Piksel font 8'in katlarında net görünür
        t.fontSize = Mathf.Max(8, Mathf.RoundToInt(size / 8f) * 8);
        t.fontStyle = FontStyle.Normal;
        t.color = color;
        t.alignment = anchor;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.lineSpacing = 1.1f;
        t.gameObject.AddComponent<PixelTextSpacing>();   // dar boşlukları genişlet
        return t;
    }

    public static void Stretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }
}
