using UnityEngine;

public class ArmCollisionDetector : MonoBehaviour
{
    public SortingController sortingController;

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.GetComponent<TableSurface>() != null || collision.collider.GetComponentInParent<BinZone>() != null)
            sortingController.HandleArmHit();
    }
}
