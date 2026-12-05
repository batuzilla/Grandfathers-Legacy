using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;
    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Animator animator;
    private Vector2 moveInput;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
    }

    void Update()
    {
        // Duraklatılmışken input okuma (karakter yön değiştirmesin).
        if (Time.timeScale == 0f) return;

        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");

        if (moveX != 0 || moveY != 0)
        {
            animator.SetFloat("LastMoveX", moveX);
            animator.SetFloat("LastMoveY", moveY);
        }

        if (moveX > 0)
        {
            spriteRenderer.flipX = false;
        }
        else if (moveX < 0)
        {
            spriteRenderer.flipX = true;
        }

        moveInput = new Vector2(moveX, moveY).normalized;
        animator.SetFloat("Speed", moveInput.magnitude);
    }

    Vector2 dashVel;
    float dashUntil;
    public bool Dashing => Time.time < dashUntil;

    // Takla / atılma gibi yetenekler: kısa süre sabit hızla it (duvarlara çarpar)
    public void Dash(Vector2 velocity, float duration)
    {
        dashVel = velocity;
        dashUntil = Time.time + duration;
    }

    void FixedUpdate()
    {
        if (Time.time < dashUntil) { rb.linearVelocity = dashVel; return; }
        rb.linearVelocity = moveInput * moveSpeed * PlayerClass.SpeedMul;
    }
}