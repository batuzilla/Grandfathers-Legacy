using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class MenuUI
{
    public static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    public static void ScaleCanvas(Canvas canvas)
    {
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) return;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
    }

    public static Button MakeButton(string label, Transform parent, Font font, Vector2 size, Vector2 pos, System.Action onClick)
    {
        // Ninja Adventure ahşap buton: normal / üstüne gelince / basınca ayrı sprite
        var img = UIBuild.Panel(label + "Button", parent, "button_normal");
        img.raycastTarget = true;
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;

        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.SpriteSwap;
        var st = new SpriteState();
        st.highlightedSprite = Resources.Load<Sprite>("UI/button_hover");
        st.selectedSprite = img.sprite;
        st.pressedSprite = Resources.Load<Sprite>("UI/button_pressed");
        st.disabledSprite = Resources.Load<Sprite>("UI/button_disabled");
        btn.spriteState = st;
        btn.onClick.AddListener(() => onClick());

        var txt = UIBuild.Text("Label", img.transform, font, 32, FontStyle.Normal, Color.white, TextAnchor.MiddleCenter);
        txt.text = label;
        var sh = txt.gameObject.AddComponent<Shadow>();
        sh.effectColor = new Color(0.25f, 0.1f, 0.05f, 1f);
        sh.effectDistance = new Vector2(3f, -3f);
        UIBuild.Stretch(txt.rectTransform, new Vector2(0f, 4f), Vector2.zero);
        return btn;
    }

    public static Slider MakeSlider(string label, Transform parent, Font font, float value, Vector2 pos, System.Action<float> onChange)
    {
        var root = UIBuild.Rect(label + "Row", parent);
        root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
        root.sizeDelta = new Vector2(640f, 44f);
        root.anchoredPosition = pos;

        var lbl = UIBuild.Text("Label", root, font, 28, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        var lrt = lbl.rectTransform;
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = new Vector2(0.36f, 1f);
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;

        var sliderRt = UIBuild.Rect("Slider", root);
        sliderRt.anchorMin = new Vector2(0.38f, 0f);
        sliderRt.anchorMax = new Vector2(1f, 1f);
        sliderRt.offsetMin = sliderRt.offsetMax = Vector2.zero;

        var bg = UIBuild.Panel("Background", sliderRt, "nine_path_bg_2");
        bg.rectTransform.anchorMin = new Vector2(0f, 0.15f);
        bg.rectTransform.anchorMax = new Vector2(1f, 0.85f);
        bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;

        var fillArea = UIBuild.Rect("Fill Area", sliderRt);
        fillArea.anchorMin = new Vector2(0f, 0.3f);
        fillArea.anchorMax = new Vector2(1f, 0.7f);
        fillArea.offsetMin = new Vector2(6f, 0f);
        fillArea.offsetMax = new Vector2(-14f, 0f);

        var fill = UIBuild.Panel("Fill", fillArea, "slider_progress");
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.sizeDelta = new Vector2(10f, 0f);

        var handleArea = UIBuild.Rect("Handle Slide Area", sliderRt);
        handleArea.anchorMin = Vector2.zero;
        handleArea.anchorMax = Vector2.one;
        handleArea.offsetMin = new Vector2(10f, 0f);
        handleArea.offsetMax = new Vector2(-10f, 0f);

        var handle = UIBuild.Image("Handle", handleArea, Color.white);
        handle.sprite = Resources.Load<Sprite>("UI/h_slidder_grabber");
        handle.preserveAspect = true;
        handle.raycastTarget = true;
        handle.rectTransform.anchorMin = new Vector2(0f, 0f);
        handle.rectTransform.anchorMax = new Vector2(0f, 1f);
        handle.rectTransform.sizeDelta = new Vector2(52f, 0f);

        var slider = sliderRt.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;

        System.Action<float> refresh = v => lbl.text = label + "  " + Mathf.RoundToInt(v * 100f) + "%";
        slider.SetValueWithoutNotify(value);
        refresh(value);
        slider.onValueChanged.AddListener(v => { refresh(v); onChange(v); });
        return slider;
    }
}
