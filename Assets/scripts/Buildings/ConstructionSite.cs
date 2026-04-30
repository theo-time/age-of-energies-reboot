using UnityEngine;

public class ConstructionSite : Building
{
  public float Progress { get; private set; } = 0f; // 0 to 1
  private BuildingData targetBuildingData;

  public void Setup(BuildingData targetData, Tile tile)
  {
    targetBuildingData = targetData;
    base.Initialize(tile);
    name = "ConstructionSite";
  }

  public void WorkOn(float amount)
  {
    Progress += amount;
    Progress = Mathf.Min(Progress, 1f);
    if (Progress >= 1f)
    {
      CompleteConstruction();
    }
  }

  private void CompleteConstruction()
  {
    GameObject newBuildingGO = Instantiate(targetBuildingData.prefab, Tile.transform.position, Quaternion.identity);
    Building newBuilding = newBuildingGO.GetComponent<Building>();
    newBuilding.Initialize(Tile, targetBuildingData);
    Tile.ReplaceBuilding(newBuilding);
    Destroy(gameObject); // Destroy ConstructionSite
  }
}
