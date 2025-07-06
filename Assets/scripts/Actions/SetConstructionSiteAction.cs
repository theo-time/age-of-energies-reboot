
using UnityEngine;
public class SetConstructionSiteAction : AgentAction
{
  private Tile targetTile;
  private BuildingData buildingData;

  public SetConstructionSiteAction(Tile tile, BuildingData data)
  {
    targetTile = tile;
    buildingData = data;
  }

  public override bool CanExecute(Agent agent)
  {
    bool hasResources = agent.resources.HasResources(buildingData.constructionCost.getResources());
    bool tileOk = targetTile.IsConstructible() && !targetTile.HasBuilding() && !targetTile.HasTree();
    return hasResources && tileOk;
  }

  public override void Execute(Agent agent)
  {
    if (!CanExecute(agent)) return;

    // Consume resources
    agent.resources.Consume(buildingData.constructionCost.getResources());

    // Create ConstructionSite
    GameObject siteGO = Object.Instantiate(buildingData.constructionSitePrefab, targetTile.transform.position, Quaternion.identity);
    ConstructionSite site = siteGO.GetComponent<ConstructionSite>();
    site.Setup(buildingData, targetTile);

    targetTile.SetBuilding(site);
    IsComplete = true;
  }
}
