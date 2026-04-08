using System.Collections;
using UnityEngine;

public class CinematicCameraController : MonoBehaviour
{
    // ─────────────────────────────────────────────────────────────────
    //  PHASES:
    //   Aerial   → sweeping desert view, pyramids + courts visible
    //   FlyIn    → smooth bezier arc into centre court
    //   Gameplay → locked behind court, scroll-wheel zoom
    // ─────────────────────────────────────────────────────────────────

    public enum Phase { Aerial, FlyIn, Gameplay }

    [Header("── Aerial View ──")]
    public Vector3 aerialPos = new Vector3(3.2f, 200f, -280f);
    public Vector3 aerialTarget = new Vector3(3.2f, 0f, -20f);
    public float aerialFOV = 80f;
    public float aerialSwayAmp = 4f;     // gentle horizontal sway
    public float aerialSwaySpeed = 0.25f;
    [Tooltip("Seconds before auto fly-in. 0 = wait for click.")]
    public float autoFlyDelay = 6f;

    [Header("── Fly-In Path (Cubic Bezier) ──")]
    [Tooltip("Edit these in Scene view with gizmos.")]
    public Vector3 bezierCtrl1 = new Vector3(3.2f, 130f, -180f);
    public Vector3 bezierCtrl2 = new Vector3(3.2f, 40f, 30f);
    public float flyInDuration = 8f;

    [Header("── Gameplay View (Centre Court) ──")]
    public Vector3 gameplayPos = new Vector3(3.2f, 5.0f, 13.5f);
    public Vector3 gameplayTarget = new Vector3(3.2f, 1.5f, 4.875f);
    public float gameplayFOV = 60f;

    [Header("── Gameplay Zoom ──")]
    public float zoomSpeed = 15f;
    public float zoomMinZ = 7f;   // zoomed in (camera Z)
    public float zoomMaxZ = 22f;  // zoomed out
    public float zoomSmoothSpeed = 8f;

    [Header("── Controls ──")]
    public KeyCode skipKey = KeyCode.Space;
    public KeyCode resetZoomKey = KeyCode.R;

    // ── Private ───────────────────────────────────────────────────────
    Phase phase = Phase.Aerial;
    Camera cam;
    float aerialTimer;
    float flyT;           // 0→1 Bezier progress
    float targetZoom;     // desired camera Z for gameplay
    bool autoFlyStarted;

    // ─────────────────────────────────────────────────────────────────
    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        // Snap to aerial immediately
        transform.position = aerialPos;
        transform.LookAt(aerialTarget);
        cam.fieldOfView = aerialFOV;
        targetZoom = gameplayPos.z;

