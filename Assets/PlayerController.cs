
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public enum InputScheme { WASD_Space, Arrows_RCtrl }

    [Header("Identity")]
    public int playerNumber = 1;
    public InputScheme inputScheme = InputScheme.WASD_Space;

    [Header("Movement")]
    public float moveSpeed = 7f;

    [Header("Court Boundaries")]
    public float minX = 0.5f;
    public float maxX = 5.9f;
    public float minZ = 0.5f;
    public float maxZ = 9.25f;
    public float playerY = 1.0f;

    [Header("Hit Settings")]
    public float hitRange = 1.6f;
    public float hitPower = 20f;
    public float swingCooldown = 0.35f;

    // ── Shot direction tuning ─────────────────────────────────────────
    // Hold A/D (or Left/Right) while hitting to steer the ball sideways.
    // Hold W (or Up) for a high lob. Hold S (or Down) for a low drive.
    [Header("Shot Angle Control")]
    [Tooltip("How much sideways aim A/D adds to the shot. 0.3 = noticeable cross-court.")]
    public float lateralAimStrength = 0.30f;
    [Tooltip("Hold W for a high lob, S for a low drive.")]
    public float verticalAimStrength = 0.20f;
    [Tooltip("Base upward angle when not pressing W/S (keeps ball off the floor).")]
    public float baseUpward = 0.15f;
    [Tooltip("Extra upward angle added to serve so it clears the service line.")]
    public float serveExtraUpward = 0.25f;

    // ── State ─────────────────────────────────────────────────────────
    [HideInInspector] public bool IsServing;

    BallController ball;
    float cooldownTimer;
    float h, v;   // movement input this frame — also used for shot aim

    // ─────────────────────────────────────────────────────────────────
    void Start()
    {
        ball = BallController.Instance;
    }

    void Update()
    {
        if (GameManager.Instance.State == GameState.MatchOver) return;

        ReadInput();
        HandleMovement();

        cooldownTimer -= Time.deltaTime;
        HandleHit();
    }

    // ── Read both axes once so movement AND aiming share the same values
    void ReadInput()
    {
        if (inputScheme == InputScheme.WASD_Space)
        {
            h = Input.GetAxisRaw("Horizontal");
            v = Input.GetAxisRaw("Vertical");
        }
        else
        {
            h = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
              - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            v = (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
              - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
        }
    }

    // ── Movement ──────────────────────────────────────────────────────
    void HandleMovement()
    {
        Vector3 moveDir = new Vector3(h, 0, v).normalized;
        Vector3 pos = transform.position + moveDir * moveSpeed * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, minX, maxX);
        pos.y = playerY;
        pos.z = Mathf.Clamp(pos.z, minZ, maxZ);
        transform.position = pos;

        if (moveDir.magnitude > 0.05f)
        {
            Vector3 lookDir = new Vector3(moveDir.x * 0.4f, 0f, 1f).normalized;
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(lookDir),
                Time.deltaTime * 12f);
        }
    }

    // ── Hit ───────────────────────────────────────────────────────────
    void HandleHit()
    {
        bool hitKey = (inputScheme == InputScheme.WASD_Space)
            ? Input.GetKeyDown(KeyCode.Space)
            : Input.GetKeyDown(KeyCode.RightControl);

        if (!hitKey || cooldownTimer > 0f) return;

        float dist = Vector3.Distance(transform.position, ball.transform.position);
        if (dist > hitRange) return;

        GameState state = GameManager.Instance.State;
        if (state == GameState.WaitingToServe && !IsServing) return;
        if (state != GameState.WaitingToServe && state != GameState.InRally) return;
        if (state == GameState.InRally && ball.LastHitBy == playerNumber) return;

        // ── Build shot direction ──────────────────────────────────────
        // FIX: Z is +1f (toward front wall, which is in the +Z direction
        //      relative to the player's starting position).
        //      If your front wall is at Z=0 and players are at Z=7+,
        //      hitting toward front wall = DECREASING Z = use -1f below.
        //      Change +1f to -1f here if the ball still goes the wrong way.
        float lateral = h * lateralAimStrength;
        float upward = baseUpward + (v * verticalAimStrength);
        upward = Mathf.Clamp(upward, 0.05f, 0.60f);   // prevent straight down or too steep

        if (IsServing)
            upward += serveExtraUpward;   // serve must clear the service line height

        // +1f on Z = toward front wall (low Z). Flip to -1f if court is reversed.
        Vector3 hitDir = new Vector3(lateral, upward, -1f).normalized;

        ball.ReceiveHit(hitDir, hitPower, playerNumber);
        cooldownTimer = swingCooldown;

        if (GameManager.Instance.State == GameState.WaitingToServe)
            GameManager.Instance.NotifyServeExecuted();
    }

    public void SetServing(bool serving) => IsServing = serving;
}
