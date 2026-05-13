using UnityEngine;

/// <summary>
/// Action to set a building as the agent's home.
/// Sets bidirectional relationship between agent and building.
/// </summary>
public static class SetHomeAction
{
  /// <summary>
  /// Set the building as the agent's home.
  /// </summary>
  /// <returns>True if successful, false otherwise</returns>
  public static bool Execute(Agent agent, Building building)
  {
    if (!CanExecute(agent, building))
      return false;

    bool success = building.AddInhabitant(agent);

    if (success)
    {
      agent.homeBuilding = building;
      agent.homeTile = building.Tile;
      return true;
    }
    else
    {
      Debug.LogError($"Failed to set {agent.gameObject.name} as inhabitant of building {building.GetName()}");
      return false;
    }
  }

  private static bool CanExecute(Agent agent, Building building)
  {
    // Check if building can accept more inhabitants
    if (building == null || !building.IsOperational())
    {
      Debug.LogWarning("Cannot set home: Building is null or not operational");
      return false;
    }

    if (agent.homeBuilding != null)
    {
      Debug.LogWarning($"Agent {agent.gameObject.name} already has a home building set");
      return false;
    }

    return true;
  }
}
