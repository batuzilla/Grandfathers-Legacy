using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class DirectionalSheetAnimator : MonoBehaviour
{
    public Texture2D sheet;
    public int cell = 16;
    public float fps = 8f;
    public float moveThreshold = 0.05f;
    public int walkFrames = 4;
    public float attackSpeedMultiplier = 1.8f;
    [Tooltip("Saldırırken gösterilecek satır (-1 = yürüme karelerini hızlı oynat)")]
    public int attackRow = -1;

    public int downColumn = 0;
    public int leftColumn = 1;
    public int upColumn = 2;
    public int rightColumn = 3;

    SpriteRenderer sr;
    Rigidbody2D rb;
    Sprite[] sprites;
    int cols;
    int rows;
    int totalRows;
    int dirColumn;
    Vector2 lastPos;
    float t;
    float attackUntil;
    Vector2 attackDir;

    public void PlayAttack(Vector2 dir, float duration)
    {
        attackDir = dir;
        attackUntil = Time.time + Mathf.Max(0.2f, duration);
    }

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        if (sheet == null) return;
        sprites = SheetUtil.Slice(sheet, cell, cell);
        cols = sheet.width / cell;
        rows = sheet.height / cell;
        totalRows = rows;
        if (walkFrames > 0) rows = Mathf.Min(rows, walkFrames);
        dirColumn = downColumn;
        lastPos = transform.position;
        sr.sprite = sprites[dirColumn];
    }

    void LateUpdate()
    {
        if (sprites == null) return;

        Vector2 pos = transform.position;
        Vector2 v = rb != null ? rb.linearVelocity : (pos - lastPos) / Mathf.Max(Time.deltaTime, 0.0001f);
        lastPos = pos;

        bool attacking = Time.time < attackUntil;
        bool moving = !attacking && v.sqrMagnitude > moveThreshold * moveThreshold;

        if (attacking)
        {
            dirColumn = ColumnFor(attackDir);
            t += Time.deltaTime * fps * attackSpeedMultiplier;
        }
        else if (moving)
        {
            dirColumn = ColumnFor(v);
            t += Time.deltaTime * fps;
        }
        else t = 0f;

        sr.flipX = false;
        if (attacking && attackRow >= 0 && attackRow < totalRows)
        {
            sr.sprite = sprites[attackRow * cols + dirColumn];
            return;
        }
        int frame = (moving || attacking) ? Mathf.FloorToInt(t) % rows : 0;
        sr.sprite = sprites[frame * cols + dirColumn];
    }

    int ColumnFor(Vector2 d)
    {
        if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) return d.x > 0f ? rightColumn : leftColumn;
        return d.y > 0f ? upColumn : downColumn;
    }
}
