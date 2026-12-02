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

    public RobotArm robotArm;
    public BlockSpawner blockSpawner;
    public SortingController sortingController;
    public PhysicsMaterial bounceMaterial;

    private Vector3 originalGravity;
    private bool lastAutoMode = true;

    private void Awake()
    {
        originalGravity = Physics.gravity;
        Apply();
    }

    public void Apply()
    {
        robotArm.jointRotationSpeed = jointRotationSpeed;
        robotArm.elbow.localPosition = new Vector3(0f, upperLinkLength, 0f);
        robotArm.wrist.localPosition = new Vector3(0f, lowerLinkLength, 0f);
        robotArm.gripper.localScale = Vector3.one * gripperSize;

        blockSpawner.spawnInterval = spawnInterval;
        blockSpawner.maxBlocks = maxBlocks;
        blockSpawner.blockSize = blockSize;
        blockSpawner.autoMode = true;
        sortingController.pauseBetweenPoses = pauseBetweenPickCycles;
        sortingController.autoMode = autoMode;
        if (lastAutoMode && !autoMode)
            sortingController.CancelAutoCycle();
        else if (!lastAutoMode && autoMode)
            sortingController.EnterAutoMode();
        lastAutoMode = autoMode;
        foreach (Conveyor conveyor in FindObjectsByType<Conveyor>())
        {
            conveyor.speed = conveyorSpeed;
            conveyor.autoMode = true;
        }

        bounceMaterial.bounciness = bounciness;
        bounceMaterial.dynamicFriction = friction;
        bounceMaterial.staticFriction = friction;
        Physics.gravity = originalGravity * gravityScale;
    }

    public void ResetFactory()
    {
        sortingController.ResetSorting();
        foreach (SortableBlock block in FindObjectsByType<SortableBlock>())
            Destroy(block.gameObject);
        blockSpawner.ResetTimer();
    }
}
