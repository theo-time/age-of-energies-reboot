using UnityEngine;

/// <summary>
/// Task for an agent to enter their home building.
/// Requires agent to be within 3/4 tile width from the home building.
/// </summary>
public class EnterHomeTask : Task
{
  public override TaskName name => TaskName.EnterHome;

  private GameConfig config;
  private bool hasAttempted = false;

  public EnterHomeTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    config = agent.Brain.Config;
  }

  protected override void Perform()
  {
    if (hasAttempted)
      return;

    hasAttempted = true;

    // Agent must have a home building
    if (agent.homeBuilding == null)
    {
      agent.logger?.LogWarning("Cannot enter home: Agent has no home building");
      return;
    }

    // Stop moving before entering
    agent.stopMoving();

    // Execute enter building action
    bool success = EnterBuildingAction.Execute(agent, agent.homeBuilding, config.environment.tileSize);

    if (!success)
    {
      agent.logger?.LogWarning("Failed to enter home building");
    }
  }

  protected override bool CheckIfComplete()
  {
    // Complete once attempted (success or failure)
    return hasAttempted;
  }
}
