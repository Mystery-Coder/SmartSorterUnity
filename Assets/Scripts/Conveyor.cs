using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SortableBlock))]
public class Conveyor : MonoBehaviour
{
    [Tooltip("Block speed along the world X axis.")]
    public float speed = 1.1f;
    [Tooltip("Blocks ask the sorter to pick them at this world X coordinate.")]
    public float pickX = 0.7f;
    [Tooltip("Non-matching blocks are sent to recycling at this world X coordinate.")]
    public float recycleX = 2.8f;
    public SortingController sortingController;
    [HideInInspector] public bool autoMode = true;

    private Rigidbody body;
    private bool stopped;
    private bool pickupRequested;
    private bool sideRoute;
    private Vector3 travelDirection = Vector3.right;
    private float sideBeltEndZ;
    private bool rejectRoute;

    public bool IsSideRoute => sideRoute;

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void FixedUpdate()
    {
        if (stopped)
            return;

        // Blocks must keep moving until the scanner marks them as scanned. The
        // scanner pauses the conveyor while scanning and resumes it afterwards.
        // Stopping unscanned blocks here would leave every newly spawned block
        // permanently stranded before it can reach the scanner trigger.
        body.MovePosition(body.position + travelDirection * speed * Time.fixedDeltaTime);

        if (sideRoute)
        {
            bool reachedBin = travelDirection.z > 0f
                ? transform.position.z >= sideBeltEndZ
                : transform.position.z <= sideBeltEndZ;
            if (reachedBin)
            {
                SortableBlock block = GetComponent<SortableBlock>();
                if (rejectRoute)
                    sortingController?.RegisterRejected(block);
                else
                    sortingController?.RegisterOverflowed(block);
                Stop();
                Destroy(gameObject);
            }
            return;
        }

        if (!pickupRequested && transform.position.x >= pickX)
        {
            pickupRequested = true;
            if (sortingController == null)
            {
                Stop();
            }
            else if (!sortingController.autoMode)
            {
                // Preserve the existing manual workflow: stop at the pick zone.
                Stop();
            }
            else if (sortingController.TryPick(GetComponent<SortableBlock>()))
            {
                Stop();
            }
        }

        if (pickupRequested && transform.position.x >= recycleX)
        {
            sortingController?.RecycleBlock(GetComponent<SortableBlock>());
            Stop();
        }
    }

    public void Stop()
    {
        stopped = true;
    }

    public void Resume()
    {
        stopped = false;
    }

    public void RouteToSide(Vector3 direction, float beltSpeed, float endZ, bool isRejectRoute)
    {
        sideRoute = true;
        rejectRoute = isRejectRoute;
        travelDirection = direction.normalized;
        speed = Mathf.Max(0.01f, beltSpeed);
        sideBeltEndZ = endZ;
        stopped = false;
    }
}
