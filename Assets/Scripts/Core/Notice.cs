using UnityEngine;
using UnityEngine.UI;

// Ekranın üst ortasında birkaç saniye görünüp kaybolan bildirim ("Sen yokken 2 dalga geldi..." gibi).
public class Notice : MonoBehaviour
{
    static Notice inst;

    Text text;
    CanvasGroup group;
    float hideAt;

    public static void Show(string message, float seconds = 3f)
    {
        if (string.IsNullOrEmpty(message)) return;
        if (inst == null) Create();
        inst.text.text = message;
        inst.hideAt = Time.unscaledTime + seconds;
        inst.group.alpha = 1f;
        inst.gameObject.SetActive(true);
    }

    static void Create()
    {
        var canvas = UIBuild.GetCanvas();
        var bg = UIBuild.Panel("Notice", canvas.transform, "nine_path_bg");
        var rt = bg.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -110f);
        rt.sizeDelta = new Vector2(1000f, 90f);

        inst = bg.gameObject.AddComponent<Notice>();
        inst.group = bg.gameObject.AddComponent<CanvasGroup>();
        inst.group.blocksRaycasts = false;
        inst.text = UIBuild.Text("Text", bg.transform, null, 28, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        UIBuild.Stretch(inst.text.rectTransform, new Vector2(16f, 6f), new Vector2(-16f, -6f));
    }

    void Update()
    {
        float left = hideAt - Time.unscaledTime;
        if (left <= 0f) { gameObject.SetActive(false); return; }
        group.alpha = Mathf.Clamp01(left / 0.5f);
    }

    void OnDestroy()
    {
        if (inst == this) inst = null;
    }
}
