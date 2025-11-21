using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MoveControler : MonoBehaviour
{
    [Header("Joystick")]
    [SerializeField] private SimpleJoystickMinimal joystick;
    [Header("Move")]
    [SerializeField] private float speed = 6f;

    [Header("Jump")]
    [SerializeField] private float jumpForce = 9f;           // velocity Y khi nhảy
    [SerializeField] private float coyoteTime = 0.10f;       // cho phép nhảy xíu sau khi rời đất
    [SerializeField] private float jumpBuffer = 0.10f;       // bấm sớm vẫn nhảy khi vừa chạm đất

    [Header("Ground Check")]
    [SerializeField] private Transform checkGround;          // đặt 1 empty ở giữa bàn chân
    [SerializeField] private LayerMask Ground;               // Ground | OneWayPlatform...
    [SerializeField, Range(0.01f, 0.3f)] private float groundCheckRadius = 0.1f;
    [SerializeField] private bool drawGizmo = true;

    [Header("Refs")]
    public Transform spritePivot;                            // chứa Animator + SpriteRenderer

    // --- Private state ---
    private Rigidbody2D rb;
    private Animator animator;
    private float horizontal;
    private bool facingRight = true;
    private bool isGrounded;

    private float lastGroundedTime = -999f;
    private float lastJumpPressedTime = -999f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;

        if (spritePivot) animator = spritePivot.GetComponent<Animator>();
        else Debug.LogWarning("[MoveControler] spritePivot chưa gán.");

        if (!checkGround)
        {
            // Tự tạo checkGround nếu quên gán
            var go = new GameObject("GroundCheck");
            go.transform.SetParent(transform);
            go.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            checkGround = go.transform;
        }
    }

    void Update()
    {
        // 1) Input ngang từ joystick
        float joy = joystick != null ? joystick.Horizontal : 0f;

        // 2) Input ngang từ bàn phím (A/D, <- ->)
        float kb = 0f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) kb -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) kb += 1f;

        // Kết hợp hai nguồn input, clamp về [-1,1]
        horizontal = Mathf.Clamp(joy + kb, -1f, 1f);

        // 3) Nhận input nhảy từ phím Space (buffer)
        if (Input.GetKeyDown(KeyCode.Space))
        {
            jump();
        }

        // 4) Flip theo hướng di chuyển
        if (horizontal > 0f && !facingRight) Flip();
        else if (horizontal < 0f && facingRight) Flip();

        // 5) Animator - đảm bảo cả 2 SetBool chạy
        if (animator)
        {
            animator.SetBool("iswalk", Mathf.Abs(rb.linearVelocity.x) > 0.01f);
            animator.SetBool("isjump", !IsGrounded());
        }
    }

    void FixedUpdate()
    {
        // A) Check grounded
        isGrounded = IsGrounded();
        if (isGrounded) lastGroundedTime = Time.time;

        // B) Move X
        rb.linearVelocity = new Vector2(horizontal * speed, rb.linearVelocity.y);

        // C) Thực thi nhảy (coyote + buffer)
        bool canUseBuffer = (Time.time - lastJumpPressedTime) <= jumpBuffer;
        bool coyoteOk = (Time.time - lastGroundedTime) <= coyoteTime;

        if (canUseBuffer && coyoteOk)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            lastJumpPressedTime = -999f; // reset buffer
        }
    }

    bool IsGrounded()
    {
        if (!checkGround) return false;
        return Physics2D.OverlapCircle(checkGround.position, groundCheckRadius, Ground) != null;
    }

    void Flip()
    {
        facingRight = !facingRight;
        if (!spritePivot) return;

        var s = spritePivot.localScale;
        s.x = Mathf.Abs(s.x) * (facingRight ? 1f : -1f);
        spritePivot.localScale = s;
    }

    public void jump()
    {
        // Ghi nhận thời điểm bấm nhảy (dùng cho jump buffer)
        lastJumpPressedTime = Time.time;
    }

    void OnDrawGizmosSelected()
    {
        if (!drawGizmo || !checkGround) return;
        Gizmos.color = isGrounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(checkGround.position, groundCheckRadius);
    }
}
