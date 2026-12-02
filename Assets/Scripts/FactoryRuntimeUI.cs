using UnityEngine;

public class FactoryRuntimeUI : MonoBehaviour
{
    public FactorySettings settings;

    private void OnGUI()
    {
        GUI.Box(new Rect(12f, 12f, 245f, 250f), "Factory Controls");
        float y = 42f;
        settings.conveyorSpeed = Slider("Conveyor", settings.conveyorSpeed, 0.2f, 3f, ref y);
        settings.jointRotationSpeed = Slider("Arm speed", settings.jointRotationSpeed, 20f, 180f, ref y);
        settings.spawnInterval = Slider("Spawn interval", settings.spawnInterval, 1f, 8f, ref y);
        bool auto = GUI.Toggle(new Rect(25f, y, 190f, 22f), settings.autoMode, "Auto mode");
        if (auto != settings.autoMode)
        {
            settings.autoMode = auto;
            settings.Apply();
        }
        y += 30f;
        if (!settings.autoMode)
        {
            GUI.Label(new Rect(25f, y, 210f, 20f), "Joint " + settings.robotArm.selectedJoint + " | 1-4, A/D or arrows");
            y += 24f;
            bool holding = settings.sortingController != null && settings.sortingController.IsHoldingBlock;
            if (GUI.Button(new Rect(25f, y, 210f, 26f), holding ? "Release block (Space)" : "Grab block (Space)"))
            {
                if (settings.sortingController != null)
                {
                    if (holding)
                        settings.sortingController.ReleaseHeld();
                    else
                        settings.sortingController.TryGrabNearest();
                }
            }
            y += 30f;
        }
        if (GUI.Button(new Rect(25f, y, 210f, 26f), "Reset Factory"))
            settings.ResetFactory();
        settings.Apply();
    }

    private float Slider(string label, float value, float min, float max, ref float y)
    {
        GUI.Label(new Rect(25f, y, 100f, 20f), label + ": " + value.ToString("F1"));
        value = GUI.HorizontalSlider(new Rect(130f, y + 5f, 100f, 20f), value, min, max);
        y += 30f;
        return value;
    }
}
