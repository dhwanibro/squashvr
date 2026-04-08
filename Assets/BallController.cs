using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class BallController : MonoBehaviour
{
    public static BallController Instance { get; private set; }

    [Header("Speed")]
    public float minSpeed = 12f;
    public float maxSpeed = 30f;

    [Header("Court Safety Bounds")]
    [Tooltip("If ball escapes past these world-space limits it is treated as OUT instantly.")]
    public float boundMinX = -1f;
    public float boundMaxX = 7.5f;
    public float boundMinY = -1f;
    public float boundMaxY = 8f;
    public float boundMinZ = -1f;
    public float boundMaxZ = 11f;

    [HideInInspector] public int LastHitBy = 0;

    Rigidbody rb;
    bool pointDecided = false;

    int servingPlayer = 0;
    bool isServeInFlight = false;
    bool isServeBouncePending = false;
    bool hasHitFrontWallThisShot = false;
    int floorBounces = 0;

    const float FRONT_OUT = 4.57f;
    const float BACK_OUT = 2.13f;
    const float TIN_HEIGHT = 0.48f;
    const float SERVICE_LINE = 1.78f;
    const float COURT_LEN = 9.75f;
    const float SHORT_LINE_Z = 5.49f;
    const float HALF_X = 3.20f;

    void Awake()
    {
        Instance = this;
        rb = GetComponent<Rigidbody>();
    }

    public void SetupForServe(int server, Vector3 pos)
    {
        pointDecided = false;
        isServeInFlight = false;
        isServeBouncePending = false;
        hasHitFrontWallThisShot = false;
        floorBounces = 0;
        LastHitBy = server;
        servingPlayer = server;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.useGravity = false;

        transform.position = pos + Vector3.up * 0.85f;
    }

    public void ReceiveHit(Vector3 direction, float speed, int hitter)
    {
        if (pointDecided) return;

        rb.useGravity = true;
        rb.linearVelocity = direction.normalized * Mathf.Clamp(speed, minSpeed, maxSpeed);

        LastHitBy = hitter;
        floorBounces = 0;
        hasHitFrontWallThisShot = false;

        if (GameManager.Instance.State == GameState.WaitingToServe)
        {
            isServeInFlight = true;
            isServeBouncePending = false;
        }
    }

    void FixedUpdate()
    {
        if (pointDecided) return;

        // Hard speed cap
        float spd = rb.linearVelocity.magnitude;
        if (spd > maxSpeed)
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;

        // Safety net: ball escaped court geometry entirely
        // Handles missing tags, thin colliders, wrong hit direction, anything
        Vector3 p = transform.position;
        bool outOfBounds = p.x < boundMinX || p.x > boundMaxX
                        || p.y < boundMinY || p.y > boundMaxY
                        || p.z < boundMinZ || p.z > boundMaxZ;

        if (outOfBounds)
        {
            GameState state = GameManager.Instance.State;
            if (state == GameState.InRally || state == GameState.WaitingToServe)
            {
                Debug.Log($"Ball escaped court at {p}");
                UIManager.Instance?.SetStatus("OUT");
                GivePoint(Opp(LastHitBy));
            }
        }
    }

    void OnCollisionEnter(Collision col)
    {
        if (pointDecided) return;

        string tag = col.gameObject.tag;
        Vector3 hp = col.contacts[0].point;

        switch (tag)
        {
            case "Floor": HandleFloor(hp); break;
            case "FrontWall": HandleFrontWall(hp); break;
            case "BackWall": HandleBackWall(hp); break;
            case "LeftWall":
            case "RightWall": HandleSideWall(hp); break;
            case "Tin": HandleTin(); break;
            case "Ceiling": GivePoint(Opp(LastHitBy)); break;
        }
    }

    void HandleFloor(Vector3 hp)
    {
        if (!hasHitFrontWallThisShot)
        {
            GameState s = GameManager.Instance.State;
            if (s == GameState.InRally || s == GameState.WaitingToServe)
            { Fault("DOWN"); return; }
        }

        if (isServeBouncePending)
        {
            isServeBouncePending = false;
            ValidateServeBounce(hp);
            return;
        }

        floorBounces++;
        if (floorBounces >= 2) Fault("Double bounce");
    }

    void HandleFrontWall(Vector3 hp)
    {
        if (hp.y < TIN_HEIGHT) { HandleTin(); return; }
        if (hp.y > FRONT_OUT) { Fault("OUT"); return; }

        if (isServeInFlight)
        {
            if (hp.y < SERVICE_LINE)
            { Fault("FAULT — serve below service line"); return; }
            isServeInFlight = false;
            isServeBouncePending = true;
        }

        hasHitFrontWallThisShot = true;
        floorBounces = 0;
        UIManager.Instance?.ClearStatus();
    }

    void HandleBackWall(Vector3 hp)
    {
        if (hp.y > BACK_OUT) Fault("OUT");
    }

    void HandleSideWall(Vector3 hp)
    {
        float maxY = Mathf.Lerp(FRONT_OUT, BACK_OUT, hp.z / COURT_LEN);
        if (hp.y > maxY) Fault("OUT");
    }

    void HandleTin() => Fault("TIN!");

    void ValidateServeBounce(Vector3 hp)
    {
        bool beyondShortLine = hp.z >= SHORT_LINE_Z;
        bool inOppositeHalf = (servingPlayer == 1) ? hp.x > HALF_X : hp.x < HALF_X;
        if (!beyondShortLine || !inOppositeHalf)
        {
            string zone = (servingPlayer == 1) ? "right back quarter" : "left back quarter";
            Fault($"FAULT — serve must land in {zone}");
        }
    }

    void Fault(string reason)
    {
        Debug.Log(reason);
        UIManager.Instance?.SetStatus(reason);
        GivePoint(Opp(LastHitBy));
    }

    void GivePoint(int winner)
    {
        if (pointDecided) return;
        pointDecided = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.useGravity = false;
        GameManager.Instance.AwardPoint(winner);
    }

    int Opp(int p) => p == 1 ? 2 : 1;
}