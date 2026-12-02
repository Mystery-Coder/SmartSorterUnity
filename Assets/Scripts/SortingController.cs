using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SortingController : MonoBehaviour
{
    public RobotArm robotArm;
    public RuleManager ruleManager;
    public OrderManager orderManager;
    public Transform redBin;
    public Transform greenBin;
    public Transform blueBin;
    public Material robotMetalMaterial;
    public Material alertRedMaterial;
    public float pauseBetweenPoses = 0.25f;
    [HideInInspector] public bool autoMode = true;

    private bool busy;
    private bool recovering;
    private int successfulSorts;
    private int wrongSorts;
    private int armHits;
    private int rejected;
    private int overflowed;
    private readonly Queue<SortableBlock> waitingBlocks = new();
    private SortableBlock heldBlock;
    private SortableBlock activeBlock;
    private FactorySettings factorySettings;

    private void Awake()
    {
        if (orderManager == null)
            orderManager = FindAnyObjectByType<OrderManager>();
        factorySettings = FindAnyObjectByType<FactorySettings>();
    }

    private void Update()
    {
        if (factorySettings == null)
            factorySettings = FindAnyObjectByType<FactorySettings>();
        if (factorySettings == null || autoMode == factorySettings.autoMode)
            return;

        autoMode = factorySettings.autoMode;
        if (autoMode)
            EnterAutoMode();
        else
            CancelAutoCycle();
    }

    public bool IsHoldingBlock => heldBlock != null;
    public int DivertedCount => rejected + overflowed;

    // The gripper pivot sits above the finger tips; this keeps the block centred between them.
    private static readonly Vector3 GraspOffset = new Vector3(0f, -0.08f, 0f);
    private const float BinFloorTop = 0.2f;
    private const float LowerIntoBinDuration = 0.3f;

    public bool TryPick(SortableBlock block)
    {
        if (block == null || robotArm == null || robotArm.gripper == null || !autoMode)
            return false;

        if (orderManager != null && !orderManager.TryClaimBlock(block))
            return false;

        if (busy)
        {
            if (!waitingBlocks.Contains(block))
                waitingBlocks.Enqueue(block);
            return true;
        }

        StartCoroutine(PickAndSort(block));
        return true;
    }

    private void StartNextBlock()
    {
        while (waitingBlocks.Count > 0)
        {
            SortableBlock next = waitingBlocks.Dequeue();
            if (next != null)
            {
                StartCoroutine(PickAndSort(next));
                return;
            }
        }
    }

    private IEnumerator PickAndSort(SortableBlock block)
    {
        activeBlock = block;
        busy = true;
        yield return MoveTo(RobotArm.Pose.AboveBelt);
        yield return MoveTo(RobotArm.Pose.PickBlock);

        Rigidbody body = block.GetComponent<Rigidbody>();
        if (body == null)
        {
            busy = false;
            activeBlock = null;
            StartNextBlock();
            yield break;
        }

        body.isKinematic = true;
        // Interpolation makes a kinematic body render one physics step behind its parent,
        // which is what pulled the carried block away from the gripper.
        body.interpolation = RigidbodyInterpolation.None;
        yield return CloseGripperToBlock(block);
        AttachBlock(block);

        BlockInfo info = block.GetComponent<BlockInfo>();
        if (info == null)
        {
            // Safety net for hand-placed blocks: give them default attributes.
            info = block.gameObject.AddComponent<BlockInfo>();
            info.blockColor = (BlockInfo.BlockColor)(int)block.blockColour;
            info.shape = BlockInfo.Shape.Cube;
            info.blockSize = BlockInfo.BlockSize.Medium;
        }

        BinZone targetZone = ruleManager != null ? ruleManager.GetTargetBin(info) : null;
        if (targetZone == null)
        {
            Transform fallback = BinFor(block.blockColour);
            if (fallback != null)
                targetZone = fallback.GetComponent<BinZone>();
        }
        if (targetZone == null)
        {
            DetachBlock(block, true);
            busy = false;
            activeBlock = null;
            StartNextBlock();
            yield break;
        }

        Transform targetBin = targetZone.transform;
        yield return MoveTo(BinPose(targetZone));
        yield return MoveTo(RobotArm.Pose.Drop);

        DetachBlock(block, false);
        block.transform.rotation = Quaternion.identity;
        // Lower the block into the bin instead of teleporting it down.
        float halfHeight = block.transform.lossyScale.y * 0.5f;
        Vector3 binRest = targetBin.position + Vector3.up * (BinFloorTop + halfHeight);
        yield return LowerIntoBin(block, binRest);

        // Settle the automatic pick in the chosen bin before the arm returns.
        // Manual/wrong placements still use the physics collision reaction.
        body.isKinematic = true;
        body.useGravity = false;
        block.ResolveInBin(targetZone);
        if (orderManager != null)
            orderManager.RegisterDelivered(block);
        yield return MoveTo(RobotArm.Pose.Home);
        busy = false;
        activeBlock = null;
        StartNextBlock();
    }

    private IEnumerator MoveTo(RobotArm.Pose pose)
    {
        robotArm.SetPose(pose);
        while (!robotArm.IsAtTarget())
            yield return null;
        yield return new WaitForSeconds(pauseBetweenPoses);
    }

    private IEnumerator CloseGripperToBlock(SortableBlock block)
    {
        Vector3 startPosition = block.transform.position;
        Quaternion startRotation = block.transform.rotation;
        const float grabDuration = 0.18f;
        for (float t = 0f; t < grabDuration; t += Time.deltaTime)
        {
            float progress = t / grabDuration;
            // Re-read the gripper every frame so a moving manual arm still grabs cleanly.
            block.transform.position = Vector3.Lerp(startPosition, robotArm.gripper.TransformPoint(GraspOffset), progress);
            block.transform.rotation = Quaternion.Slerp(startRotation, robotArm.gripper.rotation, progress);
            yield return null;
        }
        block.transform.position = robotArm.gripper.TransformPoint(GraspOffset);
        block.transform.rotation = robotArm.gripper.rotation;
    }

    private void AttachBlock(SortableBlock block)
    {
        Rigidbody body = block.GetComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.None;
        Conveyor conveyor = block.GetComponent<Conveyor>();
        if (conveyor != null)
            conveyor.Stop();
        block.transform.SetParent(robotArm.gripper, true);
        block.transform.localPosition = GraspOffset;
        block.transform.localRotation = Quaternion.identity;
        heldBlock = block;
    }

    private void DetachBlock(SortableBlock block, bool enablePhysics)
    {
        if (block == null)
            return;

        block.transform.SetParent(null, true);
        if (heldBlock == block)
            heldBlock = null;
        if (enablePhysics)
            EnablePhysics(block);
    }

    private void EnablePhysics(SortableBlock block)
    {
        Rigidbody body = block.GetComponent<Rigidbody>();
        // The gripper moved the transform while the body was kinematic, so the body's
        // internal position is stale. Copy the transform into the body before releasing.
        Vector3 worldPosition = block.transform.position;
        Quaternion worldRotation = block.transform.rotation;
        body.isKinematic = false;
        body.position = worldPosition;
        body.rotation = worldRotation;
        body.useGravity = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.WakeUp();
        Physics.SyncTransforms();

        // This scene runs with zero global gravity, so give released blocks their own fall.
        if (Physics.gravity.sqrMagnitude < 0.01f)
        {
            ConstantForce fall = block.GetComponent<ConstantForce>();
            if (fall == null)
                fall = block.gameObject.AddComponent<ConstantForce>();
            fall.force = Vector3.down * 9.81f * body.mass;
        }

        // Wide blocks rest on the finger tips; let the block fall clear of the arm first.
        Collider blockCollider = block.GetComponent<Collider>();
        if (blockCollider != null)
        {
            foreach (Collider armCollider in robotArm.GetComponentsInChildren<Collider>())
                if (armCollider != null)
                    Physics.IgnoreCollision(blockCollider, armCollider, true);
            StartCoroutine(RestoreArmCollisions(block, blockCollider));
        }
    }

    private IEnumerator RestoreArmCollisions(SortableBlock block, Collider blockCollider)
    {
        yield return new WaitForSeconds(0.5f);
        if (block == null || blockCollider == null)
            yield break;

        foreach (Collider armCollider in robotArm.GetComponentsInChildren<Collider>())
            if (armCollider != null)
                Physics.IgnoreCollision(blockCollider, armCollider, false);
    }

    /// <summary>Grabs the closest free block within reach of the gripper (manual mode).</summary>
    public bool TryGrabNearest(float range = 0.65f)
    {
        if (heldBlock != null || busy)
            return false;

        Vector3 graspPoint = robotArm.gripper.TransformPoint(GraspOffset);
        SortableBlock nearest = null;
        float bestSqr = range * range;
        foreach (SortableBlock block in UnityEngine.Object.FindObjectsByType<SortableBlock>()) // Unity 6 overload
        {
            if (block == null || block.IsResolved)
                continue;

            float sqr = (block.transform.position - graspPoint).sqrMagnitude;
            if (sqr < bestSqr)
            {
                bestSqr = sqr;
                nearest = block;
            }
        }

        if (nearest == null)
            return false;

        AttachBlock(nearest);
        return true;
    }

    /// <summary>Releases the held block so physics and the bin/table reactions take over.</summary>
    public void ReleaseHeld()
    {
        if (heldBlock == null)
            return;

        DetachBlock(heldBlock, true);
    }

    /// <summary>Stops the automatic cycle without moving the arm (used when entering manual mode).</summary>
    public void CancelAutoCycle()
    {
        StopAllCoroutines();
        waitingBlocks.Clear();
        busy = false;
        if (heldBlock != null)
            DetachBlock(heldBlock, true);
        else if (activeBlock != null)
            EnablePhysics(activeBlock);
        activeBlock = null;
    }

    /// <summary>Prepares the arm for automatic sorting after manual control.</summary>
    public void EnterAutoMode()
    {
        if (heldBlock != null)
            DetachBlock(heldBlock, true);
        robotArm.SetPose(RobotArm.Pose.Home);
    }

    private IEnumerator LowerIntoBin(SortableBlock block, Vector3 target)
    {
        Vector3 start = block.transform.position;
        for (float t = 0f; t < LowerIntoBinDuration; t += Time.deltaTime)
        {
            block.transform.position = Vector3.Lerp(start, target, t / LowerIntoBinDuration);
            yield return null;
        }
        block.transform.position = target;
    }

    private RobotArm.Pose BinPose(BinZone zone)
    {
        if (zone == null)
            return RobotArm.Pose.AboveRedBin;

        return zone.slot switch
        {
            0 => RobotArm.Pose.AboveRedBin,
            1 => RobotArm.Pose.AboveGreenBin,
            2 => RobotArm.Pose.AboveBlueBin,
            _ => RobotArm.Pose.AboveRejectBin
        };
    }

    private Transform BinFor(SortableBlock.BlockColour colour)
    {
        return colour == SortableBlock.BlockColour.Red ? redBin
            : colour == SortableBlock.BlockColour.Green ? greenBin
            : blueBin;
    }

    public void RegisterSuccessfulSort() => successfulSorts++;
    public void RegisterWrongSort() => wrongSorts++;
    public void RegisterRejected(SortableBlock block) => rejected++;
    public void RegisterOverflowed(SortableBlock block) => overflowed++;

    public void RecycleBlock(SortableBlock block)
    {
        if (block == null || block.IsResolved)
            return;
        if (orderManager != null)
            orderManager.RegisterRecycled(block);
        Destroy(block.gameObject);
    }

    /// <summary>True when this bin is the one the active rule chose for the block.</summary>
    public bool IsCorrectBin(SortableBlock block, BinZone bin)
    {
        if (block == null || bin == null)
            return false;

        BlockInfo info = block.GetComponent<BlockInfo>();
        if (ruleManager == null || info == null)
            return !bin.reject && bin.slot == (int)block.blockColour;

        BinZone target = ruleManager.GetTargetBin(info);
        return target != null && target.slot == bin.slot && target.reject == bin.reject;
    }

    public void ResetSorting()
    {
        StopAllCoroutines();
        if (heldBlock != null)
            DetachBlock(heldBlock, true);
        activeBlock = null;
        waitingBlocks.Clear();
        busy = false;
        successfulSorts = 0;
        wrongSorts = 0;
        armHits = 0;
        rejected = 0;
        overflowed = 0;
        if (orderManager != null)
            orderManager.ResetOrders();
        robotArm.motionEnabled = true;
        robotArm.SetPose(RobotArm.Pose.Home);
    }

    public void HandleArmHit()
    {
        if (recovering)
            return;

        armHits++;
        StopAllCoroutines();
        waitingBlocks.Clear();
        StartCoroutine(ReturnHomeAfterHit());
    }

    private IEnumerator ReturnHomeAfterHit()
    {
        recovering = true;
        busy = false;
        robotArm.motionEnabled = false;
        SetGripperMaterial(alertRedMaterial);
        yield return new WaitForSeconds(1f);
        SetGripperMaterial(robotMetalMaterial);
        robotArm.motionEnabled = true;
        robotArm.SetPose(RobotArm.Pose.Home);
        recovering = false;
    }

    private void SetGripperMaterial(Material material)
    {
        foreach (Renderer renderer in robotArm.gripper.GetComponentsInChildren<Renderer>())
            renderer.sharedMaterial = material;
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(Screen.width - 250f, 12f, 238f, 138f), "Sorting Statistics");
        GUI.Label(new Rect(Screen.width - 235f, 40f, 215f, 20f), "Successful sorts: " + successfulSorts);
        GUI.Label(new Rect(Screen.width - 235f, 60f, 215f, 20f), "Wrong sorts: " + wrongSorts);
        GUI.Label(new Rect(Screen.width - 235f, 80f, 215f, 20f), "Rejected: " + rejected);
        GUI.Label(new Rect(Screen.width - 235f, 100f, 215f, 20f), "Overflowed: " + overflowed);
        GUI.Label(new Rect(Screen.width - 235f, 120f, 215f, 20f), "Arm hits: " + armHits);
    }
}
