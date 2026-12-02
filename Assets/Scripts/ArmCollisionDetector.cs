using UnityEngine;

public class ArmCollisionDetector : MonoBehaviour
{
    public SortingController sortingController;

    private void OnCollisionEnter(Collision collision)
    {
        if (sortingController != null &&
            (collision.collider.GetComponent<TableSurface>() != null ||
             collision.collider.GetComponentInParent<BinZone>() != null))
            sortingController.HandleArmHit();
    }
}
