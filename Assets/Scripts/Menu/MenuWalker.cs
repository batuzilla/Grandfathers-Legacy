using UnityEngine;

// Ana menü dioramasında dolaşan karakter: noktalar arasında yürür, arada durup etrafa bakar.
// Ninja Adventure karakter sayfası: 4 sütun (aşağı, yukarı, sol, sağ), ilk 4 satır yürüme kareleri.
public class MenuWalker : MonoBehaviour
{
    public Texture2D sheet;
    public Vector2[] points;
    public float speed = 1.4f;
    public Vector2 pause = new Vector2(1f, 3f);
    public float fps = 7f;
    public bool pingPong = true;

    SpriteRenderer sr;
    Sprite[,] frames;   // [satır, sütun]
    int target = 1, step = 1, dir;
    float wait, anim;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        if (sheet == null || points == null || points.Length < 2) { enabled = false; return; }
        sheet.filterMode = FilterMode.Point;
        int cols = sheet.width / 16, rows = Mathf.Min(4, sheet.height / 16);
        frames = new Sprite[rows, cols];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                frames[r, c] = Sprite.Create(sheet, new Rect(c * 16, sheet.height - (r + 1) * 16, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        transform.position = points[0];
        sr.sprite = frames[0, 0];
        wait = Random.Range(0f, pause.y);
    }

    void Update()
    {
        if (frames == null || sr == null) return;   // oyun açıkken kod yeniden derlenirse
        if (wait > 0f)
        {
            wait -= Time.deltaTime;
            sr.sprite = frames[0, dir];
            return;
        }

        Vector2 pos = transform.position;
        Vector2 to = points[target] - pos;
        float d = to.magnitude;
        if (d < 0.02f)
        {
            NextTarget();
            wait = Random.Range(pause.x, pause.y);
            return;
        }

        Vector2 move = to / d * Mathf.Min(d, speed * Time.deltaTime);
        transform.position = pos + move;
        dir = Mathf.Abs(to.x) > Mathf.Abs(to.y) ? (to.x < 0f ? 2 : 3) : (to.y > 0f ? 1 : 0);
        anim += Time.deltaTime * fps;
        sr.sprite = frames[(int)anim % frames.GetLength(0), dir];
        sr.sortingOrder = 3;
    }

    void NextTarget()
    {
        if (pingPong)
        {
            if (target + step >= points.Length || target + step < 0) step = -step;
            target += step;
        }
        else target = (target + 1) % points.Length;
    }
}
