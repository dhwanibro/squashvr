using System.Collections;
using UnityEngine;

public enum GameState { WaitingForStart, WaitingToServe, InRally, PointOver, MatchOver }

// ──────────────────────────────────────────────────────────────────────────
//  GameManager  — FIXED for VR
//
//  KEY CHANGES vs original:
//    • player1 is now VRPlayerProxy  (lives on XR Origin)
//    • player2 is now AIOpponent     (lives on AIPlayer empty GameObject)
//    • PrepareServe uses null-safe calls so missing refs don't crash
// ──────────────────────────────────────────────────────────────────────────
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("State")]
    public GameState State = GameState.WaitingForStart;
    public int ServingPlayer = 1;

    [Header("Score  [0]=unused, [1]=P1, [2]=P2")]
    public int[] Score = new int[3];
    public int[] Games = new int[3];

    [Header("References")]
    public BallController ball;

    // ── CHANGED: no longer PlayerController ───────────────────────────────
    [Tooltip("Drag XR Origin (XR Rig) here — must have VRPlayerProxy attached.")]
    public VRPlayerProxy player1;          // human VR player

    [Tooltip("Drag the AIPlayer empty GameObject here — must have AIOpponent attached.")]
    public AIOpponent player2;          // AI

    public Transform servePos1;
    public Transform servePos2;

    const int SCORE_TO_WIN = 11;
    const int GAMES_TO_WIN = 3;   // Best of 5

    int lastPointWinner = 1;

    void Awake() => Instance = this;

    void Start() { }   // game begins when BeginMatch() is called by UIManager

    // ── Called by UIManager when Start button is clicked ──────────────────
    public void BeginMatch()
    {
        Score[1] = Score[2] = 0;
        Games[1] = Games[2] = 0;
        PrepareServe(ServingPlayer);
    }

    // ── Prepare a new serve ───────────────────────────────────────────────
    public void PrepareServe(int server)
    {
        State = GameState.WaitingToServe;
        ServingPlayer = server;

        // Null-safe — won't crash if a reference is missing in the Inspector
        player1?.SetServing(server == 1);
        player2?.SetServing(server == 2);

        Vector3 pos = (server == 1 && servePos1 != null) ? servePos1.position
                    : (servePos2 != null) ? servePos2.position
                    : Vector3.zero;

        ball.SetupForServe(server, pos);

        UIManager.Instance.UpdateHUD(Score[1], Score[2], Games[1], Games[2], server);
        UIManager.Instance.SetStatus(server == 1
            ? "Your serve!  Swing the racket."
            : "AI serving…");
    }

    // ── Called by BallController when serve leaves player's racket ─────────
    public void NotifyServeExecuted()
    {
        if (State != GameState.WaitingToServe) return;
        State = GameState.InRally;
        player1?.SetServing(false);
        player2?.SetServing(false);
    }

    // ── Award a point ──────────────────────────────────────────────────────
    public void AwardPoint(int winner)
    {
        if (State == GameState.PointOver || State == GameState.MatchOver) return;
        State = GameState.PointOver;
        lastPointWinner = winner;

        Score[winner]++;
        Debug.Log($"Point → Player {winner}   |   {Score[1]}–{Score[2]}");
        UIManager.Instance.UpdateHUD(Score[1], Score[2], Games[1], Games[2], ServingPlayer);

        StartCoroutine(PointResetRoutine());
    }

    IEnumerator PointResetRoutine()
    {
        yield return new WaitForSeconds(1.5f);

        if (IsGameWon(out int gameWinner))
        {
            Games[gameWinner]++;
            Score[1] = Score[2] = 0;

            UIManager.Instance.UpdateHUD(0, 0, Games[1], Games[2], lastPointWinner);
            UIManager.Instance.SetStatus(
                $"Game to Player {gameWinner}!  Games: {Games[1]}–{Games[2]}");

            if (Games[gameWinner] >= GAMES_TO_WIN)
            {
                State = GameState.MatchOver;
                UIManager.Instance.ShowMatchOver(gameWinner);
                yield break;
            }

            yield return new WaitForSeconds(2f);
        }

        // PAR scoring: winner of rally serves next
        PrepareServe(lastPointWinner);
    }

    bool IsGameWon(out int winner)
    {
        winner = 0;
        bool p1 = Score[1] >= SCORE_TO_WIN && Score[1] - Score[2] >= 2;
        bool p2 = Score[2] >= SCORE_TO_WIN && Score[2] - Score[1] >= 2;
        if (p1) { winner = 1; return true; }
        if (p2) { winner = 2; return true; }
        return false;
    }
}