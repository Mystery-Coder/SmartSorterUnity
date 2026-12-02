using UnityEngine;

/// <summary>
/// Marks a bin trigger. Slot 0-2 are the three rule bins; slot 3 is the reject bin.
/// Both the bin root and its trigger carry the same slot so collision and trigger
/// events resolve the same way.
/// </summary>
public class BinZone : MonoBehaviour
{
    [Tooltip("0-2 = rule bins, 3 = reject.")]
    public int slot;
    public bool reject;

    private void OnTriggerEnter(Collider other)
    {
        SortableBlock block = other.GetComponent<SortableBlock>();
        Rigidbody body = block != null ? block.GetComponent<Rigidbody>() : null;
        if (block != null && body != null && !body.isKinematic)
            block.ResolveInBin(this);
    }
}
