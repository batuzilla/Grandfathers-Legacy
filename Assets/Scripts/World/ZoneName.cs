using UnityEngine;
using UnityEngine.UI;

// Oyuncu bir bölgeye girince ekranın üstünde bölgenin adı belirip kaybolur ("Kristal Vadisi").
public class ZoneName : MonoBehaviour
{
    public string zoneName = "Bölge";
    public float radius = 10f;

    static Text label;
    static float showUntil;
    static ZoneName current;

    Transform player;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { label = null; current = null; showUntil = 0f; }

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        if (label == null)
        {
            var canvas = UIBuild.GetCanvas();
            label = UIBuild.Text("ZoneLabel", canvas.transform, null, 48, FontStyle.Normal, new Color(0.9f, 0.96f, 1f), TextAnchor.MiddleCenter);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var o = label.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0.08f, 0.12f, 0.2f, 1f);
            o.effectDistance = new Vector2(3f, -3f);
            var rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -140f);
            rt.sizeDelta = new Vector2(1200f, 70f);
            label.color = new Color(1f, 1f, 1f, 0f);
        }
    }

    void Update()
    {
        if (player == null || label == null) return;
        bool inside = Vector2.Distance(player.position, transform.position) < radius;
        if (inside && current != this)
        {
            current = this;
            label.text = zoneName;
            showUntil = Time.time + 3f;
        }
        else if (!inside && current == this) current = null;

        if (current == this || (current == null && Time.time < showUntil + 1f))
        {
            float a = Mathf.Clamp01((showUntil - Time.time) / 0.8f);
            if (Time.time < showUntil - 2.4f) a = Mathf.Clamp01((Time.time - (showUntil - 3f)) / 0.6f);
            var c = label.color; c.a = a; label.color = c;
        }
    }
}
