using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// Açılış ekranı: siyah zeminde stüdyo adı harf harf belirir, ardından oyunun adı, sonra ana menü.
// Herhangi bir tuş / tık ile atlanır.
public class SplashScreen : MonoBehaviour
{
    public string studio = "RUXBOLT GAMES";
    public string presents = "sunar";
    public string gameTitle = "GRANDFATHER LEGACY";
    public string nextScene = "MainMenu";
    public AudioClip tickSfx;   // harf yazılırken tık sesi
    public VideoClip studioVideo;   // Ruxbolt splash videosu (varsa yazılı stüdyo kısmının yerine oynar)

    Text studioText, presentsText, titleText;
    Image line, fade;
    bool skipping;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = false;
        Build();
        StartCoroutine(Run());
    }

    void Build()
    {
        var canvasGo = new GameObject("SplashCanvas", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var bg = UIBuild.Image("Bg", canvas.transform, new Color(0.03f, 0.03f, 0.05f, 1f));
        UIBuild.Stretch(bg.rectTransform, Vector2.zero, Vector2.zero);

        studioText = Label("Studio", canvas.transform, 96, new Color(1f, 0.85f, 0.4f), new Vector2(0f, 40f));
        line = UIBuild.Image("Line", canvas.transform, new Color(1f, 0.85f, 0.4f, 1f));
        line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        line.rectTransform.sizeDelta = new Vector2(0f, 6f);
        line.rectTransform.anchoredPosition = new Vector2(0f, -40f);
        presentsText = Label("Presents", canvas.transform, 32, new Color(0.85f, 0.85f, 0.9f), new Vector2(0f, -100f));
        titleText = Label("Title", canvas.transform, 112, new Color(1f, 0.85f, 0.4f), new Vector2(0f, 0f));
        var o = titleText.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0.2f, 0.08f, 0f, 1f);
        o.effectDistance = new Vector2(4f, -4f);

        fade = UIBuild.Image("Fade", canvas.transform, new Color(0f, 0f, 0f, 1f));
        UIBuild.Stretch(fade.rectTransform, Vector2.zero, Vector2.zero);

        presentsText.text = presents;
        titleText.text = gameTitle;
        SetAlpha(presentsText, 0f);
        SetAlpha(titleText, 0f);
        studioText.text = "";
    }

    Text Label(string name, Transform parent, int size, Color color, Vector2 pos)
    {
        var t = UIBuild.Text(name, parent, null, size, FontStyle.Normal, color, TextAnchor.MiddleCenter);
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1800f, size * 1.5f);
        rt.anchoredPosition = pos;
        return t;
    }

    static void SetAlpha(Graphic g, float a)
    {
        var c = g.color; c.a = a; g.color = c;
    }

    void Update()
    {
        if (!skipping && (Input.anyKeyDown || Input.GetMouseButtonDown(0)))
        {
            skipping = true;
            StopAllCoroutines();
            StartCoroutine(Leave(0.3f));
        }
    }

    IEnumerator Fade(Graphic g, float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(g, Mathf.Lerp(from, to, Mathf.Clamp01(t / time)));
            yield return null;
        }
        SetAlpha(g, to);
    }

    IEnumerator Run()
    {
        if (studioVideo != null)
        {
            yield return PlayVideo();
        }
        else
        {
            yield return TypedStudio();
        }

        // Oyunun adı belirir
        studioText.gameObject.SetActive(false);
        presentsText.gameObject.SetActive(false);
        line.gameObject.SetActive(false);
        SetAlpha(titleText, 1f);
        yield return Fade(fade, 1f, 0f, 0.6f);

        float t = 0f;
        Vector2 basePos = titleText.rectTransform.anchoredPosition;
        while (t < 1.8f)
        {
            t += Time.unscaledDeltaTime;
            titleText.rectTransform.anchoredPosition = basePos + new Vector2(0f, Mathf.Round(Mathf.Sin(t * 2f) * 3f) * 2f);
            yield return null;
        }

        yield return Leave(0.6f);
    }

    IEnumerator PlayVideo()
    {
        var cam = Camera.main;
        var vp = cam.gameObject.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.clip = studioVideo;
        vp.renderMode = VideoRenderMode.CameraNearPlane;
        vp.targetCamera = cam;
        vp.aspectRatio = VideoAspectRatio.FitInside;
        vp.isLooping = false;
        vp.audioOutputMode = VideoAudioOutputMode.Direct;
        vp.Prepare();
        while (!vp.isPrepared) yield return null;
        SetAlpha(fade, 0f);
        fade.transform.parent.GetComponent<Canvas>().enabled = false;   // video kameranın önünde görünsün
        vp.Play();
        while (vp.isPlaying || vp.frame < 1) yield return null;
        fade.transform.parent.GetComponent<Canvas>().enabled = true;
        SetAlpha(fade, 1f);
        vp.Stop();
        Destroy(vp);
    }

    IEnumerator TypedStudio()
    {
        yield return Fade(fade, 1f, 0f, 0.6f);

        // Stüdyo adı harf harf yazılır, altındaki çizgi uzar
        for (int i = 1; i <= studio.Length; i++)
        {
            studioText.text = studio.Substring(0, i);
            if (studio[i - 1] != ' ' && tickSfx != null) AudioManager.Play(tickSfx, 0.35f);
            float w = Mathf.Lerp(0f, 760f, (float)i / studio.Length);
            line.rectTransform.sizeDelta = new Vector2(w, 6f);
            yield return new WaitForSecondsRealtime(0.07f);
        }
        yield return Fade(presentsText, 0f, 1f, 0.5f);
        yield return new WaitForSecondsRealtime(1.4f);

        // Stüdyo kısmı kararır
        yield return Fade(fade, 0f, 1f, 0.5f);
    }

    IEnumerator Leave(float time)
    {
        fade.transform.parent.GetComponent<Canvas>().enabled = true;   // atlanınca kararma görünsün
        yield return Fade(fade, fade.color.a, 1f, time);
        Cursor.visible = true;
        SceneManager.LoadScene(nextScene);
    }
}
