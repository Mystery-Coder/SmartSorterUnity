using UnityEngine;

/// <summary>Scans blocks passing through the arch gate before the pick zone.</summary>
public class ScannerGate : MonoBehaviour
{
    [Header("Gate Settings")]
    [Tooltip("World X position of the gate (blocks move +X).")]
    public float gateX = -0.2f;

    [Tooltip("Half-width of the gate in Z (conveyor width).")]
    public float gateHalfWidth = 0.65f;

    [Tooltip("Height range of the arch (bottom Y, top Y).")]
    public float gateBottomY = 2.6f;
    public float gateTopY = 3.6f;

    [Tooltip("How long the scan lasts (seconds).")]
    public float scanDuration = 1.2f;

    [Tooltip("How long the label stays on screen after scan (seconds).")]
    public float labelDuration = 4f;

    [Header("Visuals")]
    public LineRenderer laser;

    // -----------------------------------------------------------------
    // Cached state
    // -----------------------------------------------------------------
    private Transform blockTransform;
    private bool scanning;
    private SortableBlock lastScannedBlock;
    private string lastScannedDesc;
    private bool defectiveFlag;
    private float labelEndTime;

    // -----------------------------------------------------------------
    // Unity loops
    // -----------------------------------------------------------------
    void Awake()
    {
        // Ensure a LineRenderer exists for the laser.
        if (laser == null)
            laser = gameObject.AddComponent<LineRenderer>();

        laser.useWorldSpace = true;
        laser.positionCount = 2;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader != null)
            laser.material = new Material(shader);
        laser.startWidth = 0.02f;
        laser.endWidth = 0.02f;
        laser.enabled = false;
    }

    void OnTriggerEnter(Collider other)
    {
        SortableBlock block = other.GetComponent<SortableBlock>();
        if (block == null || scanning || block.scanned)
            return;

        // Stop the conveyor so the block halts at the gate.
        var conveyor = other.GetComponentInParent<Conveyor>();
        if (conveyor != null)
            conveyor.Stop();

        scanning = true;
        StartCoroutine(ScanBlock(block));
    }

    /// <summary>Coroutine that runs the scan, animates the laser and adds a label.</summary>
    private System.Collections.IEnumerator ScanBlock(SortableBlock block)
    {
        // Cache the conveyor before yielding; the block may be recycled while scanning.
        Conveyor conveyor = block != null ? block.GetComponentInParent<Conveyor>() : null;
        blockTransform = block != null ? block.transform : null;
        BlockInfo info = block != null ? block.GetComponent<BlockInfo>() : null;
        string desc = info != null ? info.Describe() : "UNKNOWN";
        bool defective = info != null && info.defective;

        // Animate the laser sweeping across the gate.
        float t = 0f;
        float duration = Mathf.Max(0.01f, scanDuration);
        laser.enabled = true;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float z = Mathf.Lerp(-gateHalfWidth, gateHalfWidth, t);
            laser.SetPosition(0, new Vector3(gateX, gateBottomY, z));
            laser.SetPosition(1, new Vector3(gateX, gateTopY, z));
            yield return null;
        }

        // Ensure the laser reaches the far end.
        laser.SetPosition(0, new Vector3(gateX, gateBottomY, -gateHalfWidth));
        laser.SetPosition(1, new Vector3(gateX, gateTopY, gateHalfWidth));

        // A block can be recycled or reset while the scan coroutine is waiting.
        if (block == null)
        {
            laser.enabled = false;
            scanning = false;
            yield break;
        }

        // Mark the block as scanned.
        block.scanned = true;

        // Flash the laser colour: green for good, red for defective.
        Color flashColor = defective ? Color.red : Color.green;
        laser.startColor = flashColor;
        laser.endColor = flashColor;

        // Show a floating label above the block for a limited time.
        lastScannedBlock = block;
        lastScannedDesc = desc;
        defectiveFlag = defective;
        labelEndTime = Time.time + labelDuration;

        // Resume the conveyor after a brief pause so the label is visible.
        if (conveyor != null)
        {
            yield return new WaitForSeconds(0.3f);
            if (conveyor != null)
                conveyor.Resume();
        }
        laser.enabled = false;

        scanning = false;
    }

    // -----------------------------------------------------------------
    // Floating label support
    // -----------------------------------------------------------------
    private void OnGUI()
    {
        if (lastScannedBlock == null)
            return;

        if (Time.time >= labelEndTime)
        {
            lastScannedBlock = null;
            lastScannedDesc = null;
            defectiveFlag = false;
            return;
        }

        // Compute screen position.
        Camera camera = Camera.main;
        if (camera == null)
            return;

        Vector3 screenPos = camera.WorldToScreenPoint(lastScannedBlock.transform.position + Vector3.up * 0.5f);
        if (screenPos.z <= 0f)
            return;

        Rect rect = new Rect(screenPos.x - 80f, Screen.height - screenPos.y - 20f, 160f, 36f);

        // Choose colour: red for defective, white otherwise.
        Color savedColor = GUI.color;
        GUI.color = defectiveFlag ? Color.red : Color.white;

        // Draw a box with the block description and optional "DEFECTIVE".
        string labelText = lastScannedDesc + (defectiveFlag ? " (DEFECTIVE)" : "");
        GUI.Box(rect, labelText);

        GUI.color = savedColor;
    }
}