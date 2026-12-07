using UnityEngine;
using UnityEngine.UI;

public class HouseUI : MonoBehaviour
{
    public Health house;
    public Font font;
    public string label = "EV";
    public Vector2 size = new Vector2(460f, 52f);

    RectTransform fill;
    Text valueText;

    void Start()
    {
        if (house == null)
        {
            var go = GameObject.Find("CastleTarget");
            if (go != null) house = go.GetComponent<Health>();
        }
        if (house == null)
        {
            Debug.LogError("HouseUI: ev (CastleTarget) Health bulunamadi.");
            return;
        }

        Build();
        house.OnChanged += Refresh;
        Refresh(house.Current, house.maxHealth);
    }

    void OnDestroy()
    {
        if (house != null) house.OnChanged -= Refresh;
    }

    void Build()
    {
        var canvas = UIBuild.GetCanvas();

        var bg = UIBuild.Panel("HouseBar", canvas.transform, "nine_path_bg_2");

        var rt = bg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -16f);
        rt.sizeDelta = size;

        var f = UIBuild.Image("Fill", bg.transform, Color.green);
        fill = f.rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = new Vector2(12f, 12f);
        fill.offsetMax = new Vector2(-12f, -12f);

        valueText = UIBuild.BodyText("Value", bg.transform, 22, Color.white, TextAnchor.MiddleCenter);
        valueText.gameObject.AddComponent<Outline>().effectColor = Color.black;
        UIBuild.Stretch(valueText.rectTransform, Vector2.zero, Vector2.zero);
        valueText.gameObject.AddComponent<Shadow>();
    }

    void Refresh(float current, float max)
    {
        float ratio = Mathf.Clamp01(current / max);
        fill.anchorMax = new Vector2(ratio, 1f);
        fill.GetComponent<Image>().color = Color.Lerp(Color.red, Color.green, ratio);
        valueText.text = label + "  " + Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(max);
    }
}
