using UnityEngine;

/// <summary>
/// Holds the players, their names, scores, and per-player round progress. Persists across
/// scene loads so the Menu scene can configure a game and the Game scene can read it.
/// In 2-player "push your luck" mode the active player keeps playing until a wrong swap,
/// then the turn passes; each player keeps their own score and round progression.
/// </summary>
public class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }

    public int playerCount = 1;
    public string[] names = new string[2] { "Player 1", "Player 2" };
    public int[] scores = new int[2];
    public int roundIndex = 0;              // shared round/difficulty for whoever's turn it is
    public int activePlayer = 0;
    public bool hardMode = false;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>Get the existing session or create a default (single-player) one.</summary>
    public static GameSession GetOrCreate()
    {
        if (Instance == null)
            new GameObject("GameSession").AddComponent<GameSession>();
        return Instance;
    }

    /// <summary>Configure a fresh game from the menu.</summary>
    public void StartNewGame(int count, string name1, string name2)
    {
        playerCount = Mathf.Clamp(count, 1, 2);
        names[0] = string.IsNullOrWhiteSpace(name1) ? "Player 1" : name1.Trim();
        names[1] = string.IsNullOrWhiteSpace(name2) ? "Player 2" : name2.Trim();
        scores[0] = scores[1] = 0;
        roundIndex = 0;
        activePlayer = 0;
    }

    public void SwitchPlayer()
    {
        if (playerCount > 1) activePlayer = 1 - activePlayer;
    }
}
