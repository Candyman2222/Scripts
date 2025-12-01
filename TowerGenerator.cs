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
    public Transform towerOrigin; 
    public float spacing = 0.05f;

    [Header("Brick Dimensions (Match Prefab Scale)")]
    public float brickBaseLength = 2f; 
    public float brickBaseWidth = 1f;  
    public float brickBaseHeight = 1f; 

    [Header("Jenga Settings")]
    public int jengaBricksPerRow = 3;
    public bool jengaSingleTopBlock = true;

    private List<GameObject> currentTowerBlocks = new List<GameObject>();

    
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
        if (GameManager.Instance != null) GameManager.Instance.ResetScoreOnNewTower(); 
    }

    

    void GenerateClassicJengaTower()
    {
        Vector3 buildPos = towerOrigin != null ? towerOrigin.position : Vector3.zero;
        float currentY = buildPos.y + (brickBaseHeight / 2f);

        for (int y = 0; y < towerHeight; y++)
        {
            bool isBottom = (y == 0);
            bool orientAlongX = (y % 2 == 0);

            
            if (jengaSingleTopBlock && y == towerHeight - 1 && towerHeight > 1)
            {
                Quaternion rot = orientAlongX ? Quaternion.identity : Quaternion.Euler(0, 90, 0);
                InstantiateBlock(buildPos + new Vector3(0, currentY, 0), rot, false); 
            }
            else
            {
                int bricksThisRow = (jengaBricksPerRow > 0) ? jengaBricksPerRow : 1;
                float placementExtent = brickBaseWidth; 
                float totalRowSpan = (bricksThisRow * placementExtent) + ((bricksThisRow - 1) * spacing);
                float startOffset = -totalRowSpan / 2f + placementExtent / 2f;

                for (int i = 0; i < bricksThisRow; i++)
                {
                    Vector3 localPos;
                    Quaternion brickRot;
                    if (orientAlongX) 
                    {
                        localPos = new Vector3(0, currentY, startOffset + i * (placementExtent + spacing));
                        brickRot = Quaternion.identity;
                    }
                    else 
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