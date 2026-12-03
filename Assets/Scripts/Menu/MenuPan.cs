using UnityEngine;

// Ana menü arka planını yavaşça gezdirir (hafif yakınlaşma + sağa-sola kayma).
public class MenuPan : MonoBehaviour
{
    public float zoom = 1.12f;
    public float range = 60f;
    public float speed = 0.05f;

    RectTransform rt;

    void Awake()
    {
        rt = (RectTransform)transform;
        rt.localScale = Vector3.one * zoom;
    }

    void Update()
    {
        float t = Time.unscaledTime * speed;
        rt.anchoredPosition = new Vector2(Mathf.Sin(t) * range, Mathf.Sin(t * 0.7f + 1f) * range * 0.4f);
        rt.localScale = Vector3.one * (zoom + 0.03f * Mathf.Sin(t * 0.5f));
    }
}
