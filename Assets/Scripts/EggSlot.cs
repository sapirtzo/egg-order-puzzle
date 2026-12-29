using UnityEngine;

/// <summary>
/// A fixed position in the egg row. The GameManager spawns one of these per slot
/// and snaps eggs to their world positions. Keep them as empty GameObjects (just a
/// Transform) laid out left-to-right in the scene, or let the GameManager position
/// them automatically.
/// </summary>
public class EggSlot : MonoBehaviour
{
    [Tooltip("Index of this slot in the row, 0 = leftmost.")]
    public int index;

    /// <summary>The egg currently sitting in this slot (null while empty / mid-drag).</summary>
    [HideInInspector] public Egg currentEgg;

    public Vector3 Position => transform.position;
}
