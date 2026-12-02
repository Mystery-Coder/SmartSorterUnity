using System.Collections.Generic;
using UnityEngine;

public class BlockSpawner : MonoBehaviour
{
    public GameObject blockPrefab;
    public Transform spawnPoint;
    public SortingController sortingController;
    public Material redMaterial;
    public Material greenMaterial;
    public Material blueMaterial;
    public Material defectiveMaterial;
    public PhysicsMaterial bounceMaterial;
    [HideInInspector] public float blockSize = 0.45f;
    [HideInInspector] public bool autoMode = true;

    [Header("Spawn Timing")]
    [Tooltip("Seconds between block spawns.")]
    public float spawnInterval = 3f;
    public int maxBlocks = 4;

    [Header("Shape Weights")]
    [Tooltip("Relative chance of spawning a cube. Weights are normalised at spawn time.")]
    public float cubeWeight = 1f;
    [Tooltip("Relative chance of spawning a sphere.")]
    public float sphereWeight = 1f;
    [Tooltip("Relative chance of spawning a cylinder.")]
    public float cylinderWeight = 1f;

    [Header("Colour Weights")]
    [Tooltip("Relative chance of spawning a red block.")]
    public float redWeight = 1f;
    [Tooltip("Relative chance of spawning a green block.")]
    public float greenWeight = 1f;
    [Tooltip("Relative chance of spawning a blue block.")]
    public float blueWeight = 1f;

    [Header("Size Weights")]
    [Tooltip("Relative chance of spawning a small block.")]
    public float smallWeight = 1f;
    [Tooltip("Relative chance of spawning a medium block.")]
    public float mediumWeight = 1f;
    [Tooltip("Relative chance of spawning a large block.")]
    public float largeWeight = 1f;

    [Header("Size And Defects")]
    [Tooltip("Scale multiplier applied to a small block.")]
    public float smallScale = 0.6f;
    [Tooltip("Scale multiplier applied to a medium block.")]
    public float mediumScale = 1f;
    [Tooltip("Scale multiplier applied to a large block.")]
    public float largeScale = 1.4f;
    [Range(0f, 50f), Tooltip("Percentage of spawned blocks that are defective.")]
    public float defectivePercent = 10f;

    private float nextSpawnTime;
    private Material runtimeDefectiveMaterial;

    // Built-in primitive meshes are shared assets, so cache them once.
    private static readonly Dictionary<BlockInfo.Shape, Mesh> MeshCache = new();

    private void Update()
    {
        if (!autoMode)
            return;

        if (Time.time >= nextSpawnTime && FindObjectsByType<SortableBlock>().Length < maxBlocks)
        {
            SpawnBlock();
            nextSpawnTime = Time.time + spawnInterval;
        }
    }

    private void SpawnBlock()
    {
        GameObject block = Instantiate(blockPrefab, spawnPoint.position, Quaternion.identity);

        // Every block carries its attribute data for the scanner and rules.
        BlockInfo info = block.GetComponent<BlockInfo>();
        if (info == null)
            info = block.AddComponent<BlockInfo>();

        info.shape = PickShape();
        info.blockColor = PickColour();
        info.blockSize = PickSize();
        info.defective = Random.value * 100f < defectivePercent;

        ApplyShape(block, info.shape);
        block.transform.localScale = Vector3.one * (blockSize * SizeMultiplier(info.blockSize));

        SortableBlock sortable = block.GetComponent<SortableBlock>();
        // Enum orders match: Red/Green/Blue == 0/1/2.
        sortable.SetColour((SortableBlock.BlockColour)(int)info.blockColor, ColourMaterial(info.blockColor));

        if (info.defective)
            block.GetComponent<Renderer>().sharedMaterial = GetDefectiveMaterial();

        block.name = (info.defective ? "Defective " : "") + info.blockColor + " " + info.shape + " (" + info.blockSize + ")";

        sortable.sortingController = sortingController;
        sortable.greenMaterial = greenMaterial;
        sortable.redMaterial = redMaterial;
        sortable.bounceMaterial = bounceMaterial;
        block.GetComponent<Conveyor>().sortingController = sortingController;
    }

    private BlockInfo.Shape PickShape()
    {
        BlockInfo.Shape[] shapes = { BlockInfo.Shape.Cube, BlockInfo.Shape.Sphere, BlockInfo.Shape.Cylinder };
        float[] weights = { cubeWeight, sphereWeight, cylinderWeight };
        return shapes[PickWeighted(weights)];
    }

    private BlockInfo.BlockColor PickColour()
    {
        BlockInfo.BlockColor[] colours = { BlockInfo.BlockColor.Red, BlockInfo.BlockColor.Green, BlockInfo.BlockColor.Blue };
        float[] weights = { redWeight, greenWeight, blueWeight };
        return colours[PickWeighted(weights)];
    }

