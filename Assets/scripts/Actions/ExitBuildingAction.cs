using UnityEngine;

/// <summary>
/// Action for an agent to exit a building.
/// </summary>
public static class ExitBuildingAction
{
  /// <summary>
  /// Agent exits the specified building.
  /// </summary>
  /// <returns>True if successful, false otherwise</returns>
  public static bool Execute(Agent agent, Building building)
  {
    if (!CanExecute(agent, building))
      return false;

    bool success = building.RemoveAgentInside(agent);

    if (success)
    {
      agent.isInHome = false;
      agent.logger?.LogInfo($"Exited building {building.GetName()}");
      return true;
    }
    else
    {
      Debug.LogError($"Failed to remove {agent.gameObject.name} from inside building {building.GetName()}");
      return false;
    }
  }

  public static bool CanExecute(Agent agent, Building building)
  {
    // Check if building exists
    if (building == null)
    {
      Debug.LogWarning("Cannot exit building: Building is null");
      return false;
    }

    // Check if agent is actually inside
    if (!agent.isInHome)
    {
      Debug.LogWarning($"Agent {agent.gameObject.name} is not inside a building");
      return false;
    }

    return true;
  }
}
