using UnityEngine;

/// <summary>
/// Task to set the agent as an inhabitant of a completed residential building.
/// Used after construction is complete. For residential buildings (HousingCapacity > 0),
/// this usually acts as a fallback since ConstructBuildingTask claims immediately.
/// </summary>
public class SetHomeTask : Task
{
  public override TaskName name => TaskName.SetHome;

  private Building targetBuilding;

  public SetHomeTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
  }

  protected override void Perform()
  {
    // Check if already complete (may have been set by ConstructBuildingTask)
    if (CheckIfComplete())
    {
      agent.logger?.LogInfo($"Home already set (claimed during construction). Skipping SetHomeTask.");
      return;
    }

    // Get the building from context (set by ConstructBuildingTask)
    targetBuilding = context?.Get<Building>("CompletedBuilding");

    if (targetBuilding == null)
    {
      Debug.LogError("SetHomeTask: CompletedBuilding not found in context. This should have been set by ConstructBuildingTask.");
      return;
    }

    // Execute the action (fallback if not already set)
    bool success = SetHomeAction.Execute(agent, targetBuilding);

    if (success)
      agent.logger?.LogInfo($"Set home to building at {targetBuilding.Tile.GridPosition}");
    else
      Debug.LogError($"SetHomeTask: Failed to set home for agent {agent.name}");

  }

  protected override bool CheckIfComplete()
  {
    // Complete if agent has a home building set
    return agent.homeBuilding != null;
  }
}
