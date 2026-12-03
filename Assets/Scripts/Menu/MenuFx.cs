using UnityEngine;
using UnityEngine.UI;

// Ana menü süsleri: siyahtan açılış, başlığın hafif süzülmesi, alttaki dönen ipuçları.
public class MenuFx : MonoBehaviour
{
    public RectTransform title;
    public Image fade;
    public Text tip;
    public CanvasGroup panel;
    public string[] tips;
    public float tipSeconds = 5f;

    Vector2 titleBase;
    Vector2 panelBase;
    int tipIndex;
    float tipTimer;

    void Start()
    {
        if (title != null) titleBase = title.anchoredPosition;
        if (panel != null) panelBase = ((RectTransform)panel.transform).anchoredPosition;
        if (tips != null && tips.Length > 0 && tip != null)
        {
            tipIndex = Random.Range(0, tips.Length);
            tip.text = tips[tipIndex];
        }
    }

    void Update()
    {
        float t = Time.unscaledTime;

        if (fade != null)
        {
            var c = fade.color;
            c.a = Mathf.MoveTowards(c.a, 0f, Time.unscaledDeltaTime * 0.8f);
            fade.color = c;
            fade.raycastTarget = c.a > 0.5f;
        }

        if (title != null)
        {
            title.anchoredPosition = titleBase + new Vector2(0f, Mathf.Round(Mathf.Sin(t * 1.4f) * 3f) * 2f);
        }

        // Panel aşağıdan kayarak ve belirerek gelir
        if (panel != null)
        {
            float k = Mathf.Clamp01((t - 0.6f) / 0.6f);
            float e = 1f - (1f - k) * (1f - k);
            panel.alpha = e;
            ((RectTransform)panel.transform).anchoredPosition = panelBase + new Vector2(0f, (1f - e) * -60f);
        }

        if (tip != null && tips != null && tips.Length > 1)
        {
            tipTimer += Time.unscaledDeltaTime;
            float a = 1f;
            if (tipTimer > tipSeconds - 0.4f) a = Mathf.Clamp01((tipSeconds - tipTimer) / 0.4f);
            else if (tipTimer < 0.4f) a = tipTimer / 0.4f;
            var c = tip.color; c.a = a * 0.9f; tip.color = c;
            if (tipTimer >= tipSeconds)
            {
                tipTimer = 0f;
                tipIndex = (tipIndex + 1) % tips.Length;
                tip.text = tips[tipIndex];
            }
        }
    }
}
