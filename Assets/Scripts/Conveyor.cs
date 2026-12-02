using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SortableBlock))]
public class Conveyor : MonoBehaviour
{
    [Tooltip("Block speed along the world X axis.")]
    public float speed = 1.1f;
    [Tooltip("Blocks ask the sorter to pick them at this world X coordinate.")]
    public float pickX = 0.7f;
    public SortingController sortingController;
    [HideInInspector] public bool autoMode = true;

    private Rigidbody body;
    private bool stopped;
    private bool pickupRequested;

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

        if (GetComponent<SortableBlock>()?.scanned != true)
        {
            Stop();
            return;
        }

        body.MovePosition(body.position + Vector3.right * speed * Time.fixedDeltaTime);
        if (!pickupRequested && transform.position.x >= pickX)
        {
            pickupRequested = true;
            if (sortingController != null && sortingController.autoMode)
                sortingController.TryPick(GetComponent<SortableBlock>());
            Stop();
        }
    }

    public void Stop()
    {
        stopped = true;
    }
}
