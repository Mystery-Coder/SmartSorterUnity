using UnityEngine;

public class FactoryRuntimeUI : MonoBehaviour
{
    public FactorySettings settings;

    private GUIStyle binLabelStyle;
    private GUIStyle sideBinLabelStyle;

    private void OnGUI()
    {
        GUI.Box(new Rect(12f, 12f, 300f, 390f), "Factory Controls");
        float y = 42f;
        settings.conveyorSpeed = Slider("Conveyor", settings.conveyorSpeed, 0.2f, 3f, ref y);
        settings.jointRotationSpeed = Slider("Arm speed", settings.jointRotationSpeed, 20f, 180f, ref y);
        settings.spawnInterval = Slider("Spawn interval", settings.spawnInterval, 1f, 8f, ref y);

        RuleManager rules = settings.sortingController != null ? settings.sortingController.ruleManager : null;
        if (rules != null)
        {
            GUI.Label(new Rect(25f, y, 70f, 20f), "Sort by:");
            int mode = GUI.Toolbar(new Rect(95f, y, 160f, 22f), (int)rules.mode, new[] { "Colour", "Shape", "Size" });
            if (mode != (int)rules.mode)
                rules.SetMode((SortMode)mode);
            y += 30f;
        }

        GUI.Label(new Rect(25f, y, 270f, 20f), "Reject / Overflow: demand-based");
        GUI.Label(new Rect(25f, y + 20f, 270f, 20f), "Rules evaluated after scanner");
        y += 48f;

        bool auto = GUI.Toggle(new Rect(25f, y, 260f, 22f), settings.autoMode, "Auto sorting (orders)");
        if (auto != settings.autoMode)
        {
            settings.autoMode = auto;
            settings.Apply();
        }
        y += 30f;
        Color previousGuiColor = GUI.color;
        GUI.color = settings.autoMode ? Color.green : Color.red;
        GUI.Label(new Rect(25f, y, 230f, 20f), settings.autoMode
            ? "AUTO SORTING: ON"
            : "AUTO SORTING: OFF");
        GUI.color = previousGuiColor;
        y += 24f;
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

        if (rules != null)
            DrawBinLabels(rules);
        DrawSideBinLabel("Stage5 Reject Bin", "REJECT BELT");
        DrawSideBinLabel("Stage5 Overflow Bin", "OVERFLOW BELT");

        settings.Apply();
    }

    // Screen-space labels sit above each bin and change with the active rule.
    private void DrawBinLabels(RuleManager rules)
    {
        Camera camera = Camera.main;
        if (camera == null)
            return;

        if (rules.modeBins != null)
        {
            for (int i = 0; i < rules.modeBins.Length; i++)
                DrawBinLabel(camera, rules.modeBins[i], rules.LabelForSlot(i));
        }
        DrawBinLabel(camera, rules.rejectBin, "RULE REJECT");
    }

    private void DrawBinLabel(Camera camera, BinZone bin, string text)
    {
        if (bin == null)
            return;

        Vector3 screen = camera.WorldToScreenPoint(bin.transform.position + Vector3.up * 1.55f);
        if (screen.z <= 0f)
            return;

        Rect rect = new Rect(screen.x - 40f, Screen.height - screen.y - 11f, 80f, 22f);
        if (binLabelStyle == null)
        {
            binLabelStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
        }
        GUI.Box(rect, text, binLabelStyle);
    }

    private void DrawSideBinLabel(string objectName, string text)
    {
        Camera camera = Camera.main;
        GameObject bin = GameObject.Find(objectName);
        if (camera == null || bin == null)
            return;

        Vector3 screen = camera.WorldToScreenPoint(bin.transform.position + Vector3.up * 0.7f);
        if (screen.z <= 0f)
            return;

        Rect rect = new Rect(screen.x - 65f, Screen.height - screen.y - 14f, 130f, 28f);
        if (sideBinLabelStyle == null)
        {
            sideBinLabelStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 16
            };
        }
        GUI.Box(rect, text, sideBinLabelStyle);
    }

    private float Slider(string label, float value, float min, float max, ref float y)
    {
        GUI.Label(new Rect(25f, y, 100f, 20f), label + ": " + value.ToString("F1"));
        value = GUI.HorizontalSlider(new Rect(130f, y + 5f, 100f, 20f), value, min, max);
        y += 30f;
        return value;
    }
}
