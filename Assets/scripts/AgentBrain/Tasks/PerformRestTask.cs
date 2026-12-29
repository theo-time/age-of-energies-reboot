using UnityEngine;

/// <summary>
/// Task for an agent to rest in place and restore energy.
/// Uses RestAction to apply the appropriate energy restoration rate
/// based on whether the agent is inside a home or not.
/// </summary>
public class PerformRestTask : Task
{
  public override TaskName name => TaskName.PerformRest;

  private GameConfig config;
  private bool hasStartedResting = false;

  public PerformRestTask(Agent agent, TaskContext context = null) : base(agent, context)
  {
    config = agent.Brain.Config;
  }

  protected override void Perform()
  {
    // Start resting if not already started
    if (!hasStartedResting)
    {
      RestAction.StartResting(agent);
      string location = agent.isInHome ? "inside home" : "outside";
      agent.logger?.LogInfo($"Started resting {location} to recover energy.");
      hasStartedResting = true;
    }

    // Restore energy using RestAction
    RestAction.Execute(agent, agent.Brain.ElapsedTicks, config);
  }

  protected override bool CheckIfComplete()
  {
    bool isComplete = RestAction.IsFullyRested(agent, config);

    // Stop resting when complete
    if (isComplete)
    {
      RestAction.StopResting(agent);
      agent.logger?.LogInfo("Finished resting.");
    }

    return isComplete;
  }
}
