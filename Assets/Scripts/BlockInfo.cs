using UnityEngine;

/// <summary>
/// Physical attributes of a sorting block. BlockSpawner assigns these when a block
/// is created; the scanner and rule system read them later.
/// </summary>
public class BlockInfo : MonoBehaviour
{
    public enum Shape { Cube, Sphere, Cylinder }
    public enum BlockColor { Red, Green, Blue }
    public enum BlockSize { Small, Medium, Large }

    [Tooltip("Primitive shape used for this block.")]
    public Shape shape;

    [Tooltip("Colour category used by the sorting rules.")]
    public BlockColor blockColor;

    [Tooltip("Size category used by the sorting rules.")]
    public BlockSize blockSize;

    [Tooltip("Defective blocks always go to the reject bin.")]
    public bool defective;

    /// <summary>Human‑readable description of this block (e.g. "CUBE · RED · LARGE").</summary>
    public string Describe() => $"{shape} · {blockColor} · {blockSize}";
}
