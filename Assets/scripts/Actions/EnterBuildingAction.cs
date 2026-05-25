using UnityEngine;

/// <summary>
/// Action for an agent to enter a building.
/// Agent must be within 3/4 tile width distance from the building tile center.
/// </summary>
public static class EnterBuildingAction
{
  /// <summary>
  /// Agent enters the specified building.
  /// </summary>
  /// <returns>True if successful, false otherwise</returns>
  public static bool Execute(Agent agent, Building building, float tileSize)
  {
    if (!CanExecute(agent, building, tileSize))
      return false;

    bool success = building.AddAgentInside(agent);

    if (success)
    {
      agent.isInHome = true;
      agent.logger?.LogInfo($"Entered building {building.GetName()}");
      return true;
    }
    else
    {
      Debug.LogError($"Failed to add {agent.gameObject.name} inside building {building.GetName()}");
      return false;
    }
  }

  public static bool CanExecute(Agent agent, Building building, float tileSize)
  {
    // Check if building exists and is operational
    if (building == null || !building.IsOperational())
    {
      Debug.LogWarning("Cannot enter building: Building is null or not operational");
      return false;
    }

    // Check if agent is already inside
    if (agent.isInHome)
    {
      Debug.LogWarning($"Agent {agent.gameObject.name} is already inside a building");
      return false;
    }

    // Check distance: agent must be within 3/4 tile width from building tile center
    float maxDistance = tileSize * 0.75f;
    Vector2 buildingCenter = building.Tile.GridPosition;
    float distance = Vector2.Distance(agent.gridPosition, buildingCenter);

    if (distance > maxDistance)
    {
      Debug.LogWarning($"Agent {agent.gameObject.name} is too far from building {building.GetName()} (distance: {distance:F2}, max: {maxDistance:F2})");
      return false;
    }

    return true;
  }
}
