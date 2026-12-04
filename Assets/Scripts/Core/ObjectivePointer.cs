using UnityEngine;
using UnityEngine.UI;

// Hedef ekran dışındayken ekran kenarında ona doğru dönen, nabız gibi atan bir ok gösterir.
// Kalede: Dead Eye yenildikten sonra ormana giden çıkışı gösterir.
public class ObjectivePointer : MonoBehaviour
{
    public Transform target;
    public string label = "Orman";
    public bool onlyAfterBoss = true;
    public bool hideDuringWaves = true;

    RectTransform pointer;
    Image img;
    Text text;
    Camera cam;
    WaveSpawner spawner;

    void Start()
    {
        cam = Camera.main;
        spawner = FindFirstObjectByType<WaveSpawner>();
        if (target == null) { var go = GameObject.Find("ExitToForest"); if (go != null) target = go.transform; }

        var canvas = UIBuild.GetCanvas();
        var tex = new Texture2D(9, 9, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        for (int y = 0; y < 9; y++)
            for (int x = 0; x < 9; x++)
            {
                bool on = x >= 1 && Mathf.Abs(y - 4) <= (x - 1) / 2f + 0.01f;
                bool edge = on && (x == 8 || Mathf.Abs(y - 4) >= (x - 1) / 2f - 0.6f);
                tex.SetPixel(x, y, on ? (edge ? new Color(0.06f, 0.2f, 0.08f) : new Color(0.55f, 0.95f, 0.45f)) : new Color(0, 0, 0, 0));
            }
        tex.Apply();
        img = UIBuild.Image("ObjectivePointer", canvas.transform, Color.white);
        img.sprite = Sprite.Create(tex, new Rect(0, 0, 9, 9), new Vector2(0.5f, 0.5f), 100f);
        pointer = img.rectTransform;
        pointer.anchorMin = pointer.anchorMax = new Vector2(0.5f, 0.5f);
        pointer.sizeDelta = new Vector2(54f, 54f);

        text = UIBuild.Text("Label", canvas.transform, null, 16, FontStyle.Normal, new Color(0.75f, 1f, 0.7f), TextAnchor.MiddleCenter);
        text.text = label;
        text.gameObject.AddComponent<Outline>().effectColor = Color.black;
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        text.rectTransform.sizeDelta = new Vector2(200f, 30f);
    }

    void Update()
    {
        bool show = target != null && cam != null
            && (!onlyAfterBoss || GameState.BossDefeated)
            && GameState.ClosedDens.Count < BearDen.TotalDens
            && !(hideDuringWaves && spawner != null && spawner.WaveActive);

        Vector3 vp = show ? cam.WorldToViewportPoint(target.position) : Vector3.zero;
        if (show) show = !(vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.05f && vp.y < 0.95f);
        img.enabled = text.enabled = show;
        if (!show) return;

        Vector2 dir = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
        float k = 1f / Mathf.Max(Mathf.Abs(dir.x) / 0.45f, Mathf.Abs(dir.y) / 0.40f);
        var canvasRt = (RectTransform)pointer.parent;
        Vector2 pos = new Vector2(dir.x * k * canvasRt.rect.width, dir.y * k * canvasRt.rect.height);
        pointer.anchoredPosition = pos;
        pointer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        float pulse = 1f + 0.12f * Mathf.Sin(Time.time * 6f);
        pointer.localScale = new Vector3(pulse, pulse, 1f);
        text.rectTransform.anchoredPosition = pos - dir.normalized * 56f;
    }
}
