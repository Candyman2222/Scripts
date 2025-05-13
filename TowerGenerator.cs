using UnityEngine;
using System.Collections.Generic;

public class TowerGenerator : MonoBehaviour
{
    public enum TowerType
    {
        ClassicJenga,
        HollowSquare,
        PyramidalStepped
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

    [Header("Hollow Square Settings")]
    public int squareSideBricks = 2; // How many bricks form one side of the square (e.g., 2 means 2x2 internal space if bricks are 1 unit wide)

    [Header("Pyramidal Settings")]
    public int pyramidBaseWidthBricks = 5; // Bricks per side at the very base
    public int pyramidStepHeight = 2;      // How many layers before reducing width
    public int pyramidStepReduction = 1;   // How many bricks to reduce width by at each step

    private List<GameObject> currentTowerBlocks = new List<GameObject>();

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
            case TowerType.HollowSquare:
                GenerateHollowSquareTower();
                break;
            case TowerType.PyramidalStepped:
                GeneratePyramidalSteppedTower();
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

    void GenerateHollowSquareTower()
    {
        Vector3 buildPos = towerOrigin != null ? towerOrigin.position : Vector3.zero;
        float currentY = buildPos.y + (brickBaseHeight / 2f);

        if (squareSideBricks < 1) squareSideBricks = 1; // Need at least 1 brick per side segment

        // Calculate the outer dimension of the square based on bricks
        // For simplicity, assume bricks are placed with their length forming the sides
        float sideSegmentLength = (squareSideBricks * brickBaseLength) + ((squareSideBricks - 1) * spacing);
        float outerOffset = sideSegmentLength / 2f; // From center to the middle of a side brick
        // Offset for corner placement: from center to the *center* of a corner brick if its length is along the side.
        float cornerCenterOffset = outerOffset - (brickBaseLength / 2f) + (brickBaseWidth / 2f);


        for (int y = 0; y < towerHeight; y++)
        {
            bool isBottom = (y == 0);
            // Alternating layer orientation for better interlocking at corners
            bool layerRotated = (y % 2 != 0);

            Vector3 p1, p2, p3, p4; // Positions for the 4 corner bricks
            Quaternion r1, r2, r3, r4; // Rotations

            if (!layerRotated) // Bricks 1&3 length along X, 2&4 length along Z
            {
                // Brick 1 (Top side, length along X)
                p1 = new Vector3(0, currentY, cornerCenterOffset); r1 = Quaternion.identity;
                // Brick 2 (Bottom side, length along X)
                p2 = new Vector3(0, currentY, -cornerCenterOffset); r2 = Quaternion.identity;
                // Brick 3 (Right side, length along Z)
                p3 = new Vector3(cornerCenterOffset, currentY, 0); r3 = Quaternion.Euler(0, 90, 0);
                // Brick 4 (Left side, length along Z)
                p4 = new Vector3(-cornerCenterOffset, currentY, 0); r4 = Quaternion.Euler(0, 90, 0);
            }
            else // Bricks 1&3 length along Z, 2&4 length along X
            {
                p1 = new Vector3(cornerCenterOffset, currentY, 0); r1 = Quaternion.Euler(0, 90, 0);
                p2 = new Vector3(-cornerCenterOffset, currentY, 0); r2 = Quaternion.Euler(0, 90, 0);
                p3 = new Vector3(0, currentY, cornerCenterOffset); r3 = Quaternion.identity;
                p4 = new Vector3(0, currentY, -cornerCenterOffset); r4 = Quaternion.identity;
            }

            InstantiateBlock(buildPos + p1, r1, isBottom);
            InstantiateBlock(buildPos + p2, r2, isBottom);
            InstantiateBlock(buildPos + p3, r3, isBottom);
            InstantiateBlock(buildPos + p4, r4, isBottom);

            // If squareSideBricks > 1, fill in the sides
            if (squareSideBricks > 1)
            {
                for (int i = 1; i < squareSideBricks; i++)
                {
                    float innerBrickOffset = (brickBaseLength + spacing) * i;
                    if (!layerRotated)
                    {
                        // Top side: more bricks towards -X and +X from center of p1
                        // This simplified version only handles the four corner bricks.
                        // A full implementation would place squareSideBricks along each of the 4 segments.
                        // For now, this creates a 4-brick per layer square.
                        // To expand, you'd loop 'squareSideBricks - 1' times for each side,
                        // placing bricks between the corners.
                    }
                    // Similar for layerRotated. This part is left basic for now.
                }
            }
            currentY += (brickBaseHeight + spacing);
        }
        // NOTE: The HollowSquare is simplified to 4 corner bricks per layer for this example.
        // Expanding it to `squareSideBricks` along each edge requires more complex loop and offset logic.
        // The current `cornerCenterOffset` is for 2x1 bricks (length 2, width 1) forming corners.
        // A simple visual for 4 bricks:
        // If brickBaseLength = 2, brickBaseWidth = 1
        // Corner bricks are placed such that their "width" sides meet at the corner.
        // Example: one brick at (0, y, 0.5) rot 0. Another at (0.5, y, 0) rot 90.
        // The `cornerCenterOffset` calculation for the current Hollow Square (4 bricks) would be:
        // float actualSideOffset = (brickBaseLength / 2f) - (brickBaseWidth / 2f);
        // p1 = new Vector3(0, currentY, actualSideOffset);
        // p2 = new Vector3(0, currentY, -actualSideOffset);
        // p3 = new Vector3(actualSideOffset, currentY, 0); ...and so on
        // I'll use this simpler one for now.

        // --- REVISED Simplified Hollow Square (4 bricks per layer) ---
        // This replaces the more complex (and incomplete) square logic above for simplicity.
        ClearTower(); // Clear any previously attempted blocks from the more complex version.
        currentY = (towerOrigin != null ? towerOrigin.position.y : 0) + (brickBaseHeight / 2f);

        float squareRadius = (brickBaseLength / 2f) - (brickBaseWidth / 2f) + (spacing / 2f); // distance from center to center of brick

        for (int y = 0; y < towerHeight; y++)
        {
            bool isBottom = (y == 0);
            bool layerRotated = (y % 2 != 0); // Alternates which pair is N/S vs E/W

            Vector3 pos1, pos2, pos3, pos4;
            Quaternion rot1, rot2, rot3, rot4;

            if (!layerRotated)
            { // Bricks along X form North/South walls, Bricks along Z form East/West
                pos1 = new Vector3(0, currentY, squareRadius); rot1 = Quaternion.identity; // North
                pos2 = new Vector3(0, currentY, -squareRadius); rot2 = Quaternion.identity; // South
                pos3 = new Vector3(squareRadius, currentY, 0); rot3 = Quaternion.Euler(0, 90, 0); // East
                pos4 = new Vector3(-squareRadius, currentY, 0); rot4 = Quaternion.Euler(0, 90, 0); // West
            }
            else
            { // Bricks along Z form North/South, Bricks along X form East/West
                pos1 = new Vector3(squareRadius, currentY, 0); rot1 = Quaternion.identity; // East (but oriented for N/S if using length)
                pos2 = new Vector3(-squareRadius, currentY, 0); rot2 = Quaternion.identity; // West
                pos3 = new Vector3(0, currentY, squareRadius); rot3 = Quaternion.Euler(0, 90, 0); // North
                pos4 = new Vector3(0, currentY, -squareRadius); rot4 = Quaternion.Euler(0, 90, 0); // South
            }
            InstantiateBlock(buildPos + pos1, rot1, isBottom);
            InstantiateBlock(buildPos + pos2, rot2, isBottom);
            InstantiateBlock(buildPos + pos3, rot3, isBottom);
            InstantiateBlock(buildPos + pos4, rot4, isBottom);

            currentY += (brickBaseHeight + spacing);
        }
    }