    private BlockInfo.BlockSize PickSize()
    {
        BlockInfo.BlockSize[] sizes = { BlockInfo.BlockSize.Small, BlockInfo.BlockSize.Medium, BlockInfo.BlockSize.Large };
        float[] weights = { smallWeight, mediumWeight, largeWeight };
        return sizes[PickWeighted(weights)];
    }

    // Returns an index chosen by relative weight. All-zero weights fall back to uniform.
    private static int PickWeighted(float[] weights)
    {
        float total = 0f;
        for (int i = 0; i < weights.Length; i++)
            total += Mathf.Max(0f, weights[i]);

        if (total <= 0f)
            return Random.Range(0, weights.Length);

        float roll = Random.value * total;
        for (int i = 0; i < weights.Length; i++)
        {
            roll -= Mathf.Max(0f, weights[i]);
            if (roll <= 0f)
                return i;
        }
        return weights.Length - 1;
    }

    private float SizeMultiplier(BlockInfo.BlockSize size)
    {
        return size switch
        {
            BlockInfo.BlockSize.Small => smallScale,
            BlockInfo.BlockSize.Large => largeScale,
            _ => mediumScale
        };
    }

    private Material ColourMaterial(BlockInfo.BlockColor colour)
    {
        return colour switch
        {
            BlockInfo.BlockColor.Red => redMaterial,
            BlockInfo.BlockColor.Green => greenMaterial,
            _ => blueMaterial
        };
    }

    // Swap the prefab's cube mesh and box collider for the chosen primitive shape.
    private void ApplyShape(GameObject block, BlockInfo.Shape shape)
    {
        MeshFilter filter = block.GetComponent<MeshFilter>();
        if (filter != null)
            filter.sharedMesh = GetPrimitiveMesh(shape);

        // Disable first so the old collider cannot fire another event this frame.
        foreach (Collider old in block.GetComponents<Collider>())
        {
            old.enabled = false;
            Destroy(old);
        }

        switch (shape)
        {
            case BlockInfo.Shape.Sphere:
                block.AddComponent<SphereCollider>();
                break;
            case BlockInfo.Shape.Cylinder:
                CapsuleCollider capsule = block.AddComponent<CapsuleCollider>();
                capsule.direction = 1; // Y axis, matching the cylinder mesh
                capsule.height = 2f;
                capsule.radius = 0.5f;
                break;
            default:
                block.AddComponent<BoxCollider>();
                break;
        }
    }

    private static Mesh GetPrimitiveMesh(BlockInfo.Shape shape)
    {
        if (MeshCache.TryGetValue(shape, out Mesh cached) && cached != null)
            return cached;

        string resource = shape switch
        {
            BlockInfo.Shape.Sphere => "Sphere.fbx",
            BlockInfo.Shape.Cylinder => "Cylinder.fbx",
            _ => "Cube.fbx"
        };

        Mesh mesh = Resources.GetBuiltinResource<Mesh>(resource);
        if (mesh == null)
        {
            // Fallback if the built-in resource name is unavailable.
            PrimitiveType primitive = shape switch
            {
                BlockInfo.Shape.Sphere => PrimitiveType.Sphere,
                BlockInfo.Shape.Cylinder => PrimitiveType.Cylinder,
                _ => PrimitiveType.Cube
            };
            GameObject temp = GameObject.CreatePrimitive(primitive);
            mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(temp);
        }

        MeshCache[shape] = mesh;
        return mesh;
    }

    // Dark, rough material so defective blocks look burnt/cracked.
    private Material GetDefectiveMaterial()
    {
        if (defectiveMaterial != null)
            return defectiveMaterial;

        if (runtimeDefectiveMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                return redMaterial;

            runtimeDefectiveMaterial = new Material(shader) { name = "Defective (Runtime)" };
            Color dark = new Color(0.16f, 0.10f, 0.12f);
            if (runtimeDefectiveMaterial.HasProperty("_BaseColor"))
                runtimeDefectiveMaterial.SetColor("_BaseColor", dark);
            if (runtimeDefectiveMaterial.HasProperty("_Color"))
                runtimeDefectiveMaterial.SetColor("_Color", dark);
            if (runtimeDefectiveMaterial.HasProperty("_Smoothness"))
                runtimeDefectiveMaterial.SetFloat("_Smoothness", 0.1f);
            if (runtimeDefectiveMaterial.HasProperty("_Metallic"))
                runtimeDefectiveMaterial.SetFloat("_Metallic", 0f);
        }
        return runtimeDefectiveMaterial;
    }

    public void ResetTimer() => nextSpawnTime = Time.time;
}
