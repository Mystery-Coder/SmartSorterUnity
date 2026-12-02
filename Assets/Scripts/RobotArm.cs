using UnityEngine;
using UnityEngine.InputSystem;

public class RobotArm : MonoBehaviour
{
    public enum Pose
    {
        Home,
        AboveBelt,
        PickBlock,
        AboveRedBin,
        AboveGreenBin,
        AboveBlueBin,
        AboveRejectBin,
        Drop
    }

    [Header("Joint Hierarchy")]
    public Transform baseJoint;
    public Transform shoulder;
    public Transform elbow;
    public Transform wrist;
    public Transform gripper;
    public FactorySettings factorySettings;

    [Header("Motion")]
    [Tooltip("Degrees per second used while moving to a pose.")]
    public float jointRotationSpeed = 90f;
    public Pose targetPose = Pose.Home;
    [HideInInspector] public bool motionEnabled = true;
    [HideInInspector] public int selectedJoint = 1;

    private float[] targetAngles = new float[4];
    private float selectedBinBaseAngle;

    private void Start()
    {
        // Keep manual controls working even if the scene reference is missing.
        if (factorySettings == null)
            factorySettings = FindAnyObjectByType<FactorySettings>();

        SetPose(targetPose);
    }

    private void Update()
    {
        if (!motionEnabled)
            return;

        if (factorySettings != null && !factorySettings.autoMode)
        {
            HandleManualInput();
            return;
        }

        RotateJoint(baseJoint, targetAngles[0], Vector3.up);
        RotateJoint(shoulder, targetAngles[1], Vector3.forward);
        RotateJoint(elbow, targetAngles[2], Vector3.forward);
        RotateJoint(wrist, targetAngles[3], Vector3.forward);
    }

    private void HandleManualInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard.spaceKey.wasPressedThisFrame || keyboard.gKey.wasPressedThisFrame)
        {
            SortingController sorter = factorySettings != null ? factorySettings.sortingController : null;
            if (sorter != null)
            {
                if (sorter.IsHoldingBlock)
                    sorter.ReleaseHeld();
                else
                    sorter.TryGrabNearest();
            }
        }

        if (keyboard.digit1Key.wasPressedThisFrame) selectedJoint = 1;
        if (keyboard.digit2Key.wasPressedThisFrame) selectedJoint = 2;
        if (keyboard.digit3Key.wasPressedThisFrame) selectedJoint = 3;
        if (keyboard.digit4Key.wasPressedThisFrame) selectedJoint = 4;

        float direction = keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed ? -1f
            : keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed ? 1f : 0f;
        if (direction == 0f)
            return;

        Transform joint = selectedJoint == 1 ? baseJoint
            : selectedJoint == 2 ? shoulder
            : selectedJoint == 3 ? elbow : wrist;
        Vector3 axis = selectedJoint == 1 ? Vector3.up : Vector3.forward;
        joint.localRotation *= Quaternion.AngleAxis(direction * jointRotationSpeed * Time.deltaTime, axis);
    }

    public void SetPose(Pose pose)
    {
        targetPose = pose;
        if (pose == Pose.AboveRedBin)
            selectedBinBaseAngle = -127f;
        else if (pose == Pose.AboveGreenBin)
            selectedBinBaseAngle = 180f;
        else if (pose == Pose.AboveBlueBin)
            selectedBinBaseAngle = 127f;
        else if (pose == Pose.AboveRejectBin)
            selectedBinBaseAngle = 270f;

        targetAngles = pose switch
        {
            Pose.AboveBelt => new[] { 0f, 85f, -125f, 170f },
            // Calibrated so the finger tips meet the belt pick point.
            Pose.PickBlock => new[] { 0f, 115f, -170f, 165f },
            Pose.AboveRedBin => new[] { -127f, 50f, 20f, 80f },
            Pose.AboveGreenBin => new[] { 180f, 50f, 20f, 80f },
            Pose.AboveBlueBin => new[] { 127f, 50f, 20f, 80f },
            Pose.AboveRejectBin => new[] { 270f, 50f, 20f, 80f },
            Pose.Drop => new[] { selectedBinBaseAngle, 74f, 0f, 106f },
            _ => new[] { 0f, 0f, 0f, 0f }
        };
    }

    public bool IsAtTarget(float tolerance = 1f)
    {
        return JointAtTarget(baseJoint, targetAngles[0], Vector3.up, tolerance)
            && JointAtTarget(shoulder, targetAngles[1], Vector3.forward, tolerance)
            && JointAtTarget(elbow, targetAngles[2], Vector3.forward, tolerance)
            && JointAtTarget(wrist, targetAngles[3], Vector3.forward, tolerance);
    }

    private void RotateJoint(Transform joint, float targetAngle, Vector3 axis)
    {
        if (joint == null)
            return;

        // TRS exposes the local transformation matrix used by this joint.
        Quaternion targetRotation = TargetRotation(joint, targetAngle, axis);
        joint.localRotation = Quaternion.RotateTowards(
            joint.localRotation,
            targetRotation,
            jointRotationSpeed * Time.deltaTime);
    }

    private bool JointAtTarget(Transform joint, float targetAngle, Vector3 axis, float tolerance)
    {
        return joint != null && Quaternion.Angle(joint.localRotation, TargetRotation(joint, targetAngle, axis)) <= tolerance;
    }

    private Quaternion TargetRotation(Transform joint, float targetAngle, Vector3 axis)
    {
        Matrix4x4 targetMatrix = Matrix4x4.TRS(
            joint.localPosition,
            Quaternion.AngleAxis(targetAngle, axis),
            joint.localScale);
        return targetMatrix.rotation;
    }
}
