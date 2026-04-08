using System.Collections;
using UnityEngine;

// Attach to an empty GameObject called AIPlayer.
// Assign this as Player2 in GameManager (the AIOpponent field).
// No visible mesh needed — the AI is invisible.
public class AIOpponent : MonoBehaviour
{
    [Header("References")]
    public Transform ballTransform;   // drag Ball here

    [Header("Difficulty")]
    [Tooltip("How fast AI moves to intercept the ball (m/s).")]
    public float moveSpeed = 5f;
    [Tooltip("0 = perfect aim at player, 1 = completely random.")]
    [Range(0f, 1f)]
    public float aimInaccuracy = 0.25f;
    [Tooltip("Distance from ball to trigger a hit (metres).")]
    public float hitRange = 1.2f;
    [Tooltip("Ball speed the AI hits with.")]
    public float hitPower = 18f;
    [Tooltip("Minimum seconds between AI hits.")]
    public float reactionTime = 0.3f;

    [Header("AI Court Bounds")]
    public float minX = 0.5f;
    public float maxX = 5.9f;
    public float minZ = -9.2f;   // AI stays in the back half of the court
    public float maxZ = -0.5f;
    public float posY = 1.0f;

    // ── ADDED: required by GameManager.PrepareServe() ─────────────────────
    [HideInInspector] public bool IsServing = false;

    public void SetServing(bool serving)
    {
        IsServing = serving;
    }
    // ─────────────────────────────────────────────────────────────────────

    float cooldown = 0f;
    bool serveScheduled = false;

    void Start()
    {
        if (ballTransform == null && BallController.Instance != null)
            ballTransform = BallController.Instance.transform;
    }

    void Update()
    {
        if (GameManager.Instance.State == GameState.MatchOver) return;
        cooldown -= Time.deltaTime;

        GameState state = GameManager.Instance.State;

        // Auto-serve when it is AI's turn
        if (state == GameState.WaitingToServe &&
            GameManager.Instance.ServingPlayer == 2 &&
            !serveScheduled)
        {
            serveScheduled = true;
            StartCoroutine(AutoServe());
        }

        if (state == GameState.WaitingToServe &&
            GameManager.Instance.ServingPlayer != 2)
            serveScheduled = false;

        // During rally: move toward ball and hit when close enough
        if (state == GameState.InRally)
        {
            serveScheduled = false;
            MoveTowardBall();
            TryHit();
        }
    }

    void MoveTowardBall()
    {
        if (ballTransform == null) return;

        Vector3 target = new Vector3(
            Mathf.Clamp(ballTransform.position.x, minX, maxX),
            posY,
            Mathf.Clamp(ballTransform.position.z, minZ, maxZ));

        transform.position = Vector3.MoveTowards(
            transform.position, target, moveSpeed * Time.deltaTime);
    }

    void TryHit()
    {
        if (cooldown > 0f) return;
        if (BallController.Instance.LastHitBy == 2) return;
        if (ballTransform == null) return;

        float dist = Vector3.Distance(transform.position, ballTransform.position);
        if (dist > hitRange) return;

        // Aim toward where the VR player is standing (XR Origin position)
        Vector3 playerPos = GameManager.Instance.player1 != null
            ? GameManager.Instance.player1.transform.position
            : new Vector3(3.2f, 1f, 8f);

        Vector3 toPlayer = (playerPos - transform.position).normalized;
        Vector3 randomOffset = Random.insideUnitSphere * aimInaccuracy;
        Vector3 hitDir = (toPlayer + randomOffset).normalized;

        hitDir.z = -Mathf.Abs(hitDir.z);
        hitDir.y = Mathf.Clamp(hitDir.y + 0.1f, 0.05f, 0.4f);
        hitDir = hitDir.normalized;

        BallController.Instance.ReceiveHit(hitDir, hitPower, 2);
        cooldown = reactionTime;
    }

    IEnumerator AutoServe()
    {
        yield return new WaitForSeconds(1.5f);
        if (GameManager.Instance.State != GameState.WaitingToServe) yield break;
        if (GameManager.Instance.ServingPlayer != 2) yield break;

        Vector3 serveDir = new Vector3(-0.1f, 0.5f, -1f).normalized;
        BallController.Instance.ReceiveHit(serveDir, hitPower, 2);
        GameManager.Instance.NotifyServeExecuted();
        serveScheduled = false;
    }
}