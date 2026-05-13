using UnityEngine;

/// <summary>
/// Task to set the agent as an inhabitant of a completed building.
/// Used after construction is complete.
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
    if (CheckIfComplete())
      return;

    // Get the building from context (set by ConstructBuildingTask)
    targetBuilding = context?.Get<Building>("CompletedBuilding");

    if (targetBuilding == null)
    {
      Debug.LogError("SetHomeTask: CompletedBuilding not found in context. This should have been set by ConstructBuildingTask.");
      return;
    }

    // Execute the action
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
