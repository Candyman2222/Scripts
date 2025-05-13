using UnityEngine;
using System.Collections.Generic;

public class TowerGenerator : MonoBehaviour
{
    public enum TowerType
    {
        ClassicJenga
    }

    [Header("General Settings")]
    public TowerType selectedTowerType = TowerType.ClassicJenga;
    public GameObject blockPrefab;
    public int towerHeight = 10;
    public Transform towerOrigin; // Optional: An empty GameObject to define where the tower base is
    public float spacing = 0.05f;

    [Header("Brick Dimensions (Match Prefab Scale)")]
    public float brickBaseLength = 2f; // The long dimension (e.g., X-scale of prefab if X is length)
    public float brickBaseWidth = 1f;  // The short dimension (e.g., Z-scale of prefab if X is length)
    public float brickBaseHeight = 1f; // The height (e.g., Y-scale of prefab)

    [Header("Jenga Settings")]
    public int jengaBricksPerRow = 3;
    public bool jengaSingleTopBlock = true;

    private List<GameObject> currentTowerBlocks = new List<GameObject>();

    // Public getter for GameManager to access the blocks
    public List<GameObject> CurrentTowerBlocks => currentTowerBlocks;


    public void GenerateTower()
    {
        ClearTower();

        if (blockPrefab == null) { Debug.LogError("Block Prefab not assigned!"); return; }
        if (towerHeight <= 0) { Debug.LogWarning("Tower Height is 0 or less."); return; }
        if (blockPrefab.GetComponent<BlockScorer>() == null) { Debug.LogError("LegoBlock prefab missing BlockScorer script!"); return; }

        switch (selectedTowerType)
        {
            case TowerType.ClassicJenga:
                GenerateClassicJengaTower();
                break;
            default:
                Debug.LogError("Unknown tower type selected!");
                break;
        }
        Debug.Log($"Generated {selectedTowerType} tower with {currentTowerBlocks.Count} blocks.");
    }

    void InstantiateBlock(Vector3 position, Quaternion rotation, bool isBottomBlock)
    {
        GameObject blockInstance = Instantiate(blockPrefab, position, rotation);
        BlockScorer scorer = blockInstance.GetComponent<BlockScorer>();
        scorer.isBottomRowBlock = isBottomBlock;
        currentTowerBlocks.Add(blockInstance);
    }

    public void ClearTower()
    {
        foreach (GameObject block in currentTowerBlocks)
        {
            if (block != null) Destroy(block);
        }
        currentTowerBlocks.Clear();
        if (GameManager.Instance != null) GameManager.Instance.ResetScoreOnNewTower(); // Notify GameManager to reset score
    }

    // --- Tower Type Generation Methods ---

    void GenerateClassicJengaTower()
    {
        Vector3 buildPos = towerOrigin != null ? towerOrigin.position : Vector3.zero;
        float currentY = buildPos.y + (brickBaseHeight / 2f);

        for (int y = 0; y < towerHeight; y++)
        {
            bool isBottom = (y == 0);
            bool orientAlongX = (y % 2 == 0);

            // Single top block logic
            if (jengaSingleTopBlock && y == towerHeight - 1 && towerHeight > 1)
            {
                Quaternion rot = orientAlongX ? Quaternion.identity : Quaternion.Euler(0, 90, 0);
                InstantiateBlock(buildPos + new Vector3(0, currentY, 0), rot, false); // Not bottom
            }
            else
            {
                int bricksThisRow = (jengaBricksPerRow > 0) ? jengaBricksPerRow : 1;
                float placementExtent = brickBaseWidth; // For Jenga, side-by-side along their shorter dimension
                float totalRowSpan = (bricksThisRow * placementExtent) + ((bricksThisRow - 1) * spacing);
                float startOffset = -totalRowSpan / 2f + placementExtent / 2f;

                for (int i = 0; i < bricksThisRow; i++)
                {
                    Vector3 localPos;
                    Quaternion brickRot;
                    if (orientAlongX) // Length along X, row along Z
                    {
                        localPos = new Vector3(0, currentY, startOffset + i * (placementExtent + spacing));
                        brickRot = Quaternion.identity;
                    }
                    else // Length along Z, row along X
                    {
                        localPos = new Vector3(startOffset + i * (placementExtent + spacing), currentY, 0);
                        brickRot = Quaternion.Euler(0, 90, 0);
                    }
                    InstantiateBlock(buildPos + localPos, brickRot, isBottom);
                }
            }
            currentY += (brickBaseHeight + spacing);
        }
    }
}