using UnityEngine;

[RequireComponent(typeof(player))]
[RequireComponent(typeof(Rigidbody))]
public class grapple : MonoBehaviour
{
    public enum HookState
    {
        Ready,
        Attached,
        Reloading
    }

    [Header("Hook")]
    public float maxLength  = 14f;
    public float reloadTime = 0.9f;
    public LayerMask grappleMask;
    [Tooltip("World-space point the rope line is drawn from (e.g. a hand bone). " +
             "Falls back to the player's root if left empty.")]
    public Transform hookPoint;

    [Header("Pull")]
    public float pullAccel      = 90f;
    public float maxSpeed       = 30f;
    public float detachDistance = 0.5f;

    [Header("Shoot")]
    [Tooltip("When true the hook fires toward the screen centre (crosshair aim) — " +
             "recommended for open-world games with mouse-look. " +
             "When false it fires toward the actual mouse cursor position.")]
    public bool useCrosshairAim = true;

    [Header("Visual")]
    public LineRenderer line;
    public Camera cam;


    public HookState State { get; private set; } = HookState.Ready;

    public float ReloadProgress01 =>
        State == HookState.Ready      ? 1f :
        State == HookState.Reloading  ? 1f - Mathf.Clamp01(reloadTimer / reloadTime) :
        0f;

    public Vector3 Anchor => anchor;


    player ply;
    Rigidbody rb;

    Vector3 anchor;
    float   reloadTimer;

    void Awake()
    {
        ply = GetComponent<player>();
        rb  = GetComponent<Rigidbody>();

        if (cam == null) cam = Camera.main;

        if (line != null)
        {
            line.positionCount = 2;
            line.enabled       = false;
        }
    }

    void Update()
    {
        HandleInput();
        UpdateLineRenderer();
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;

        switch (State)
        {
            case HookState.Attached:
                TickAttached(dt);
                break;

            case HookState.Reloading:
                reloadTimer -= dt;
                if (reloadTimer <= 0f)
                    State = HookState.Ready;
                break;
        }
    }


    void HandleInput()
    {
        if (Input.GetMouseButtonDown(0) && State == HookState.Ready)
            TryShoot();

        if (Input.GetMouseButtonUp(0) && State == HookState.Attached)
            Release();
    }


    void UpdateLineRenderer()
    {
        if (line == null) return;

        line.enabled = State == HookState.Attached;

        if (State == HookState.Attached)
        {
            Vector3 origin = hookPoint != null ? hookPoint.position : transform.position;
            line.SetPosition(0, origin);
            line.SetPosition(1, anchor);
        }
    }


    void TryShoot()
    {
        if (cam == null) return;

        Ray ray = useCrosshairAim
            ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f))
            : cam.ScreenPointToRay(Input.mousePosition);

        if (!Physics.Raycast(ray, out RaycastHit hit, maxLength, grappleMask))
            return;

        anchor         = hit.point;

        ply.RefillDash();

        State = HookState.Attached;
    }


    void TickAttached(float dt)
    {
        if (ply.IsDashing) return;

       

        Vector3 origin   = hookPoint != null ? hookPoint.position : rb.position;
        Vector3 toAnchor = anchor - origin;
        float   distance = toAnchor.magnitude;

        if (distance <= detachDistance)
        {
            Release();
            return;
        }

        Vector3 direction = toAnchor.normalized;

        Vector3 vel = rb.linearVelocity + direction * pullAccel * dt;

        if (maxSpeed > 0f && vel.magnitude > maxSpeed)
            vel = vel.normalized * maxSpeed;

        rb.linearVelocity = vel;
    }


    void Release()
    {
        State       = HookState.Reloading;
        reloadTimer = reloadTime;

        if (line != null)
            line.enabled = false;

        ply.NotifyGrappleReleased();
    }
}
