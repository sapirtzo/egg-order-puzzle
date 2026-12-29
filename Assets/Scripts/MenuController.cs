using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Menu scene controller: choose 1 or 2 players, pick Normal/Hard mode, enter names,
/// then start the game. Wire the player-count buttons to SetOnePlayer()/SetTwoPlayers(),
/// the mode buttons to SetNormalMode()/SetHardMode(), and the play button to Play().
/// The second name field is shown only in 2-player mode. Default mode is Normal.
/// </summary>
public class MenuController : MonoBehaviour
{
    [Header("Name inputs")]
    public TMP_InputField nameInput1;
    public TMP_InputField nameInput2;
    [Tooltip("Container for player 2's name field; shown only when 2 players is selected.")]
    public GameObject player2NameGroup;

    [Tooltip("How far NameInput1 moves when 2 players is selected (added to its normal " +
             "position, which is captured automatically at start). -X is left. It returns to " +
             "the normal position when 1 player is selected.")]
    public Vector2 nameInput1TwoPlayerOffset = new Vector2(-300.0f, 0.0f);

    [Header("Optional selection highlights")]
    public GameObject onePlayerHighlight;
    public GameObject twoPlayerHighlight;

    [Header("Game mode (Normal / Hard)")]
    [Tooltip("Highlight shown when Normal mode is selected.")]
    public GameObject normalModeHighlight;
    [Tooltip("Highlight shown when Hard mode is selected.")]
    public GameObject hardModeHighlight;

    [Tooltip("Name of the gameplay scene to load (must be in Build Settings).")]
    public string gameSceneName = "Game";

    private int _playerCount = 1;
    private bool _hardMode = false;            // default: Normal
    private RectTransform _name1Rect;
    private Vector2 _name1OnePlayerPos;

    private void Start()
    {
        // Remember NameInput1's normal (1-player) position so we can return to it.
        if (nameInput1 != null)
        {
            _name1Rect = nameInput1.GetComponent<RectTransform>();
            if (_name1Rect != null) _name1OnePlayerPos = _name1Rect.anchoredPosition;
        }
        SetPlayers(1);
        SetMode(false);            // default to Normal mode
    }

    public void SetOnePlayer() => SetPlayers(1);
    public void SetTwoPlayers() => SetPlayers(2);

    private void SetPlayers(int count)
    {
        _playerCount = Mathf.Clamp(count, 1, 2);
        if (player2NameGroup != null) player2NameGroup.SetActive(_playerCount == 2);
        if (onePlayerHighlight != null) onePlayerHighlight.SetActive(_playerCount == 1);
        if (twoPlayerHighlight != null) twoPlayerHighlight.SetActive(_playerCount == 2);

        // Move NameInput1 in 2-player mode; return it to its normal spot in 1-player.
        if (_name1Rect != null)
            _name1Rect.anchoredPosition = (_playerCount == 2)
                ? _name1OnePlayerPos + nameInput1TwoPlayerOffset
                : _name1OnePlayerPos;
    }

    // --- Game mode selection (wire the mode buttons' OnClick to these) ---
    public void SetNormalMode() => SetMode(false);
    public void SetHardMode() => SetMode(true);

    private void SetMode(bool hard)
    {
        _hardMode = hard;
        if (normalModeHighlight != null) normalModeHighlight.SetActive(!hard);
        if (hardModeHighlight != null) hardModeHighlight.SetActive(hard);
    }

    public void Play()
    {
        var s = GameSession.GetOrCreate();
        s.StartNewGame(
            _playerCount,
            nameInput1 != null ? nameInput1.text : "",
            nameInput2 != null ? nameInput2.text : "");
        s.hardMode = _hardMode;            // carry the chosen mode into the Game scene
        SceneManager.LoadScene(gameSceneName);
    }
}