        if (autoFlyDelay > 0f)
            StartCoroutine(AutoFlyRoutine());
    }

    IEnumerator AutoFlyRoutine()
    {
        yield return new WaitForSeconds(autoFlyDelay);
        if (phase == Phase.Aerial) BeginFlyIn();
    }

    // ─────────────────────────────────────────────────────────────────
    void Update()
    {
        // Universal skip key
        if (phase != Phase.Gameplay && Input.GetKeyDown(skipKey))
        {
            SnapToGameplay();
            return;
        }

        // Left-click in aerial = start fly-in
        if (phase == Phase.Aerial && Input.GetMouseButtonDown(0))
            BeginFlyIn();

        switch (phase)
        {
            case Phase.Aerial: UpdateAerial(); break;
            case Phase.FlyIn: UpdateFlyIn(); break;
            case Phase.Gameplay: UpdateGameplay(); break;
        }
    }

    // ── AERIAL ───────────────────────────────────────────────────────
    void UpdateAerial()
    {
        aerialTimer += Time.deltaTime;
        float sway = Mathf.Sin(aerialTimer * aerialSwaySpeed) * aerialSwayAmp;

        transform.position = aerialPos + new Vector3(sway, 0f, 0f);
        transform.LookAt(aerialTarget + new Vector3(sway * 0.3f, 0f, 0f));
        cam.fieldOfView = aerialFOV;
    }

    // ── FLY-IN ───────────────────────────────────────────────────────
    void BeginFlyIn()
    {
        StopAllCoroutines();
        flyT = 0f;
        phase = Phase.FlyIn;
    }

    void UpdateFlyIn()
    {
        flyT += Time.deltaTime / flyInDuration;
        flyT = Mathf.Clamp01(flyT);

        // Smoothstep easing (slow start, slow end)
        float t = flyT * flyT * (3f - 2f * flyT);

        // Cubic Bezier arc: Aerial → Ctrl1 → Ctrl2 → Gameplay
        Vector3 pos = CubicBezier(aerialPos, bezierCtrl1, bezierCtrl2, gameplayPos, t);
        transform.position = pos;

        // Lerp look-at
        Vector3 look = Vector3.Lerp(aerialTarget, gameplayTarget, t);
        transform.LookAt(look);

        // Lerp FOV (wide → narrow as we enter the court)
        cam.fieldOfView = Mathf.Lerp(aerialFOV, gameplayFOV, t);

        if (flyT >= 1f)
        {
            phase = Phase.Gameplay;
            targetZoom = gameplayPos.z;
        }
    }

    // ── GAMEPLAY ─────────────────────────────────────────────────────
    void UpdateGameplay()
    {
        // Scroll wheel zoom
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f)
        {
            targetZoom -= scroll * zoomSpeed;
            targetZoom = Mathf.Clamp(targetZoom, zoomMinZ, zoomMaxZ);
        }

        // Reset zoom
        if (Input.GetKeyDown(resetZoomKey))
            targetZoom = gameplayPos.z;

        // Smoothly slide camera forward/back
        Vector3 target = new Vector3(gameplayPos.x, gameplayPos.y, targetZoom);
        transform.position = Vector3.Lerp(transform.position, target,
                                          Time.deltaTime * zoomSmoothSpeed);

        // Always look at the same focal point (centre court front wall area)
        transform.LookAt(gameplayTarget);

        // Subtle FOV breathe with zoom — zoomed in = narrower, zoomed out = wider
        float zoomRatio = Mathf.InverseLerp(zoomMinZ, zoomMaxZ, targetZoom);
        cam.fieldOfView = Mathf.Lerp(gameplayFOV - 10f, gameplayFOV + 12f, zoomRatio);
    }

    // ── Snap directly to gameplay (skip button) ───────────────────────
    void SnapToGameplay()
    {
        StopAllCoroutines();
        transform.position = gameplayPos;
        transform.LookAt(gameplayTarget);
        cam.fieldOfView = gameplayFOV;
        targetZoom = gameplayPos.z;
        phase = Phase.Gameplay;
    }

    // ── Maths ─────────────────────────────────────────────────────────
    Vector3 CubicBezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float u = 1f - t;
        return (u * u * u * p0)
             + (3f * u * u * t * p1)
             + (3f * u * t * t * p2)
             + (t * t * t * p3);
    }

    // ── Gizmos: visualise the full camera path in Scene view ──────────
    void OnDrawGizmos()
    {
        // Draw Bezier path
        Gizmos.color = Color.cyan;
        Vector3 prev = aerialPos;
        for (int i = 1; i <= 40; i++)
        {
            float t = i / 40f;
            Vector3 pt = CubicBezier(aerialPos, bezierCtrl1, bezierCtrl2, gameplayPos, t);
            Gizmos.DrawLine(prev, pt);
            prev = pt;
        }

        // Key waypoints
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(aerialPos, 8f);

        Gizmos.color = Color.magenta;
        Gizmos.DrawSphere(bezierCtrl1, 5f);
        Gizmos.DrawSphere(bezierCtrl2, 5f);

        Gizmos.color = Color.green;
        Gizmos.DrawSphere(gameplayPos, 2f);

        // Look-at targets
        Gizmos.color = Color.red;
        Gizmos.DrawLine(aerialPos, aerialTarget);
        Gizmos.DrawLine(gameplayPos, gameplayTarget);
    }
}