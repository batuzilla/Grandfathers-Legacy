using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Sahneler arası geçiş: ekranı karartır, durumu kaydeder, yeni sahneyi yükler, ekranı açar.
public class SceneTravel : MonoBehaviour
{
    static SceneTravel inst;
    public static bool Busy { get; private set; }

    Image fade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { inst = null; Busy = false; }

    static SceneTravel Instance
    {
        get
        {
            if (inst != null) return inst;
            var go = new GameObject("SceneTravel");
            DontDestroyOnLoad(go);
            inst = go.AddComponent<SceneTravel>();
            inst.Build();
            return inst;
        }
    }

    void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var img = new GameObject("Fade").AddComponent<Image>();
        img.transform.SetParent(transform, false);
        img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        fade = img;
    }

    // sceneName: gidilecek sahne, spawnId: o sahnede oyuncunun doğacağı SpawnPoint
    public static void Go(string sceneName, string spawnId, string message = "")
    {
        if (Busy) return;
        Instance.StartCoroutine(Instance.Run(sceneName, spawnId, message));
    }

    IEnumerator Run(string sceneName, string spawnId, string message)
    {
        Busy = true;
        yield return Fade(0f, 1f, 0.45f);

        // Ayrılınan sahnenin durumunu kaydet
        GameState.SavePlayer();
        var castle = FindFirstObjectByType<CastleState>();
        if (castle != null) castle.Save();

        GameState.SpawnId = spawnId;
        GameState.PendingMessage = message;
        Time.timeScale = 1f;
        var op = SceneManager.LoadSceneAsync(sceneName);
        while (!op.isDone) yield return null;
        yield return null;

        yield return Fade(1f, 0f, 0.45f);
        Busy = false;
        SaveSystem.Save();   // sahne geçişinde otomatik kayıt
    }

    IEnumerator Fade(float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / time));
            yield return null;
        }
        fade.color = new Color(0f, 0f, 0f, to);
    }
}
