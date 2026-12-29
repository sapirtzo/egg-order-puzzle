using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds a label like "ROUND 12" or "3 CORRECT" out of glyph sprites and rebuilds it
/// whenever the value changes. Attach to an empty GameObject; the glyphs are spawned as
/// child SpriteRenderers and laid out horizontally, centred on this object's position.
///
/// Assign the 0-9 digit sprites (in order) and, optionally, a word sprite. Choose whether
/// the word comes before or after the number. Use SetValue() to update and SetColor()
/// to tint (e.g. green when the round is solved).
/// </summary>
public class SpriteCounter : MonoBehaviour
{
    public enum Layout { WordThenNumber, NumberThenWord }

    [Header("Glyphs")]
    [Tooltip("Digit sprites in order: element 0 = '0', element 9 = '9'.")]
    public Sprite[] digits = new Sprite[10];
    [Tooltip("Optional word sprite, e.g. ROUND or CORRECT. Leave empty for digits only.")]
    public Sprite wordSprite;
    public Layout layout = Layout.NumberThenWord;

    [Header("Look & layout")]
    [Tooltip("World height of each glyph. Width follows each sprite's aspect ratio.")]
    public float glyphHeight = 1.2f;
    [Tooltip("Gap between adjacent digits (world units).")]
    public float digitSpacing = 0.06f;
    [Tooltip("Gap between the number and the word (world units).")]
    public float wordGap = 0.22f;
    public Color color = Color.white;

    [Header("Sorting")]
    public string sortingLayer = "Default";
    public int sortingOrder = 50;

    private readonly List<SpriteRenderer> _spawned = new List<SpriteRenderer>();
    private int _value = -1;
    private Vector3 _baseScale = Vector3.one;
    private Coroutine _flashCo;

    private void Awake()
    {
        _baseScale = transform.localScale;
    }

    /// <summary>Set the displayed number and rebuild the label.</summary>
    public void SetValue(int value)
    {
        _value = value;
        Rebuild();
    }

    /// <summary>Tint all glyphs (e.g. white normally, green when solved).</summary>
    public void SetColor(Color c)
    {
        color = c;
        foreach (var sr in _spawned) if (sr != null) sr.color = c;
    }

    /// <summary>
    /// Briefly blink the label a colour (e.g. red on a wrong swap) with a small scale pop,
    /// then settle back to the current base colour. Safe to call repeatedly.
    /// </summary>
    public void Flash(Color flashColor, int blinks = 3, float duration = 0.6f, float pulseScale = 1.15f)
    {
        if (_flashCo != null) StopCoroutine(_flashCo);
        _flashCo = StartCoroutine(FlashRoutine(flashColor, blinks, duration, pulseScale));
    }

    private IEnumerator FlashRoutine(Color flashColor, int blinks, float duration, float pulseScale)
    {
        blinks = Mathf.Max(1, blinks);
        float per = duration / blinks;
        for (int b = 0; b < blinks; b++)
        {
            foreach (var sr in _spawned) if (sr != null) sr.color = flashColor;
            transform.localScale = _baseScale * pulseScale;

            float t = 0f;
            while (t < per)
            {
                t += Time.deltaTime;
                float k = t / per;
                Color c = Color.Lerp(flashColor, color, k);
                foreach (var sr in _spawned) if (sr != null) sr.color = c;
                transform.localScale = Vector3.Lerp(_baseScale * pulseScale, _baseScale, k);
                yield return null;
            }
        }
        foreach (var sr in _spawned) if (sr != null) sr.color = color;
        transform.localScale = _baseScale;
        _flashCo = null;
    }

    private float WorldHeight(Sprite s) => s.rect.height / s.pixelsPerUnit;
    private float WorldWidthAtTarget(Sprite s) => glyphHeight * (s.rect.width / s.rect.height);

    private void Rebuild()
    {
        foreach (var sr in _spawned) if (sr != null) Destroy(sr.gameObject);
        _spawned.Clear();

        if (_value < 0 || digits == null || digits.Length < 10) return;

        // Ordered sprite sequence.
        var seq = new List<Sprite>();
        if (layout == Layout.WordThenNumber && wordSprite != null) seq.Add(wordSprite);
        foreach (char ch in Mathf.Abs(_value).ToString())
            if (digits[ch - '0'] != null) seq.Add(digits[ch - '0']);
        if (layout == Layout.NumberThenWord && wordSprite != null) seq.Add(wordSprite);
        if (seq.Count == 0) return;

        // Pre-compute widths and the gap before each item.
        float total = 0f;
        var widths = new float[seq.Count];
        for (int i = 0; i < seq.Count; i++)
        {
            widths[i] = WorldWidthAtTarget(seq[i]);
            total += widths[i];
            if (i > 0)
            {
                bool wordBoundary = seq[i] == wordSprite || seq[i - 1] == wordSprite;
                total += wordBoundary ? wordGap : digitSpacing;
            }
        }

        // Lay out left-to-right, centred on local x = 0.
        float x = -total / 2f;
        for (int i = 0; i < seq.Count; i++)
        {
            if (i > 0)
            {
                bool wordBoundary = seq[i] == wordSprite || seq[i - 1] == wordSprite;
                x += wordBoundary ? wordGap : digitSpacing;
            }

            var go = new GameObject(seq[i] == wordSprite ? "word" : "digit");
            go.transform.SetParent(transform, false);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = seq[i];
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            if (!string.IsNullOrEmpty(sortingLayer)) sr.sortingLayerName = sortingLayer;

            float scale = glyphHeight / WorldHeight(seq[i]);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            go.transform.localPosition = new Vector3(x + widths[i] / 2f, 0f, 0f);

            x += widths[i];
            _spawned.Add(sr);
        }
    }
}
