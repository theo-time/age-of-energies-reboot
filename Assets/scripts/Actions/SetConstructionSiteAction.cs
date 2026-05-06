
using UnityEngine;
public class SetConstructionSiteAction : AgentAction
{
  private Tile targetTile;
  private BuildingData buildingData;
  private BuildingPlacementResult lastValidationResult;

  public SetConstructionSiteAction(Tile tile, BuildingData data)
  {
    targetTile = tile;
    buildingData = data;
  }

  public override bool CanExecute(Agent agent)
  {
    lastValidationResult = BuildingPlacementService.Validate(targetTile, buildingData, agent.resources);
    return lastValidationResult.IsValid;
  }

  public BuildingPlacementResult GetLastValidationResult()
  {
    return lastValidationResult;
  }

  public override void Execute(Agent agent)
  {
    if (!CanExecute(agent)) return;

    // Consume resources
    agent.resources.Consume(buildingData.GetCostDictionary());

    // Create ConstructionSite as child of tile
    GameObject siteGO = Object.Instantiate(buildingData.constructionSitePrefab, targetTile.transform.position, Quaternion.identity, targetTile.transform);
    ConstructionSite site = siteGO.GetComponent<ConstructionSite>();
    site.Setup(buildingData, targetTile);

    targetTile.SetBuilding(site);
    IsComplete = true;
  }
}
