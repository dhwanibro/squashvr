using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ──────────────────────────────────────────────────────────────────────────────
//  UIManager  — handles all canvas panels:
//    • StartPanel   — shown before first serve (has a Start button)
//    • HUD          — always visible during play (score, games, serve arrow)
//    • StatusText   — temporary fault/point messages in screen centre
//    • MatchOverPanel — shown when match ends
// ──────────────────────────────────────────────────────────────────────────────
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    // ── Start screen ──────────────────────────────────────────────────────────
    [Header("Start Screen")]
    public GameObject     startPanel;       // Panel with title + Start button
    public Button         startButton;      // "Start Game" button inside startPanel

    // ── HUD (always-on during play) ───────────────────────────────────────────
    [Header("HUD")]
    public TextMeshProUGUI scoreText;       // e.g.  "P1  3  |  5  P2"
    public TextMeshProUGUI gamesText;       // e.g.  "Games  1 — 0"
    public TextMeshProUGUI serveText;       // e.g.  "▸ Player 1 serving"

    // ── Status (centre-screen, auto-fades) ────────────────────────────────────
    [Header("Status")]
    public TextMeshProUGUI statusText;      // TIN! / OUT / FAULT / etc.

    // ── Match over panel ──────────────────────────────────────────────────────
    [Header("Match Over")]
    public GameObject      matchOverPanel;
    public TextMeshProUGUI matchOverText;
    public Button          rematchButton;   // Optional — restarts the scene

    // ─────────────────────────────────────────────────────────────────────────
    void Awake()
    {
        Instance = this;

        // Hide play UI at startup
        if (matchOverPanel) matchOverPanel.SetActive(false);
        HideHUD();
    }

    void Start()
    {
        // Wire up buttons
        if (startButton)
            startButton.onClick.AddListener(OnStartClicked);

        if (rematchButton)
            rematchButton.onClick.AddListener(OnRematchClicked);

        // Show start screen (GameManager.Start() is also called, but game logic
        // waits until UIManager signals "go" via OnStartClicked).
        ShowStartPanel(true);
    }

    // ── Start button ──────────────────────────────────────────────────────────
    void OnStartClicked()
    {
        ShowStartPanel(false);
        ShowHUD();
        GameManager.Instance.BeginMatch();   // see note in GameManager below
    }

    // ── Rematch button ────────────────────────────────────────────────────────
    void OnRematchClicked()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    // ── HUD helpers ───────────────────────────────────────────────────────────
    void ShowHUD()
    {
        if (scoreText)     scoreText.gameObject.SetActive(true);
        if (gamesText)     gamesText.gameObject.SetActive(true);
        if (serveText)     serveText.gameObject.SetActive(true);
        if (statusText)    statusText.gameObject.SetActive(true);
    }

    void HideHUD()
    {
        if (scoreText)     scoreText.gameObject.SetActive(false);
        if (gamesText)     gamesText.gameObject.SetActive(false);
        if (serveText)     serveText.gameObject.SetActive(false);
        if (statusText)    { statusText.text = ""; statusText.gameObject.SetActive(false); }
    }

    void ShowStartPanel(bool show)
    {
        if (startPanel) startPanel.SetActive(show);
    }

    // ── Called by GameManager ─────────────────────────────────────────────────
    public void UpdateHUD(int s1, int s2, int g1, int g2, int server)
    {
        if (scoreText) scoreText.text = $"P1  {s1}   |   {s2}  P2";
        if (gamesText) gamesText.text = $"Games   {g1} — {g2}";
        if (serveText) serveText.text = $"▸ Player {server} serving";
    }

    public void SetStatus(string msg)
    {
        if (!statusText) return;
        statusText.text = msg;
        CancelInvoke(nameof(ClearStatus));
        Invoke(nameof(ClearStatus), 2.5f);
    }

    public void ClearStatus()
    {
        if (statusText) statusText.text = "";
    }

    public void ShowMatchOver(int winner)
    {
        if (matchOverPanel) matchOverPanel.SetActive(true);
        if (matchOverText)  matchOverText.text = $"Player {winner} wins the Match!";
    }
}
