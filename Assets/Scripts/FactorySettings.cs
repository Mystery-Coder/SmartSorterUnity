using UnityEngine;

public class FactorySettings : MonoBehaviour
{
    [Header("Arm")]
    [Range(20f, 180f), Tooltip("Joint rotation speed in degrees per second.")]
    public float jointRotationSpeed = 90f;
    [Range(1f, 3f), Tooltip("Shoulder-to-elbow link length.")]
    public float upperLinkLength = 2.2f;
    [Range(1f, 3f), Tooltip("Elbow-to-wrist link length.")]
    public float lowerLinkLength = 1.84f;
    [Range(0.4f, 1.2f), Tooltip("Visual scale of the two-finger gripper.")]
    public float gripperSize = 1f;

    [Header("Conveyor And Blocks")]
    [Range(0.2f, 3f), Tooltip("Conveyor translation speed.")]
    public float conveyorSpeed = 1.1f;
    [Range(1f, 8f), Tooltip("Seconds between spawned blocks.")]
    public float spawnInterval = 3f;
    [Range(0.25f, 0.8f), Tooltip("Uniform spawned cube size.")]
    public float blockSize = 0.45f;
    [Range(1, 10), Tooltip("Maximum active blocks.")]
    public int maxBlocks = 4;

    [Header("Block Attributes")]
    [Range(0f, 10f), Tooltip("Relative chance of spawning a cube.")]
    public float cubeWeight = 1f;
    [Range(0f, 10f), Tooltip("Relative chance of spawning a sphere.")]
    public float sphereWeight = 1f;
    [Range(0f, 10f), Tooltip("Relative chance of spawning a cylinder.")]
    public float cylinderWeight = 1f;
    [Range(0f, 10f), Tooltip("Relative chance of spawning a red block.")]
    public float redWeight = 1f;
    [Range(0f, 10f), Tooltip("Relative chance of spawning a green block.")]
    public float greenWeight = 1f;
    [Range(0f, 10f), Tooltip("Relative chance of spawning a blue block.")]
    public float blueWeight = 1f;
    [Range(0f, 10f), Tooltip("Relative chance of spawning a small block.")]
    public float smallWeight = 1f;
    [Range(0f, 10f), Tooltip("Relative chance of spawning a medium block.")]
    public float mediumWeight = 1f;
    [Range(0f, 10f), Tooltip("Relative chance of spawning a large block.")]
    public float largeWeight = 1f;
    [Range(0.3f, 2f), Tooltip("Scale multiplier applied to a small block.")]
    public float smallScale = 0.6f;
    [Range(0.3f, 2f), Tooltip("Scale multiplier applied to a medium block.")]
    public float mediumScale = 1f;
    [Range(0.3f, 2f), Tooltip("Scale multiplier applied to a large block.")]
    public float largeScale = 1.4f;
    [Range(0f, 50f), Tooltip("Percentage of spawned blocks that are defective.")]
    public float defectivePercent = 10f;

    [Header("Physics")]
    [Range(0f, 1f), Tooltip("Bounce used by wrong collision reactions.")]
    public float bounciness = 0.55f;
    [Range(0f, 1f), Tooltip("Friction used by wrong collision reactions.")]
    public float friction = 0.4f;
    [Range(0f, 2f), Tooltip("Global gravity multiplier for released blocks.")]
    public float gravityScale = 1f;

    [Header("Cycle")]
    [Tooltip("When off, the arm stops automatic sorting; the belt keeps feeding blocks for manual control.")]
    public bool autoMode = true;
    [Range(0f, 2f), Tooltip("Pause after each arm pose.")]
    public float pauseBetweenPickCycles = 0.25f;

    [Header("Customer Orders")]
    [Range(1, 3), Tooltip("Number of different lines generated in each customer order.")]
    public int orderSize = 2;
    [Range(1, 5), Tooltip("Number of open customer orders maintained at once.")]
    public int orderCount = 3;
    [Range(15f, 120f), Tooltip("Seconds before an open customer order becomes late and fails.")]
    public float orderTimeLimit = 45f;

