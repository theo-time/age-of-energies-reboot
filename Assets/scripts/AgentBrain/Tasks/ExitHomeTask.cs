using UnityEngine;

/// <summary>
/// Task for an agent to exit their home building.
/// </summary>
public class ExitHomeTask : Task
{
  public override TaskName name => TaskName.ExitHome;

  private bool hasAttempted = false;

  public ExitHomeTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
  }

  protected override void Perform()
  {
    if (hasAttempted)
      return;

    hasAttempted = true;

    // Agent must have a home building
    if (agent.homeBuilding == null)
    {
      agent.logger?.LogWarning("Cannot exit home: Agent has no home building");
      return;
    }

    // Execute exit building action
    bool success = ExitBuildingAction.Execute(agent, agent.homeBuilding);

    if (!success)
    {
      agent.logger?.LogWarning("Failed to exit home building");
    }
  }

  protected override bool CheckIfComplete()
  {
    // Complete once attempted (success or failure)
    return hasAttempted;
  }
}
