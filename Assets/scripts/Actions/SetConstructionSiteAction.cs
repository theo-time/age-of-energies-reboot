using UnityEngine;

/// <summary>
/// Action to place a construction site on a tile.
/// Static utility with Execute returning success status.
/// </summary>
public static class SetConstructionSiteAction
{
  /// <summary>
  /// Place the construction site of the agent's future home on the target tile, paid by the agent.
  /// </summary>
  /// <returns>True if successful, false otherwise</returns>
  public static bool Execute(Agent agent, Tile targetTile, BuildingData buildingData)
  {
    // Validate placement
    var validationResult = BuildingPlacementService.Validate(targetTile, buildingData, agent.resources);
    if (!validationResult.IsValid)
    {
      // Debug.LogWarning($"Cannot place construction site: {validationResult.FailureReason}");
      return false;
    }

    // Consume resources
    agent.resources.Consume(buildingData.GetCostDictionary());

    // Create ConstructionSite as child of tile
    GameObject siteGO = Object.Instantiate(buildingData.constructionSitePrefab, targetTile.transform.position, Quaternion.identity, targetTile.transform);
    ConstructionSite site = siteGO.GetComponent<ConstructionSite>();
    site.Setup(buildingData, agent);

    targetTile.SetBuilding(site);
    return true;
  }
}
