using UnityEngine;

/// <summary>
/// A single draggable egg. Needs a SpriteRenderer and a Collider2D (e.g. a
/// BoxCollider2D or CircleCollider2D) on the same GameObject so OnMouseXxx fires.
///
/// Drag handling uses Unity's built-in OnMouseDown / OnMouseDrag / OnMouseUp, which
/// work for both mouse (editor / desktop) and a single touch (mobile) out of the box.
/// The egg follows the pointer while held; on release the GameManager decides which
/// slot it lands in and swaps with whatever was there.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Egg : MonoBehaviour
{
    [Tooltip("Which colour this egg represents. Set by GameManager on spawn.")]
    public int colorId;

    [Tooltip("The slot this egg currently belongs to.")]
    public EggSlot currentSlot;

    [Header("Drag feel")]
    [Tooltip("How fast the egg snaps back to its slot when released.")]
    public float snapSpeed = 18f;
    [Tooltip("Scale multiplier while being dragged, for a little 'pick up' pop.")]
    public float liftScale = 1.12f;

    private SpriteRenderer _sr;
    private GameManager _game;
    private Camera _cam;

    private bool _dragging;
    private Vector3 _pointerOffset;     // grab point offset so the egg doesn't jump to the cursor
    private Vector3 _baseScale;
    private int _baseSortingOrder;
    private bool _snapping;
    private Vector3 _snapTarget;

    public void Init(GameManager game, int colorId, Sprite sprite, EggSlot slot)
    {
        _game = game;
        this.colorId = colorId;
        _sr = GetComponent<SpriteRenderer>();
        _sr.sprite = sprite;
        _baseScale = transform.localScale;
        _baseSortingOrder = _sr.sortingOrder;
        _cam = Camera.main;
        AssignSlot(slot, snap: true);
    }

    /// <summary>Place this egg into a slot and update the slot's back-reference.</summary>
    public void AssignSlot(EggSlot slot, bool snap)
    {
        currentSlot = slot;
        if (slot != null) slot.currentEgg = this;
        if (snap)
        {
            _snapping = false;
            transform.position = slot.Position;
        }
        else if (slot != null)
        {
            _snapping = true;
            _snapTarget = slot.Position;
        }
    }

    private void Update()
    {
        if (_snapping && !_dragging)
        {
            transform.position = Vector3.Lerp(transform.position, _snapTarget, snapSpeed * Time.deltaTime);
            if ((transform.position - _snapTarget).sqrMagnitude < 0.0001f)
            {
                transform.position = _snapTarget;
                _snapping = false;
            }
        }
    }

    // ---- Drag handling (works with mouse + single touch) ----

    private void OnMouseDown()
    {
        if (_game == null || !_game.InputEnabled) return;
        _dragging = true;
        _snapping = false;

        if (SfxPlayer.Instance != null) SfxPlayer.Instance.PlayPickup();

        Vector3 world = PointerWorld();
        _pointerOffset = transform.position - world;

        // Pop to the front and scale up so it reads as "lifted".
        _sr.sortingOrder = _baseSortingOrder + 100;
        transform.localScale = _baseScale * liftScale;
    }

    private void OnMouseDrag()
    {
        if (!_dragging) return;
        Vector3 world = PointerWorld() + _pointerOffset;
        world.z = transform.position.z;
        transform.position = world;
    }

    private void OnMouseUp()
    {
        if (!_dragging) return;
        _dragging = false;

        _sr.sortingOrder = _baseSortingOrder;
        transform.localScale = _baseScale;

        // Hand off to the GameManager to resolve which slot we dropped on.
        _game.OnEggReleased(this);
    }

    private Vector3 PointerWorld()
    {
        Vector3 screen = Input.mousePosition;
        screen.z = Mathf.Abs(_cam.transform.position.z - transform.position.z);
        return _cam.ScreenToWorldPoint(screen);
    }
}