    [Header("Side Belt Routing")]
    [Range(0.2f, 3f), Tooltip("Speed of the Reject belt after a diverter routes a block.")]
    public float rejectBeltSpeed = 1.1f;
    [Range(0.2f, 3f), Tooltip("Speed of the Overflow belt after a diverter routes a block.")]
    public float overflowBeltSpeed = 1.1f;
    [Range(30f, 360f), Tooltip("Diverter paddle rotation speed in degrees per second.")]
    public float diverterRotationSpeed = 180f;
    [Range(15f, 80f), Tooltip("Diverter paddle deflection angle in degrees.")]
    public float diverterPushAngle = 55f;


    public RobotArm robotArm;
    public BlockSpawner blockSpawner;
    public SortingController sortingController;
    public OrderManager orderManager;
    public PhysicsMaterial bounceMaterial;

    private Vector3 originalGravity;
    private bool lastAutoMode = true;

    private void Awake()
    {
        originalGravity = Physics.gravity;
        Apply();
    }

    private void Update()
    {
        // Keep inspector and runtime slider changes live while the factory runs.
        Apply();
    }

    public void Apply()
    {
        if (robotArm == null || blockSpawner == null || sortingController == null)
            return;

        robotArm.jointRotationSpeed = jointRotationSpeed;
        robotArm.elbow.localPosition = new Vector3(0f, upperLinkLength, 0f);
        robotArm.wrist.localPosition = new Vector3(0f, lowerLinkLength, 0f);
        robotArm.gripper.localScale = Vector3.one * gripperSize;

        blockSpawner.spawnInterval = spawnInterval;
        blockSpawner.maxBlocks = maxBlocks;
        blockSpawner.blockSize = blockSize;
        blockSpawner.cubeWeight = cubeWeight;
        blockSpawner.sphereWeight = sphereWeight;
        blockSpawner.cylinderWeight = cylinderWeight;
        blockSpawner.redWeight = redWeight;
        blockSpawner.greenWeight = greenWeight;
        blockSpawner.blueWeight = blueWeight;
        blockSpawner.smallWeight = smallWeight;
        blockSpawner.mediumWeight = mediumWeight;
        blockSpawner.largeWeight = largeWeight;
        blockSpawner.smallScale = smallScale;
        blockSpawner.mediumScale = mediumScale;
        blockSpawner.largeScale = largeScale;
        blockSpawner.defectivePercent = defectivePercent;
        blockSpawner.autoMode = true;
        sortingController.pauseBetweenPoses = pauseBetweenPickCycles;
        sortingController.autoMode = autoMode;
        if (orderManager == null)
            orderManager = FindAnyObjectByType<OrderManager>();
        if (orderManager != null)
        {
            sortingController.orderManager = orderManager;
            orderManager.ApplySettings(this);
        }
        if (lastAutoMode && !autoMode)
            sortingController.CancelAutoCycle();
        else if (!lastAutoMode && autoMode)
            sortingController.EnterAutoMode();
        lastAutoMode = autoMode;
        foreach (Conveyor conveyor in FindObjectsByType<Conveyor>())
        {
            if (!conveyor.IsSideRoute)
                conveyor.speed = conveyorSpeed;
            conveyor.autoMode = true;
        }
        foreach (DiverterPaddle paddle in FindObjectsByType<DiverterPaddle>())
        {
            paddle.sideBeltSpeed = paddle.rejectBelt ? rejectBeltSpeed : overflowBeltSpeed;
            paddle.rotationSpeed = diverterRotationSpeed;
            paddle.pushAngle = diverterPushAngle;
        }

        if (bounceMaterial != null)
        {
            bounceMaterial.bounciness = bounciness;
            bounceMaterial.dynamicFriction = friction;
            bounceMaterial.staticFriction = friction;
        }

        // Apply these last so live UI/Inspector changes cannot be overwritten.
        sortingController.autoMode = autoMode;
        foreach (Conveyor conveyor in FindObjectsByType<Conveyor>())
            if (!conveyor.IsSideRoute)
                conveyor.speed = conveyorSpeed;
        Physics.gravity = originalGravity * gravityScale;
    }

    public void ResetFactory()
    {
        sortingController.ResetSorting();
        if (orderManager != null)
            orderManager.ResetOrders();
        foreach (SortableBlock block in FindObjectsByType<SortableBlock>())
            Destroy(block.gameObject);
        blockSpawner.ResetTimer();
    }
}
