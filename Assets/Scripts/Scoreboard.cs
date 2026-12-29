using UnityEngine;
using TMPro;

/// <summary>
/// Displays each player's name and score during play, highlighting whose turn it is.
/// Assign one Entry per player. GameManager calls Refresh() whenever something changes.
/// </summary>
public class Scoreboard : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        [Tooltip("Container for this player's name+score (hidden when the player isn't in the game).")]
        public GameObject root;
        public TMP_Text nameText;
        public TMP_Text scoreText;
        [Tooltip("Enabled only when it's this player's turn (2-player mode).")]
        public GameObject activeHighlight;
    }

    public Entry[] entries = new Entry[2];

    public void Refresh(GameSession s)
    {
        if (s == null) return;
        for (int i = 0; i < entries.Length; i++)
        {
            var e = entries[i];
            if (e == null) continue;

            bool inGame = i < s.playerCount;
            if (e.root != null) e.root.SetActive(inGame);
            if (!inGame) continue;

            if (e.nameText != null) e.nameText.text = s.names[i];
            if (e.scoreText != null) e.scoreText.text = s.scores[i].ToString();
            if (e.activeHighlight != null)
                e.activeHighlight.SetActive(s.playerCount > 1 && s.activePlayer == i);
        }
    }
}
