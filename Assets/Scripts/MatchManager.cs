using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Keeps score, decides who wins the round and the match, and restarts the scene.
public class MatchManager : MonoBehaviour
{
    public WormTail[] players;
    public BallSpawner spawner;
    public CameraShake cameraShake;
    public MatchUI ui;

    [Min(1)] public int roundsToWin = 3;
    public float nextRoundDelay = 2f;

    // Static because the scene reloads between rounds. Null means a new match.
    static int[] wins;

    bool roundOver;
    bool matchOver;

    // Starts every Play session at 0-0, even with domain reload turned off.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetScore() => wins = null;

    void Awake()
    {
        if (wins == null || wins.Length != players.Length) wins = new int[players.Length];
    }

    void OnEnable()
    {
        foreach (WormTail p in players) p.Died += OnPlayerDied;
    }

    void OnDisable()
    {
        foreach (WormTail p in players)
            if (p) p.Died -= OnPlayerDied;
    }

    void Start()
    {
        ui.ShowScore(players, wins);
    }

    void Update()
    {
        if (!matchOver || Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame) return;
        wins = null;
        LoadRound();
    }

    void OnPlayerDied(WormTail loser)
    {
        if (roundOver) return;
        roundOver = true;

        spawner.enabled = false;
        cameraShake.Shake();

        int winner = players[0] == loser ? 1 : 0;
        players[winner].Invulnerable = true;
        wins[winner]++;
        ui.ShowScore(players, wins);

        string winnerName = players[winner].playerName;
        Color color = players[winner].playerColor;

        if (wins[winner] >= roundsToWin)
        {
            matchOver = true;
            ui.ShowMessage(winnerName.ToUpper() + " WINS!", "Press Space to play again", color);
        }
        else
        {
            ui.ShowMessage(winnerName + " wins the round!", "First to " + roundsToWin, color);
            Invoke(nameof(LoadRound), nextRoundDelay);
        }
    }

    void LoadRound() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);
}
