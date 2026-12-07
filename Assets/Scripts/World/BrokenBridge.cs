using UnityEngine;
using UnityEngine.UI;

// Kalenin kuzeyindeki nehrin üstündeki yıkık köprü. Malzemeyle tamir edilince ormana giden yol açılır.
// Tamir durumu GameState.BridgeRepaired ile sahneler arasında korunur.
public class BrokenBridge : MonoBehaviour
{
    public Cost[] cost = { new Cost("wood", 30), new Cost("stone", 20), new Cost("iron", 4) };
    public float reach = 2.4f;
    public Collider2D blocker;          // köprünün kopuk kısmını kapatan engel

    SpriteRenderer sr;
    Sprite broken, fixedSprite;
    Transform player;
    Camera cam;
    Text prompt;
    float holdTime;
    const float HoldNeed = 1.2f;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        broken = Resources.Load<Sprite>("Map/bridge_broken");
        fixedSprite = Resources.Load<Sprite>("Map/bridge");
        var p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) player = p.transform;
        cam = Camera.main;
        Apply();

        var canvas = UIBuild.GetCanvas();
        prompt = UIBuild.BodyText("BridgePrompt", canvas.transform, 22, Color.white, TextAnchor.MiddleCenter);
        prompt.horizontalOverflow = HorizontalWrapMode.Overflow;
        prompt.supportRichText = true;
        prompt.gameObject.AddComponent<Outline>().effectColor = Color.black;
        prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = Vector2.zero;
        prompt.rectTransform.sizeDelta = new Vector2(600f, 60f);
        prompt.enabled = false;
    }

    void Apply()
    {
        bool ok = GameState.BridgeRepaired;
        if (sr != null) sr.sprite = ok ? fixedSprite : broken;
        if (blocker != null) blocker.enabled = !ok;
    }

    void Update()
    {
        if (prompt == null) return;
        if (GameState.BridgeRepaired || player == null || Time.timeScale == 0f || UIBlock.Active || DialogueUI.Showing)
        {
            prompt.enabled = false; holdTime = 0f; return;
        }
        // köprünün güney ucuna yakın mı?
        Vector2 southEnd = (Vector2)transform.position + Vector2.down * 2.2f;
        if (Vector2.Distance(player.position, southEnd) > reach && Vector2.Distance(player.position, transform.position) > reach)
        {
            prompt.enabled = false; holdTime = 0f; return;
        }

        bool has = Bag.Has(cost);
        prompt.enabled = true;
        prompt.text = "Yıkık Köprü\n" + (has ? "[E] basılı tut: tamir et   " : "Tamir için: ") + ItemDB.CostText(cost, true);
        Vector2 sp = cam.WorldToScreenPoint(southEnd + Vector2.up * 1.2f);
        float scale = prompt.canvas != null ? prompt.canvas.scaleFactor : 1f;
        prompt.rectTransform.anchoredPosition = sp / scale;

        if (has && Input.GetKey(Keybinds.Interact))
        {
            holdTime += Time.deltaTime;
            if (holdTime >= HoldNeed) Repair();
        }
        else holdTime = 0f;
    }

    void Repair()
    {
        if (!Bag.Spend(cost)) return;
        GameState.BridgeRepaired = true;
        Apply();
        prompt.enabled = false;
        GameFx.Smoke(transform.position, 1.4f);
        GameFx.Smoke((Vector2)transform.position + Vector2.up, 1f);
        Sfx.Play("bridge");
        Sfx.Play("success", 0.8f);
        Pathfinder.Rebuild();
        Notice.Show("Köprü tamir edildi! Kuzeydeki ormana giden yol açıldı.");
    }
}
