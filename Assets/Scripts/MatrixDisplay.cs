using UnityEngine;

public class MatrixDisplay : MonoBehaviour
{
    public RobotArm robotArm;

    private GUIStyle labelStyle;

    private void OnGUI()
    {
        if (robotArm == null)
            return;

        labelStyle ??= new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            normal = { textColor = Color.white }
        };

        GUI.Box(new Rect(12f, 12f, 455f, 475f), "Joint Local Transformation Matrices");
        float y = 40f;
        DrawMatrix("Base", robotArm.baseJoint, ref y);
        DrawMatrix("Shoulder", robotArm.shoulder, ref y);
        DrawMatrix("Elbow", robotArm.elbow, ref y);
        DrawMatrix("Wrist", robotArm.wrist, ref y);

        if (robotArm.gripper != null)
        {
            Vector3 position = robotArm.gripper.position;
            GUI.Label(new Rect(24f, y + 6f, 430f, 24f),
                $"Gripper world position: ({position.x:F2}, {position.y:F2}, {position.z:F2})",
                labelStyle);
        }
    }

    private void DrawMatrix(string label, Transform joint, ref float y)
    {
        if (joint == null)
            return;

        Matrix4x4 matrix = Matrix4x4.TRS(joint.localPosition, joint.localRotation, joint.localScale);
        GUI.Label(new Rect(24f, y, 180f, 20f), label, labelStyle);
        y += 20f;
        for (int row = 0; row < 4; row++)
        {
            string values = $"[{matrix[row, 0],7:F3} {matrix[row, 1],7:F3} {matrix[row, 2],7:F3} {matrix[row, 3],7:F3}]";
            GUI.Label(new Rect(32f, y, 410f, 20f), values, labelStyle);
            y += 19f;
        }
        y += 7f;
    }
}
