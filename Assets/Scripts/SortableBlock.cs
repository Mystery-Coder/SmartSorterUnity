using UnityEngine;

public class SortableBlock : MonoBehaviour
{
    public enum BlockColour { Red, Green, Blue }

    public BlockColour blockColour;
    [HideInInspector] public SortingController sortingController;
    [HideInInspector] public Material greenMaterial;
    [HideInInspector] public Material redMaterial;
    [HideInInspector] public PhysicsMaterial bounceMaterial;

    private bool resolved;
    public bool scanned;

    [HideInInspector] public bool orderClaimed;
    [HideInInspector] public int claimedOrderId;
    [HideInInspector] public int claimedOrderLineIndex;

    public bool IsResolved => resolved;

    public void SetColour(BlockColour colour, Material material)
    {
        blockColour = colour;
        Renderer renderer = GetComponent<Renderer>();
        if (renderer != null && material != null)
            renderer.sharedMaterial = material;
        gameObject.name = colour + " Block";
    }

    public void ResolveInBin(BinZone bin)
    {
        if (resolved)
            return;

        resolved = true;
        bool correct = sortingController != null && sortingController.IsCorrectBin(this, bin);
        if (correct)
        {
            sortingController.RegisterSuccessfulSort();
            StartCoroutine(FlashAndDestroy(greenMaterial));
        }
        else
        {
            if (sortingController != null)
                sortingController.RegisterWrongSort();
            StartCoroutine(Flash(redMaterial));
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (resolved || GetComponent<Rigidbody>().isKinematic)
            return;

        BinZone bin = collision.collider.GetComponentInParent<BinZone>();
        if (bin != null)
        {
            ResolveInBin(bin);
        }
        else if (collision.collider.GetComponent<TableSurface>() != null)
        {
            resolved = true;
            if (sortingController != null)
                sortingController.RegisterWrongSort();
            if (bounceMaterial != null)
                collision.collider.material = bounceMaterial;
            StartCoroutine(Flash(redMaterial));
        }
    }

    private System.Collections.IEnumerator FlashAndDestroy(Material material)
    {
        GetComponent<Renderer>().sharedMaterial = material;
        yield return new WaitForSeconds(0.35f);
        Destroy(gameObject);
    }

    private System.Collections.IEnumerator Flash(Material material)
    {
        GetComponent<Renderer>().sharedMaterial = material;
        yield return new WaitForSeconds(0.35f);
    }
}
