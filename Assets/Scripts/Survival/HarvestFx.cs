using UnityEngine;

// Elde sallanan alet (balta / kazma). Harvester her vuruşta Swing() çağırır.
public class ToolSwing : MonoBehaviour
{
    public float period = 0.3f;

    SpriteRenderer body;
    SpriteRenderer tool;
    Transform pivot;
    GameObject weaponPivot;
    bool weaponWasActive;
    float t;
    bool active;
    float side = 1f;
    string current;

    void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        var go = new GameObject("ToolPivot");
        go.transform.SetParent(transform, false);
        pivot = go.transform;
        var tg = new GameObject("Tool");
        tg.transform.SetParent(pivot, false);
        tool = tg.AddComponent<SpriteRenderer>();
        tool.enabled = false;
    }

    // Alet seçimi: sapın ucu dönme noktası olacak şekilde sprite kur
    void SetTool(string id)
    {
        if (current == id) return;
        current = id;
        var icon = ItemDB.Icon(id);
        if (icon == null) { tool.sprite = null; return; }
        var r = icon.rect;
        tool.sprite = Sprite.Create(icon.texture, r, new Vector2(0.2f, 0.2f), 16f);
    }

    public void Begin(string toolId, float dirX)
    {
        SetTool(toolId);
        side = dirX < 0f ? -1f : 1f;
        if (!active)
        {
            active = true;
            t = 0f;
            var inv = InventoryController.Instance;
            weaponPivot = inv != null ? inv.weaponPivot : null;
            weaponWasActive = weaponPivot != null && weaponPivot.activeSelf;
            if (weaponWasActive) weaponPivot.SetActive(false);
        }
        tool.enabled = tool.sprite != null;
    }

    public void End()
    {
        if (!active) return;
        active = false;
        tool.enabled = false;
        if (weaponWasActive && weaponPivot != null) weaponPivot.SetActive(true);
    }

    // 0..1 arası sallanma evresi: kaldır (yavaş) -> indir (hızlı)
    void LateUpdate()
    {
        if (!active) return;
        t += Time.deltaTime;
        float k = Mathf.Repeat(t, period) / period;
        float a = k < 0.65f ? Mathf.Lerp(-40f, 75f, Mathf.SmoothStep(0f, 1f, k / 0.65f))
                            : Mathf.Lerp(75f, -55f, (k - 0.65f) / 0.35f);
        pivot.localPosition = new Vector3(0.18f * side, -0.12f, 0f);
        pivot.localScale = new Vector3(side, 1f, 1f);
        // sağa bakarken alet saat yönünde iner; aynalanmış pivot sol tarafı halleder
        pivot.localRotation = Quaternion.Euler(0f, 0f, side > 0 ? -a + 20f : a - 20f);
        tool.sortingOrder = body.sortingOrder + 1;
        if (body != null) body.flipX = side < 0f;
    }

    public bool Active { get { return active; } }
}

// Devrilen ağaç: gövde dibinden dönerek yere yatar, sonra duman içinde kaybolur
public class FallingTree : MonoBehaviour
{
    public float dir = 1f;
    float t;
    SpriteRenderer sr;
    bool landed;

    void Start() { sr = GetComponent<SpriteRenderer>(); }

    void Update()
    {
        t += Time.deltaTime;
        float fall = 0.6f;
        if (t < fall)
        {
            float k = t / fall;
            transform.rotation = Quaternion.Euler(0f, 0f, -dir * 88f * k * k);
        }
        else if (!landed)
        {
            landed = true;
            transform.rotation = Quaternion.Euler(0f, 0f, -dir * 88f);
            Vector2 tip = (Vector2)transform.position + new Vector2(dir * 1.1f, 0.1f);
            GameFx.Smoke(tip, 1f);
            GameFx.Smoke((Vector2)transform.position + new Vector2(dir * 0.5f, 0f), 0.7f);
            GameFx.Shake(0.15f);
        }
        else
        {
            float k = (t - fall) / 0.45f;
            if (sr != null) sr.color = new Color(1f, 1f, 1f, 1f - k);
            if (k >= 1f) Destroy(gameObject);
        }
    }
}

// Ufalanan kayadan ya da devrilen ağaçtan saçılan küçük parçalar
public class Debris : MonoBehaviour
{
    public Vector2 velocity;
    public float spin;
    float z, vz, life = 0.8f, t;
    SpriteRenderer sr;
    Vector3 basePos;

    public static void Burst(Sprite sprite, Vector2 at, int count, float speed, Color tint)
    {
        if (sprite == null) return;
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Debris");
            go.transform.position = at;
            go.transform.localScale = Vector3.one * Random.Range(0.35f, 0.6f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingOrder = 30;
            var d = go.AddComponent<Debris>();
            float ang = Random.Range(0f, Mathf.PI * 2f);
            d.velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.5f) * Random.Range(0.6f, 1.2f) * speed;
            d.vz = Random.Range(2.5f, 4f);
            d.spin = Random.Range(-540f, 540f);
        }
    }

    void Start() { sr = GetComponent<SpriteRenderer>(); basePos = transform.position; }

    void Update()
    {
        t += Time.deltaTime;
        basePos += (Vector3)(velocity * Time.deltaTime);
        vz -= 12f * Time.deltaTime;
        z = Mathf.Max(0f, z + vz * Time.deltaTime);
        if (z == 0f) { velocity *= 0.85f; vz = 0f; }
        transform.position = basePos + new Vector3(0f, z * 0.25f, 0f);
        transform.Rotate(0f, 0f, spin * Time.deltaTime);
        if (t > life * 0.6f && sr != null) sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - (t - life * 0.6f) / (life * 0.4f));
        if (t >= life) Destroy(gameObject);
    }
}
