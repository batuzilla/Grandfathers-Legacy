using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Kale çevresindeki toplanabilir kaynak: ağaç (odun), kaya (taş), çalı (çalı çırpı), çakıl.
// Elle toplanır ([E] basılı tut). Balta / kazma varsa iki kat hızlı. Toplanınca bir süre sonra yeniden çıkar.
public class ResourceNode : MonoBehaviour
{
    public static readonly List<ResourceNode> All = new List<ResourceNode>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetAll() { All.Clear(); }

    public string item = "wood";
    public int amount = 2;
    public float time = 2.2f;          // elle toplama süresi (sn)
    public string tool = "axe";        // varsa süre yarıya iner
    public float respawn = 90f;
    public Sprite depletedSprite;      // ör. kütük
    public bool small;                 // dal, taş gibi yerden alınanlar: hafifçe zıplar ve parlar

    bool highlight;
    float sparkleAt;
    public void SetHighlight(bool on) { highlight = on; }

    public bool Ready => readyAt <= Time.time;

    SpriteRenderer sr;
    Collider2D col;
    Sprite fullSprite;
    float readyAt;
    Vector3 basePos;
    float shake;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        if (sr != null) fullSprite = sr.sprite;
        basePos = transform.position;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public float TimeFor()
    {
        return !string.IsNullOrEmpty(tool) && InventoryController.Holding(tool) ? time * 0.5f * Consumables.ToolTimeMul(tool) : time;
    }

    public void Shake() { shake = 0.15f; }

    public void Harvest()
    {
        readyAt = Time.time + respawn;
        GameFx.Smoke(transform.position, 0.7f);
        if (sr != null)
        {
            if (depletedSprite != null) sr.sprite = depletedSprite;
            else sr.enabled = false;
        }
        if (col != null && depletedSprite == null) col.enabled = false;
    }

    void Update()
    {
        if (shake > 0f)
        {
            shake -= Time.deltaTime;
            transform.position = basePos + (Vector3)(Random.insideUnitCircle * 0.04f);
            if (shake <= 0f) transform.position = basePos;
        }
        else if (small && Ready)
        {
            // Yerden alınabilir olduğu belli olsun: hafif zıplama + ara ara parıltı
            transform.position = basePos + Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * 2.2f + basePos.x)) * 0.08f);
            if (Time.time >= sparkleAt)
            {
                sparkleAt = Time.time + Random.Range(2f, 4f);
                GameFx.HitSpark((Vector2)basePos + new Vector2(Random.Range(-0.2f, 0.2f), 0.25f), 0.22f);
            }
        }
        if (sr != null && Ready)
            sr.color = highlight ? Color.Lerp(Color.white, new Color(1f, 1f, 0.55f), 0.5f + 0.5f * Mathf.Sin(Time.time * 8f)) : Color.white;
        if (readyAt > 0f && Time.time >= readyAt)
        {
            readyAt = 0f;
            if (sr != null) { sr.sprite = fullSprite; sr.enabled = true; }
            if (col != null) col.enabled = true;
            GameFx.Smoke(transform.position, 0.5f);
        }
    }
}

// Sahnede bir tane: oyuncunun yakınındaki kaynağı bulur, [E] basılı tutunca toplar.
public class ResourceGatherer : MonoBehaviour
{
    public float reach = 1.6f;

    Transform player;
    Camera cam;
    Text prompt;
    RectTransform barBg;
    Image barFill;
    ResourceNode target;
    float progress;

    void Start()
    {
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;
        var canvas = UIBuild.GetCanvas();
        prompt = UIBuild.BodyText("GatherPrompt", canvas.transform, 22, Color.white, TextAnchor.MiddleCenter);
        prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
        prompt.gameObject.AddComponent<Outline>().effectColor = Color.black;
        prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = Vector2.zero;
        prompt.rectTransform.sizeDelta = new Vector2(400f, 36f);
        var bg = UIBuild.Image("GatherBar", canvas.transform, new Color(0.08f, 0.06f, 0.08f, 0.9f));
        barBg = bg.rectTransform;
        barBg.anchorMin = barBg.anchorMax = Vector2.zero;
        barBg.sizeDelta = new Vector2(96f, 14f);
        barFill = UIBuild.Image("Fill", bg.transform, new Color(1f, 0.8f, 0.35f));
        var frt = barFill.rectTransform;
        frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(0f, 1f); frt.pivot = new Vector2(0f, 0.5f);
        frt.offsetMin = new Vector2(3f, 3f); frt.offsetMax = new Vector2(3f, -3f);
        Show(false, false);
    }

    void Update()
    {
        if (player == null) return;
        if (Time.timeScale == 0f || UIBlock.Active || DialogueUI.Showing) { Show(false, false); progress = 0f; return; }

        ResourceNode best = null;
        float bd = reach;
        foreach (var n in ResourceNode.All)
        {
            if (n == null || !n.Ready) continue;
            float d = Vector2.Distance(player.position, n.transform.position);
            if (d < bd) { bd = d; best = n; }
        }
        if (best != target)
        {
            if (target != null) target.SetHighlight(false);
            target = best; progress = 0f;
            if (target != null) target.SetHighlight(true);
        }
        if (target == null) { Show(false, false); return; }

        float need = target.TimeFor();
        if (Input.GetKey(Keybinds.Interact))
        {
            progress += Time.deltaTime;
            if (Mathf.Repeat(progress, 0.3f) < Time.deltaTime) target.Shake();
            if (progress >= need)
            {
                Bag.Add(target.item, target.amount);
                FloatingText.Spawn((Vector2)target.transform.position + Vector2.up * 0.6f, "+" + target.amount + " " + ItemDB.Name(target.item), new Color(1f, 0.9f, 0.6f), 60);
                target.SetHighlight(false);
                target.Harvest();
                target = null;
                progress = 0f;
                Show(false, false);
                return;
            }
        }
        else progress = 0f;

        Vector2 sp = cam.WorldToScreenPoint((Vector2)target.transform.position + Vector2.up * 1.1f);
        var canvas = prompt.canvas;
        float scale = canvas != null ? canvas.scaleFactor : 1f;
        prompt.rectTransform.anchoredPosition = sp / scale + new Vector2(0f, 18f);
        barBg.anchoredPosition = sp / scale;
        bool hasTool = !string.IsNullOrEmpty(target.tool) && Bag.Count(target.tool) > 0;
        prompt.text = "[E] basılı tut: " + ItemDB.Name(target.item) + (hasTool ? "" : (string.IsNullOrEmpty(target.tool) ? "" : "  <size=16>(" + ItemDB.Name(target.tool) + " ile 2x hızlı)</size>"));
        prompt.supportRichText = true;
        barFill.rectTransform.offsetMax = new Vector2(3f + 90f * Mathf.Clamp01(progress / need), -3f);
        barFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        Show(true, progress > 0f);
    }

    void Show(bool p, bool bar)
    {
        if (prompt != null) prompt.enabled = p;
        if (barBg != null) barBg.gameObject.SetActive(bar);
    }
}

// Kale (inşa modu): ilk girişte biraz başlangıç malzemesi verir.
public class CastleBuildMode : MonoBehaviour
{
    public int starterWood = 6, starterStone = 3;

    void Start()
    {
        if (GameState.StarterKitGiven) return;
        GameState.StarterKitGiven = true;
        Bag.Add("wood", starterWood);
        Bag.Add("stone", starterStone);
    }
}
