using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
/// <summary>Routes scanned defective or unneeded blocks to the correct side belt.</summary>
public class DiverterPaddle : MonoBehaviour
{
    [Tooltip("True for the Reject belt; false for the Overflow belt.")]
    public bool rejectBelt;
    [Tooltip("0 = first side belt, 1 = second side belt.")]
    public int sideBeltIndex;
    [Tooltip("Rotation speed of the paddle in degrees per second.")]
    public float rotationSpeed = 180f;
    [Tooltip("Paddle deflection angle in degrees.")]
    public float pushAngle = 55f;
    [Tooltip("Speed of this side belt after a block is diverted.")]
    public float sideBeltSpeed = 1.1f;
    [Tooltip("Signed Z coordinate where this belt reaches its bin.")]
    public float sideBeltEndZ;

    private Quaternion restRotation;
    private bool busy;
    private Rigidbody body;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        restRotation = transform.localRotation;
    }

    private void OnTriggerEnter(Collider other)
    {
        SortableBlock block = other.GetComponent<SortableBlock>();
        BlockInfo info = block != null ? block.GetComponent<BlockInfo>() : null;
        OrderManager orders = FindAnyObjectByType<OrderManager>();
        if (busy || block == null || info == null || !block.scanned || orders == null)
            return;

        // Routing rule, evaluated after scanning:
        // 1) defective blocks go to Reject; 2) otherwise blocks not needed by
        // any open order go to Overflow; 3) needed blocks stay on the main belt.
        bool shouldRoute = rejectBelt ? info.defective : !info.defective && !orders.IsNeeded(info);
        if (!shouldRoute)
            return;

        Conveyor conveyor = block.GetComponent<Conveyor>();
        if (conveyor == null)
            return;

        StartCoroutine(Divert(block, conveyor));
    }

    private IEnumerator Divert(SortableBlock block, Conveyor conveyor)
    {
        busy = true;
        conveyor.Stop();
        Quaternion target = restRotation * Quaternion.Euler(0f, 0f, pushAngle);
        while (Quaternion.Angle(transform.localRotation, target) > 0.5f)
        {
            transform.localRotation = Quaternion.RotateTowards(
                transform.localRotation, target, rotationSpeed * Time.deltaTime);
            yield return null;
        }

        Vector3 direction = sideBeltEndZ >= 0f ? Vector3.forward : Vector3.back;
        conveyor.RouteToSide(direction, sideBeltSpeed, sideBeltEndZ, rejectBelt);

        yield return new WaitForSeconds(0.2f);
        while (Quaternion.Angle(transform.localRotation, restRotation) > 0.5f)
        {
            transform.localRotation = Quaternion.RotateTowards(
                transform.localRotation, restRotation, rotationSpeed * Time.deltaTime);
            yield return null;
        }
        busy = false;
    }
}
