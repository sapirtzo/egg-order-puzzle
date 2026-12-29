using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The brain of the egg game.
///
/// Mechanic (Mastermind on permutations):
///  - N eggs, each a unique colour.
///  - A random "secret order" is generated for the row.
///  - The player rearranges eggs by dragging one onto another (they swap).
///  - After every swap we count how many eggs sit in their correct position and
///    show "X CORRECT" (without revealing WHICH ones).
///  - When all positions are correct the round is solved and we advance.
///
/// Two display modes (see the revealTarget field):
///  - revealTarget = true : the secret is shown in the bottom row (easy matching).
///  - revealTarget = false: the bottom row shows '?' and the order must be deduced.
///
/// Difficulty: every 'roundsPerLevel' rounds the egg count goes up by one, capped at
/// the number of sprites you provide (each egg is a distinct colour).
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("Eggs")]
    [Tooltip("Prefab with: SpriteRenderer + Collider2D + Egg.cs. The collider lets it be clicked/touched.")]
    public Egg eggPrefab;

    [Tooltip("One sprite per colour. The game uses the first 'eggCount' of these each round, shuffled.")]
    public Sprite[] eggSprites;

    [Header("Layout")]
    [Tooltip("World Y for the playable (top) egg row.")]
    public float rowY = 1.5f;
    [Tooltip("Horizontal spacing between eggs.")]
    public float spacing = 2.2f;

    [Header("Optional: target / reveal row")]
    [Tooltip("Sprite shown in each bottom slot while the answer is hidden (a '?' egg / box).")]
    public Sprite questionSprite;
    [Tooltip("World Y for the bottom row (slots / target). Leave rows separate if you want.")]
    public float targetRowY = -1.5f;
    [Tooltip("If true, spawn a bottom row that shows the target (or '?').")]
    public bool showBottomRow = true;

    [Header("Difficulty progression")]
    [Tooltip("Egg count for the very first level (rounds 1-3 by default).")]
    public int startEggCount = 3;
    [Tooltip("How many rounds share the same egg count before it goes up by one. " +
             "e.g. 3 = rounds 1-3 use startEggCount, 4-6 use +1, 7-9 use +2, ...")]
    public int roundsPerLevel = 3;
    [Tooltip("If true the secret order is shown in the bottom row (easy matching). " +
             "If false the bottom row shows '?' and must be deduced (Mastermind).")]
    public bool revealTarget = false;

    [Header("UI (sprite labels)")]
    public SpriteCounter roundCounter;     // shows "ROUND X"
    public SpriteCounter correctCounter;   // shows "X CORRECT"
    public Color correctColor = new Color(0.3f, 0.85f, 0.3f);
    public Color neutralColor = Color.white;
    [Tooltip("Colour the correct-count flashes on a wrong swap.")]
    public Color failColor = new Color(0.95f, 0.25f, 0.25f);

    [Header("Flow")]
    [Tooltip("Seconds to pause on a solved round before moving on.")]
    public float winPause = 1.2f;
    [Tooltip("Seconds the wrong layout stays on screen before resetting to the round's start.")]
    private float failDelay = 0.0f; // default - no delay
    private bool difficulty = false;

    [Header("Players / scoring")]
    [Tooltip("Shows player names and scores during play.")]
    public Scoreboard scoreboard;

    /// <summary>Eggs ignore input while false (e.g. during round transitions).</summary>
    public bool InputEnabled { get; private set; } = true;

    private GameSession _session;
    private int _roundIndex = 0;
    private readonly List<EggSlot> _slots = new List<EggSlot>();      // top row (player)
    private readonly List<Egg> _eggs = new List<Egg>();              // top row eggs
    private readonly List<EggSlot> _eggStartSlots = new List<EggSlot>(); // each egg's home slot
    private readonly List<SpriteRenderer> _bottomRow = new List<SpriteRenderer>();
    private int[] _secret;   // _secret[i] = colorId that belongs in slot i

    private void Start()
    {
        _session = GameSession.GetOrCreate();   // default single-player if none from menu
        difficulty = _session.hardMode;
        if (scoreboard != null) scoreboard.Refresh(_session);
        BeginActiveRound();
    }

    /// <summary>Start (or resume) the current round for whoever's turn it is.</summary>
    private void BeginActiveRound()
    {
        StartRound(_session.roundIndex);
        if (scoreboard != null) scoreboard.Refresh(_session);
    }

    // ---------------------------------------------------------------- round setup

    /// <summary>
    /// Egg count for the current round. Every 'roundsPerLevel' rounds the count goes up
    /// by one: rounds 1-3 -> startEggCount, 4-6 -> +1, 7-9 -> +2, and so on. Capped at the
    /// number of available sprites (each egg must be a distinct colour).
    /// </summary>
    private int CurrentEggCount()
    {
        int perLevel = Mathf.Max(1, roundsPerLevel);
        int level = _roundIndex / perLevel;          // 0 for rounds 1-3, 1 for 4-6, ...
        int count = startEggCount + level;
        int maxAvail = eggSprites != null ? eggSprites.Length : startEggCount;
        return Mathf.Clamp(count, 2, maxAvail);
    }

    private void StartRound(int index)
    {
        ClearBoard();

        _roundIndex = index;       // keep difficulty/label in sync with this round
        int n = CurrentEggCount();

        if (roundCounter != null) roundCounter.SetValue(index + 1);

        // Pick a colour palette for this round: colour ids 0..n-1.
        List<int> palette = Enumerable.Range(0, n).ToList();

        // Secret order: a shuffled permutation of the palette.
        _secret = palette.OrderBy(_ => Random.value).ToArray();

        // Build slots laid out left-to-right, centred on x = 0.
        float startX = -spacing * (n - 1) / 2f;
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject($"Slot_{i}");
            go.transform.SetParent(transform);
            go.transform.position = new Vector3(startX + i * spacing, rowY, 0f);
            var slot = go.AddComponent<EggSlot>();
            slot.index = i;
            _slots.Add(slot);
        }

        // Player's starting arrangement: a derangement of the secret, so the round
        // always begins at exactly 0 correct.
        int[] startOrder = MakeZeroCorrectStart(_secret);

        for (int i = 0; i < n; i++)
        {
            Egg egg = Instantiate(eggPrefab, transform);
            egg.name = $"Egg_{startOrder[i]}";
            egg.Init(this, startOrder[i], eggSprites[startOrder[i]], _slots[i]);
            _eggs.Add(egg);
            _eggStartSlots.Add(_slots[i]);   // remember where this egg started
        }

        // Bottom row: either the revealed target, or question marks.
        if (showBottomRow)
        {
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject($"Target_{i}");
                go.transform.SetParent(transform);
                go.transform.position = new Vector3(startX + i * spacing, targetRowY, 0f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = revealTarget ? eggSprites[_secret[i]] : questionSprite;
                _bottomRow.Add(sr);
            }
        }

        InputEnabled = true;
        UpdateFeedback();

        // Ramp music intensity with the difficulty level (calm -> energetic).
        if (MusicPlayer.Instance != null)
            MusicPlayer.Instance.SetIntensity(index / Mathf.Max(1, roundsPerLevel));
    }

    private void ClearBoard()
    {
        foreach (var e in _eggs) if (e != null) Destroy(e.gameObject);
        foreach (var s in _slots) if (s != null) Destroy(s.gameObject);
        foreach (var b in _bottomRow) if (b != null) Destroy(b.gameObject);
        _eggs.Clear();
        _slots.Clear();
        _bottomRow.Clear();
        _eggStartSlots.Clear();
    }

    /// <summary>
    /// Return a shuffled order that starts at exactly 0 correct, i.e. a derangement of
    /// the secret: no egg sits in its correct slot. We shuffle until we hit 0 correct,
    /// then fall back to a guaranteed-valid cyclic shift if the random tries run out.
    /// </summary>
    private int[] MakeZeroCorrectStart(int[] secret)
    {
        int n = secret.Length;
        int[] order;
        int guard = 0;
        do
        {
            order = secret.OrderBy(_ => Random.value).ToArray();
            guard++;
        }
        while (CountCorrect(order) != 0 && guard < 200);

        // Fallback: a cyclic shift by 1 is always a derangement for n >= 2
        // (order[i] = secret[i+1]), so it guarantees 0 correct.
        if (CountCorrect(order) != 0)
        {
            order = new int[n];
            for (int i = 0; i < n; i++)
                order[i] = secret[(i + 1) % n];
        }
        return order;
    }

    // ---------------------------------------------------------------- drag resolution

    /// <summary>
    /// Called by an Egg when the player lets go. We find the slot nearest the egg's
    /// drop position and swap with whatever egg currently lives there.
    /// </summary>
    public void OnEggReleased(Egg dragged)
    {
        EggSlot from = dragged.currentSlot;
        EggSlot target = NearestSlot(dragged.transform.position);

        if (target == null || target == from)
        {
            // Dropped on itself / nowhere useful: snap back.
            dragged.AssignSlot(from, snap: false);
            return;
        }

        Egg other = target.currentEgg;

        // Correct count BEFORE the swap, so we can tell if this swap made things worse.
        int before = CountCorrect(CurrentOrder());

        // Swap the two eggs between their slots.
        dragged.AssignSlot(target, snap: false);
        if (other != null) other.AssignSlot(from, snap: false);
        else from.currentEgg = null; // shouldn't happen in a full row, but stay safe

        UpdateFeedback();
        if (SfxPlayer.Instance != null) SfxPlayer.Instance.PlaySwap();

        int after = CountCorrect(CurrentOrder());

        if (after == _slots.Count)
        {
            StartCoroutine(WinRound());           // all correct -> round solved
        }
        else if (difficulty)
        {
            if (after < before || after == 0 || after == before)
            {
                StartCoroutine(FailAndReset());
            }
        }
        else if (after < before || after == 0)
        {
            // Wrong swap: the count went down, or it's still 0 correct (e.g. 0 -> 0).
            StartCoroutine(FailAndReset());
        }
        // otherwise (improved, or held steady at >= 1) the player keeps swapping.
    }

    /// <summary>
    /// A wrong swap lowered the correct count (or held at 0). Freeze input (without freezing
    /// the game), show the bad layout for 'failDelay' seconds, then reset the eggs to the
    /// positions they started this round in. In 2-player mode the turn then passes to the
    /// other player, who continues on that same reset board.
    /// </summary>
    private IEnumerator FailAndReset()
    {
        InputEnabled = false;

        // Cue the failure: buzz + red flash on the correct-count so it reads clearly.
        if (SfxPlayer.Instance != null) SfxPlayer.Instance.PlayFail();
        if (correctCounter != null) correctCounter.Flash(failColor);

        int perLevel = Mathf.Max(1, roundsPerLevel);
        failDelay = _roundIndex / (3*perLevel);

        yield return new WaitForSeconds(failDelay);

        // Reset every egg to its starting slot (animated) — same in both modes.
        for (int i = 0; i < _eggs.Count; i++)
            if (_eggs[i] != null && i < _eggStartSlots.Count)
                _eggs[i].AssignSlot(_eggStartSlots[i], snap: false);
        UpdateFeedback();

        // In 2-player, a wrong swap ends your turn: hand the same reset board to the other player.
        if (_session.playerCount > 1)
        {
            _session.SwitchPlayer();
            if (scoreboard != null) scoreboard.Refresh(_session);
        }

        InputEnabled = true;
    }

    private EggSlot NearestSlot(Vector3 pos)
    {
        EggSlot best = null;
        float bestDist = float.MaxValue;
        foreach (var s in _slots)
        {
            float d = (s.Position - pos).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = s; }
        }
        return best;
    }

    // ---------------------------------------------------------------- feedback / win

    /// <summary>The colour ids currently sitting in each slot, left-to-right.</summary>
    private int[] CurrentOrder()
    {
        int[] order = new int[_slots.Count];
        foreach (var slot in _slots)
            order[slot.index] = slot.currentEgg != null ? slot.currentEgg.colorId : -1;
        return order;
    }

    private int CountCorrect(int[] order)
    {
        int correct = 0;
        for (int i = 0; i < order.Length; i++)
            if (order[i] == _secret[i]) correct++;
        return correct;
    }

    private void UpdateFeedback()
    {
        if (correctCounter == null) return;
        int correct = CountCorrect(CurrentOrder());
        correctCounter.SetValue(correct);
        correctCounter.SetColor(correct == _slots.Count ? correctColor : neutralColor);
    }

    private IEnumerator WinRound()
    {
        InputEnabled = false;
        if (SfxPlayer.Instance != null) SfxPlayer.Instance.PlayWin();

        // Award points equal to this round's egg count, to the active player.
        int points = _slots.Count;
        _session.scores[_session.activePlayer] += points;
        if (scoreboard != null) scoreboard.Refresh(_session);

        // Reveal the (now matching) bottom row if it was hidden.
        if (showBottomRow)
            for (int i = 0; i < _bottomRow.Count; i++)
                _bottomRow[i].sprite = eggSprites[_secret[i]];

        yield return new WaitForSeconds(winPause);

        // Advance the shared round; the same player keeps the turn (push your luck).
        _session.roundIndex++;
        BeginActiveRound();
    }

    public void SetDifficulty(bool d)
    {
        difficulty = d;
    }
}
