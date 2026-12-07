using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class DialogueUI : MonoBehaviour
{
    public Font font;
    public float charsPerSecond = 45f;
    public Vector2 panelSize = new Vector2(1000f, 196f);

    GameObject panel;
    Image faceImage;
    Text nameText;
    Text bodyText;
    Text hintText;

    void Awake()
    {
        Build();
        panel.SetActive(false);
    }

    void Build()
    {
        var canvas = UIBuild.GetCanvas();

        var panelImg = UIBuild.Panel("DialoguePanel", canvas.transform, "DialogBox");
        panel = panelImg.gameObject;

        var prt = panelImg.rectTransform;
        prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0.5f, 0f);
        prt.anchoredPosition = new Vector2(0f, 24f);
        prt.sizeDelta = panelSize;

        var frame = UIBuild.Panel("FaceFrame", panel.transform, "FacesetBox");
        var frt = frame.rectTransform;
        frt.anchorMin = frt.anchorMax = new Vector2(0f, 0.5f);
        frt.pivot = new Vector2(0f, 0.5f);
        frt.anchoredPosition = new Vector2(22f, 0f);
        frt.sizeDelta = new Vector2(144f, 144f);

        faceImage = UIBuild.Image("Face", frame.transform, Color.white);
        faceImage.preserveAspect = true;
        UIBuild.Stretch(faceImage.rectTransform, new Vector2(16f, 16f), new Vector2(-16f, -16f));

        nameText = UIBuild.Text("Name", panel.transform, font, 32, FontStyle.Bold, new Color(0.75f, 0.32f, 0.12f), TextAnchor.UpperLeft);
        var nrt = nameText.rectTransform;
        nrt.anchorMin = new Vector2(0f, 1f);
        nrt.anchorMax = new Vector2(1f, 1f);
        nrt.offsetMin = new Vector2(190f, -60f);
        nrt.offsetMax = new Vector2(-28f, -22f);

        bodyText = UIBuild.BodyText("Body", panel.transform, 30, new Color(0.2f, 0.11f, 0.07f), TextAnchor.UpperLeft);
        UIBuild.Stretch(bodyText.rectTransform, new Vector2(190f, 30f), new Vector2(-40f, -62f));

        hintText = UIBuild.BodyText("Hint", panel.transform, 20, new Color(0.5f, 0.32f, 0.22f), TextAnchor.LowerRight);
        var hrt = hintText.rectTransform;
        hrt.anchorMin = hrt.anchorMax = new Vector2(1f, 0f);
        hrt.pivot = new Vector2(1f, 0f);
        hrt.anchoredPosition = new Vector2(-30f, 16f);
        hrt.sizeDelta = new Vector2(300f, 28f);
    }

    public static bool Showing;   // HUD'lar diyalog açıkken gizlensin

    void OnDestroy() { Showing = false; }

    // Oyuncunun repliklerinde konuşmacı adı "Ben" yazılır: burada seçilen sınıfın adı ve yüzü konur.
    public const string PlayerSpeaker = "Ben";

    public static void ResolvePlayer(ref string speaker, ref Sprite face)
    {
        if (speaker != PlayerSpeaker) return;
        var c = PlayerClass.Current;
        if (c == null) return;
        if (!string.IsNullOrEmpty(c.heroName)) speaker = c.heroName;
        if (c.face != null) face = c.face;
    }

    public IEnumerator ShowLine(string speaker, Sprite face, string text)
    {
        ResolvePlayer(ref speaker, ref face);
        panel.SetActive(true);
        Showing = true;
        nameText.text = speaker;
        faceImage.enabled = face != null;
        if (face != null)
        {
            face.texture.filterMode = FilterMode.Point;
            faceImage.sprite = face;
        }
        bodyText.text = "";
        hintText.text = "";

        yield return null;

        float shown = 0f;
        while (shown < text.Length)
        {
            if (Advance()) break;
            shown += charsPerSecond * Time.deltaTime;
            bodyText.text = text.Substring(0, Mathf.Min(Mathf.FloorToInt(shown), text.Length));
            yield return null;
        }

        bodyText.text = text;
        hintText.text = "[Boşluk] devam";
        yield return null;
        while (!Advance()) yield return null;
    }

    public void Hide()
    {
        panel.SetActive(false);
        Showing = false;
    }

    public static bool TestAutoAdvance;

    static bool Advance()
    {
        // Oyun duraklatılmışken (pause/market) diyalog ilerlemesin.
        if (Time.timeScale == 0f) return false;
        if (TestAutoAdvance) return true;   // sadece otomatik test sırasında
        return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0);
    }
}
