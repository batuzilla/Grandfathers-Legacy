using UnityEngine;

// Düşmanın üstünden yükselip kaybolan hasar sayısı ("25" gibi).
// TextMesh kullanır (TextMeshPro paketi kurulu olmadığı için), arkasına siyah gölge kopyası koyar.
public class FloatingText : MonoBehaviour
{
    public float life = 0.7f;
    public float rise = 1.2f;

    TextMesh main;
    TextMesh shadow;
    Color color;
    float age;
    Vector3 velocity;

    static Font font;

    public static void Spawn(Vector2 pos, string text, Color color, int sortingOrder)
    {
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var go = new GameObject("DamageText");
        go.transform.position = pos + new Vector2(Random.Range(-0.2f, 0.2f), 0.5f);
        var ft = go.AddComponent<FloatingText>();
        ft.color = color;
        ft.shadow = Make(go.transform, text, new Vector3(0.04f, -0.04f, 0f), sortingOrder);
        ft.main = Make(go.transform, text, Vector3.zero, sortingOrder + 1);
        ft.velocity = new Vector3(Random.Range(-0.4f, 0.4f), ft.rise, 0f);
    }

    static TextMesh Make(Transform parent, string text, Vector3 offset, int order)
    {
        var go = new GameObject("t");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = offset;
        var tm = go.AddComponent<TextMesh>();
        tm.font = font;
        tm.text = text;
        tm.fontSize = 48;
        tm.characterSize = 0.08f;
        tm.fontStyle = FontStyle.Bold;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = font.material;
        mr.sortingOrder = order;
        return tm;
    }

    void Update()
    {
        age += Time.deltaTime;
        float k = age / life;
        if (k >= 1f) { Destroy(gameObject); return; }

        transform.position += velocity * Time.deltaTime;
        velocity.y = Mathf.Lerp(velocity.y, 0f, 4f * Time.deltaTime);

        // Başta büyüyüp sonra normale dönen "pop" etkisi
        float s = k < 0.15f ? Mathf.Lerp(0.6f, 1.25f, k / 0.15f) : Mathf.Lerp(1.25f, 1f, (k - 0.15f) / 0.3f);
        transform.localScale = Vector3.one * s;

        float a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
        main.color = new Color(color.r, color.g, color.b, a);
        shadow.color = new Color(0f, 0f, 0f, a * 0.8f);
    }
}
