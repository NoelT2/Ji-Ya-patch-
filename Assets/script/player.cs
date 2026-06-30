using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class player : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 9f;
    public float groundAccel = 70f;
    public float airAccel = 45f;
    public float friction = 80f;

    [Header("Jump")]
    public float jumpVelocity = 17f;
    [Range(0f, 1f)] public float jumpCutMultiplier = 0.45f;
    public float coyoteTime = 0.1f;
    public float jumpBuffer = 0.12f;

    [Header("Gravity")]
    public float gravity = 65f;
    public float maxFallSpeed = 45f;

    [Header("Dash")]
    public float dashSpeed = 26f;
    public float dashDuration = 0.15f;
    [Range(0f, 1f)] public float dashEndKeep = 0.6f;
    public float grappleDashWindow = 0.18f;
    public float grappleDashBonus = 1.6f;

    [Header("Hyper-jump")]
    [Tooltip("Window after a dash + ground/wall touch in which the next jump becomes a hyper-jump.")]
    public float hyperWindow = 0.2f;
    [Tooltip("Horizontal speed bonus on a hyper-jump.")]
    public float hyperBoostSpeed = 26f;
    [Range(0f, 1f)]
    [Tooltip("Vertical velocity multiplier during a hyper-jump.")]
    public float hyperJumpYMult = 0.85f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundCheckRadius = 0.12f;
    public LayerMask groundMask;

    [Header("Wall Check")]
    public Transform wallCheck;
    public float wallCheckDistance = 0.5f;
    public LayerMask WallMask;

    [Header("Camera")]
    [Tooltip("Assign your player camera here. Falls back to Camera.main if left empty.")]
    public Camera cam;


    Rigidbody rb;
    Vector3 velocity;

    bool isGrounded;
    bool wasGrounded;
    float coyoteTimer;
    float jumpBufferTimer;

    bool dashAvailable = true;
    bool isDashing;
    float dashTimer;
    Vector3 dashDir;
    bool isJumping;

    bool hyperReady;
    float hyperTimer;

    bool canGrapple;
    int wallTouching;
    int wasWallTouching;

    float grappleEndTimer;

    float inputX;
    float inputZ;
    bool jumpPressed;
    bool jumpHeld;
    bool dashPressed;


    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (cam == null) cam = Camera.main;
    }

    void Update()
    {
        ReadInput();

        if (jumpPressed) jumpBufferTimer = jumpBuffer;
        else            jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);

        if (dashPressed) TryDash();

        if (grappleEndTimer > 0f) grappleEndTimer -= Time.deltaTime;
        if (hyperTimer       > 0f) hyperTimer       -= Time.deltaTime;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        wasGrounded = isGrounded;
        isGrounded  = groundCheck != null &&
                      Physics.CheckSphere(groundCheck.position, groundCheckRadius, groundMask);

        if (isGrounded)
        {
            coyoteTimer   = coyoteTime;
            dashAvailable = true;
        }
        else
        {
            coyoteTimer -= dt;
        }

        wasWallTouching = wallTouching;
        wallTouching    = 0;
        if (wallCheck != null)
        {
            if (Physics.Raycast(wallCheck.position,  transform.right, wallCheckDistance, WallMask))
                wallTouching =  1;
            else if (Physics.Raycast(wallCheck.position, -transform.right, wallCheckDistance, WallMask))
                wallTouching = -1;
        }


        if (hyperReady)
        {
            bool justLanded   = isGrounded && !wasGrounded;
            bool justHitWall  = wallTouching != 0 && wasWallTouching == 0;

            if (justLanded)
            {
                hyperTimer  = hyperWindow;
                hyperReady  = false;
                Debug.Log("Hyper-jump armed (ground)");
            }
            else if (justHitWall)
            {
                hyperTimer    = hyperWindow;
                hyperReady    = false;
                dashAvailable = true;
                canGrapple    = true;
                Debug.Log("Hyper-jump armed (wall)");
            }
        }

        velocity = rb.linearVelocity;

        if (isDashing)
        {
            dashTimer -= dt;
            if (dashTimer <= 0f)
            {
                isDashing = false;
                velocity *= dashEndKeep;
            }
        }
        else
        {
            ApplyMovement(dt);
            ApplyGravity(dt);
            ApplyJump();
        }

        rb.linearVelocity = velocity;
    }

    void ApplyMovement(float dt)
    {
        Vector3 camForward = cam != null ? cam.transform.forward : transform.forward;
        Vector3 camRight   = cam != null ? cam.transform.right   : transform.right;
        camForward.y = 0f; camForward.Normalize();
        camRight.y   = 0f; camRight.Normalize();

        Vector3 moveDir = camRight * inputX + camForward * inputZ;

        float accel = isGrounded ? groundAccel : airAccel;

        if (moveDir.sqrMagnitude > 0.01f)
        {
            transform.forward = moveDir.normalized;

            Vector3 horizontal    = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 targetVelocity = moveDir.normalized * moveSpeed;

            horizontal = Vector3.MoveTowards(horizontal, targetVelocity, accel * dt);

            velocity.x = horizontal.x;
            velocity.z = horizontal.z;
        }
        else
        {
            float decel    = isGrounded ? friction : airAccel * 0.3f;
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);

            horizontal = Vector3.MoveTowards(horizontal, Vector3.zero, decel * dt);

            velocity.x = horizontal.x;
            velocity.z = horizontal.z;
        }
    }

    void ApplyGravity(float dt)
    {
        velocity.y = Mathf.Max(velocity.y - gravity * dt, -maxFallSpeed);
    }

    void ApplyJump()
    {
        bool canCoyoteJump = jumpBufferTimer > 0f && coyoteTimer > 0f;
        bool canHyperJump  = jumpBufferTimer > 0f && hyperTimer > 0f &&
                             (isGrounded || wallTouching != 0);

        if (canCoyoteJump || canHyperJump)
        {
            velocity.y = jumpVelocity;

            if (hyperTimer > 0f)
            {
                Vector3 boost = transform.forward * hyperBoostSpeed;
                velocity.x  = boost.x;
                velocity.z  = boost.z;
                velocity.y *= hyperJumpYMult;
                hyperTimer  = 0f;
            }

            jumpBufferTimer = 0f;
            coyoteTimer     = 0f;
            isJumping       = true;
        }

        if (isJumping && !jumpHeld && velocity.y > 0f)
        {
            velocity.y *= jumpCutMultiplier;
            isJumping   = false;
        }
        if (velocity.y <= 0f) isJumping = false;
    }


    void ReadInput()
    {
        inputX = 0f;
        inputZ = 0f;

        if (Input.GetKey(KeyCode.A)) inputX--;
        if (Input.GetKey(KeyCode.D)) inputX++;
        if (Input.GetKey(KeyCode.W)) inputZ++;
        if (Input.GetKey(KeyCode.S)) inputZ--;

        jumpPressed = Input.GetKeyDown(KeyCode.Space);
        jumpHeld    = Input.GetKey(KeyCode.Space);

        dashPressed = Input.GetKeyDown(KeyCode.LeftShift)  ||
                      Input.GetKeyDown(KeyCode.RightShift) ||
                      Input.GetKeyDown(KeyCode.J)          ||
                      Input.GetMouseButtonDown(1);
    }


    void TryDash()
    {
        if (!dashAvailable || isDashing) return;

        Vector3 camForward = cam != null ? cam.transform.forward : transform.forward;
        Vector3 camRight   = cam != null ? cam.transform.right   : transform.right;
        camForward.y = 0f; camForward.Normalize();
        camRight.y   = 0f; camRight.Normalize();

        Vector3 dir = camRight * inputX + camForward * inputZ;

        if (dir.sqrMagnitude < 0.001f)
            dir = transform.forward;

        dir.Normalize();

        float bonus = 1f;
        if (grappleEndTimer > 0f)
        {
            bonus          = grappleDashBonus;
            grappleEndTimer = 0f;
        }

        isDashing     = true;
        dashAvailable = false;
        dashTimer     = dashDuration * bonus;
        dashDir       = dir;

        rb.linearVelocity = dir * dashSpeed * bonus;

        hyperReady = true;
    }


    public bool    IsDashing     => isDashing;
    public Vector3 DashDir       => dashDir;
    public bool    DashAvailable => dashAvailable;
    public bool    IsGrounded    => isGrounded;
    public int     WallTouching  => wallTouching;

    public void NotifyGrappleReleased()
    {
        grappleEndTimer = grappleDashWindow;
    }

    public void RefillDash()
    {
        dashAvailable = true;
        canGrapple    = false;
    }

    public bool CanGrapple() => canGrapple;

    public void OverrideVelocity(Vector3 v)
    {
        rb.linearVelocity = v;
        velocity          = v;
    }


    public void Respawn()
    {
        if (GameManager.Instance == null || !GameManager.Instance.hasCheckpoint) return;

        rb.position       = GameManager.Instance.lastCheckpointPos;
        rb.linearVelocity = new Vector3(0f, 2f, 0f);
    }


    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
        if (wallCheck != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(wallCheck.position,
                            wallCheck.position + transform.right  * wallCheckDistance);
            Gizmos.DrawLine(wallCheck.position,
                            wallCheck.position + -transform.right * wallCheckDistance);
        }
    }
}
