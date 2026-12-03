using UnityEngine;
using UnityEngine.UI;

// Açık dünya göstergesi: üstte "Ayı yuvaları 1/3", ekran kenarında en yakın açık yuvayı gösteren ok.
public class DenHUD : MonoBehaviour
{
    public Font font;

    Text label;
    RectTransform pointer;
    Image pointerImg;
    Camera cam;
    Transform player;

    void Start()
    {
        cam = Camera.main;
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;

        var canvas = UIBuild.GetCanvas();
        var bg = UIBuild.Panel("DenCounter", canvas.transform, "nine_path_panel");
        var rt = bg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(480f, 64f);
        rt.anchoredPosition = new Vector2(0f, -16f);
        label = UIBuild.Text("Label", bg.transform, font, 24, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
        label.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -2f);
        UIBuild.Stretch(label.rectTransform, Vector2.zero, Vector2.zero);

        // Kenar oku: basit üçgen (kod ile çizilir)
        var tex = new Texture2D(9, 9, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
            {
                bool on = x >= 1 && Mathf.Abs(y - 4) <= (x - 1) / 2f + 0.01f && x <= 8;
                bool edge = on && (x == 8 || Mathf.Abs(y - 4) >= (x - 1) / 2f - 0.6f);
                tex.SetPixel(x, y, on ? (edge ? new Color(0.25f, 0.08f, 0.05f) : new Color(1f, 0.82f, 0.35f)) : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        pointerImg = UIBuild.Image("DenPointer", canvas.transform, Color.white);
        pointerImg.sprite = Sprite.Create(tex, new Rect(0, 0, 9, 9), new Vector2(0.5f, 0.5f), 100f);
        pointer = pointerImg.rectTransform;
        pointer.anchorMin = pointer.anchorMax = new Vector2(0.5f, 0.5f);
        pointer.sizeDelta = new Vector2(54f, 54f);
    }

    void Update()
    {
        int closed = BearDen.ClosedCount;
        label.text = closed >= BearDen.TotalDens
            ? "Tüm yuvalar kapandı!"
            : "Ayı yuvaları: " + closed + " / " + BearDen.TotalDens;

        // En yakın açık yuva ekran dışındaysa kenarda ok göster
        BearDen target = null;
        float best = float.MaxValue;
        if (player != null)
            foreach (var d in BearDen.All)
            {
                if (d == null || d.Closed) continue;
                float dist = Vector2.Distance(player.position, d.transform.position);
                if (dist < best) { best = dist; target = d; }
            }

        if (target == null || cam == null) { pointerImg.enabled = false; return; }
        Vector3 vp = cam.WorldToViewportPoint(target.transform.position);
        bool onScreen = vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.05f && vp.y < 0.95f;
        pointerImg.enabled = !onScreen;
        if (onScreen) return;

        Vector2 dir = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
        // ekran kenarına (yatayda %45, dikeyde %40) yapışacak kadar uzat
        float k = 1f / Mathf.Max(Mathf.Abs(dir.x) / 0.45f, Mathf.Abs(dir.y) / 0.40f);
        Vector2 edgePos = dir * k;
        var canvasRt = (RectTransform)pointer.parent;
        pointer.anchoredPosition = new Vector2(edgePos.x * canvasRt.rect.width, edgePos.y * canvasRt.rect.height);
        pointer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 6f);
        pointer.localScale = new Vector3(pulse, pulse, 1f);
    }
}
