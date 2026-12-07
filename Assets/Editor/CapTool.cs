#if UNITY_EDITOR
using UnityEngine;
// Test yardımcısı (sadece editör): oyun ekranını dosyaya alır, base64 JPG döndürür.
public static class CapTool
{
    public const string Path = "Temp/shot.png";
    public static void Request() { if (System.IO.File.Exists(Path)) System.IO.File.Delete(Path); ScreenCapture.CaptureScreenshot(Path); }
    public static string Read(int maxW)
    {
        if (!System.IO.File.Exists(Path)) return "none";
        var t = new Texture2D(2, 2); t.LoadImage(System.IO.File.ReadAllBytes(Path));
        int w = Mathf.Min(maxW, t.width), h = t.height * w / t.width;
        var rt = RenderTexture.GetTemporary(w, h); Graphics.Blit(t, rt);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var o = new Texture2D(w, h, TextureFormat.RGB24, false); o.ReadPixels(new Rect(0, 0, w, h), 0, 0); o.Apply();
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        return "shot " + t.width + "x" + t.height + "|" + System.Convert.ToBase64String(o.EncodeToJPG(85)) + new string('#', 70000);
    }
}
#endif
