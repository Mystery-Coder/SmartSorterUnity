using UnityEngine;

/// <summary>
/// Holds the active sorting rule and decides which bin a block should go to.
/// The three mode bins are reused for colour, shape or size; defective blocks
/// always go to the separate reject bin.
/// </summary>
public class RuleManager : MonoBehaviour
{
    public SortMode mode = SortMode.ByColor;

    [Header("Bins")]
    [Tooltip("Rule bins in slot order: 0, 1 and 2.")]
    public BinZone[] modeBins = new BinZone[3];
    [Tooltip("Bin that receives every defective block.")]
    public BinZone rejectBin;

    public SortMode Mode => mode;

    public void SetMode(SortMode newMode)
    {
        mode = newMode;
    }

    /// <summary>Returns the bin that should receive this block under the current rule.</summary>
    public BinZone GetTargetBin(BlockInfo info)
    {
        if (info == null)
            return null;
        if (info.defective)
            return rejectBin;

        int index = mode switch
        {
            SortMode.ByColor => (int)info.blockColor,
            SortMode.ByShape => (int)info.shape,
            SortMode.BySize => (int)info.blockSize,
            _ => 0
        };

        if (modeBins == null || index < 0 || index >= modeBins.Length)
            return null;
        return modeBins[index];
    }

    /// <summary>Label shown above a bin for the current rule.</summary>
    public string LabelForSlot(int slot)
    {
        if (slot == 3)
            return "REJECT";

        string[] labels = mode switch
        {
            SortMode.ByColor => new[] { "RED", "GREEN", "BLUE" },
            SortMode.ByShape => new[] { "CUBE", "SPHERE", "CYLINDER" },
            SortMode.BySize => new[] { "SMALL", "MEDIUM", "LARGE" },
            _ => new[] { "A", "B", "C" }
        };
        return slot >= 0 && slot < labels.Length ? labels[slot] : "?";
    }

    public string ModeName => mode switch
    {
        SortMode.ByColor => "COLOUR",
        SortMode.ByShape => "SHAPE",
        _ => "SIZE"
    };
}
