using UnityEngine;

public class BlockSpawner : MonoBehaviour
{
    public GameObject blockPrefab;
    public Transform spawnPoint;
    public SortingController sortingController;
    public Material redMaterial;
    public Material greenMaterial;
    public Material blueMaterial;
    public PhysicsMaterial bounceMaterial;
    [HideInInspector] public float blockSize = 0.45f;
    [HideInInspector] public bool autoMode = true;

    [Tooltip("Seconds between block spawns.")]
    public float spawnInterval = 3f;
    public int maxBlocks = 4;

    private float nextSpawnTime;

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
        block.transform.localScale = Vector3.one * blockSize;
        SortableBlock sortable = block.GetComponent<SortableBlock>();
        int colour = Random.Range(0, 3);
        sortable.SetColour((SortableBlock.BlockColour)colour, colour == 0 ? redMaterial : colour == 1 ? greenMaterial : blueMaterial);
        sortable.sortingController = sortingController;
        sortable.greenMaterial = greenMaterial;
        sortable.redMaterial = redMaterial;
        sortable.bounceMaterial = bounceMaterial;
        block.GetComponent<Conveyor>().sortingController = sortingController;
    }

    public void ResetTimer() => nextSpawnTime = Time.time;
}
