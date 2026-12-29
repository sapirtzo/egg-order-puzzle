using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Global mute toggle. Attach to a UI Button; it wires itself to the Button's onClick.
/// Muting sets AudioListener.volume to 0, so it silences BOTH music and SFX. Optionally
/// assign an Image plus on/off sprites to swap the icon.
/// </summary>
[RequireComponent(typeof(Button))]
public class MuteButton : MonoBehaviour
{
    [Tooltip("Image whose sprite swaps between the two icons (usually this button's Image).")]
    public Image iconImage;
    public Sprite soundOnIcon;
    public Sprite soundOffIcon;

    private bool _muted;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(Toggle);
    }

    private void Start()
    {
        Apply();
    }

    public void Toggle()
    {
        _muted = !_muted;
        Apply();
    }

    private void Apply()
    {
        AudioListener.volume = _muted ? 0f : 1f;
        if (iconImage != null)
            iconImage.sprite = _muted ? soundOffIcon : soundOnIcon;
    }
}
