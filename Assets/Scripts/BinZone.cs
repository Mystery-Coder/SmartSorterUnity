using UnityEngine;

public class BinZone : MonoBehaviour
{
    public SortableBlock.BlockColour blockColour;

    private void OnTriggerEnter(Collider other)
    {
        SortableBlock block = other.GetComponent<SortableBlock>();
        if (block != null && !block.GetComponent<Rigidbody>().isKinematic)
            block.ResolveInBin(this);
    }
}