    void GeneratePyramidalSteppedTower()
    {
        Vector3 buildPos = towerOrigin != null ? towerOrigin.position : Vector3.zero;
        float currentY = buildPos.y + (brickBaseHeight / 2f);
        int currentWidthBricks = pyramidBaseWidthBricks;

        for (int y = 0; y < towerHeight; y++)
        {
            if (currentWidthBricks <= 0) break; // Stop if pyramid has tapered to nothing

            bool isBottom = (y == 0);
            bool orientAlongX = (y % 2 == 0); // Jenga-style orientation for each layer

            // Single top block if width is 1
            if (currentWidthBricks == 1)
            {
                Quaternion rot = orientAlongX ? Quaternion.identity : Quaternion.Euler(0, 90, 0);
                InstantiateBlock(buildPos + new Vector3(0, currentY, 0), rot, isBottom && currentWidthBricks == pyramidBaseWidthBricks);
            }
            else
            {
                // Using Jenga-like row placement, but for a square layer
                float placementExtent = brickBaseWidth; // For side-by-side placement
                float totalRowSpan = (currentWidthBricks * placementExtent) + ((currentWidthBricks - 1) * spacing);
                float startOffset = -totalRowSpan / 2f + placementExtent / 2f;

                for (int row = 0; row < currentWidthBricks; row++) // iterate through rows of the square layer
                {
                    for (int col = 0; col < currentWidthBricks; col++) // iterate through columns
                    {
                        Vector3 localPos;
                        Quaternion brickRot;

                        // Simplified square layer (all bricks same orientation per layer for pyramid for now)
                        // For true Jenga-style pyramid, you'd alternate per brick or small groups
                        if (orientAlongX) // All bricks in this layer oriented with length along X
                        {
                            //  (col - (currentWidthBricks-1)/2.0f) positions relative to center
                            float xPos = (col - (currentWidthBricks - 1) / 2.0f) * (brickBaseLength + spacing);
                            float zPos = (row - (currentWidthBricks - 1) / 2.0f) * (brickBaseWidth + spacing);
                            // This makes a grid of X-oriented bricks. Not quite Jenga.
                            // Let's use the Jenga row logic adapted for a square.

                            if (orientAlongX) // Primary rows along Z, bricks oriented along X
                            {
                                float xCellPos = (col - (currentWidthBricks - 1) / 2.0f) * (brickBaseWidth + spacing); // Width defines cell size
                                float zCellPos = (row - (currentWidthBricks - 1) / 2.0f) * (brickBaseLength + spacing); // Length defines cell size

                                localPos = new Vector3(xCellPos, currentY, zCellPos); // This needs refinement for true Jenga square
                                // To do Jenga style for a square layer:
                                // Layer 1: rows of X-oriented bricks, stacked along Z
                                // Layer 2: rows of Z-oriented bricks, stacked along X
                                // Let's simplify and just make a grid, then rotate the whole grid.
                                xPos = (col - (currentWidthBricks - 1) / 2.0f) * (brickBaseLength + spacing); // Assuming bricks are laid length-wise
                                zPos = (row - (currentWidthBricks - 1) / 2.0f) * (brickBaseWidth + spacing);
                                localPos = new Vector3(xPos, currentY, zPos);
                                brickRot = Quaternion.identity; // All X-oriented
                            }
                            else // Primary rows along X, bricks oriented along Z
                            {
                                float xCellPos = (col - (currentWidthBricks - 1) / 2.0f) * (brickBaseLength + spacing);
                                float zCellPos = (row - (currentWidthBricks - 1) / 2.0f) * (brickBaseWidth + spacing);

                                localPos = new Vector3(xCellPos, currentY, zCellPos);
                                brickRot = Quaternion.Euler(0, 90, 0); // All Z-oriented
                            }
                            // A simpler grid for pyramid:
                            float xP = (col - (currentWidthBricks - 1) / 2.0f) * (brickBaseWidth + spacing); // Place side-by-side
                            float zP = (row - (currentWidthBricks - 1) / 2.0f) * (brickBaseWidth + spacing); // Place side-by-side

                            if (orientAlongX)
                            { // Bricks long along X
                                localPos = new Vector3((col - (currentWidthBricks - 1) / 2.0f) * (brickBaseLength + spacing), currentY, zP);
                                brickRot = Quaternion.identity;
                            }
                            else
                            { // Bricks long along Z
                                localPos = new Vector3(xP, currentY, (row - (currentWidthBricks - 1) / 2.0f) * (brickBaseLength + spacing));
                                brickRot = Quaternion.Euler(0, 90, 0);
                            }
                            // For the Pyramidal Stepped tower, let's simplify to a grid of bricks,
                            // where the entire layer shares one orientation, and layers alternate.
                            xP = (col - (currentWidthBricks - 1) / 2.0f) * ((orientAlongX ? brickBaseLength : brickBaseWidth) + spacing);
                            zP = (row - (currentWidthBricks - 1) / 2.0f) * ((orientAlongX ? brickBaseWidth : brickBaseLength) + spacing);
                            localPos = new Vector3(xP, currentY, zP);
                            brickRot = orientAlongX ? Quaternion.identity : Quaternion.Euler(0, 90, 0);


                            InstantiateBlock(buildPos + localPos, brickRot, isBottom);
                        }
                    }
                }
            }

            currentY += (brickBaseHeight + spacing);
            // Reduce width for next step
            if ((y + 1) % pyramidStepHeight == 0 && y > 0) // (y+1) because y is 0-indexed
            {
                currentWidthBricks -= pyramidStepReduction;
                if (currentWidthBricks < 1) currentWidthBricks = 1;
            }
        }
    }
}