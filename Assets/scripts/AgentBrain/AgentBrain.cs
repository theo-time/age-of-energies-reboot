using System.Collections.Generic;
using UnityEngine;

public class AgentBrain
{
  private readonly Agent agent;
  private readonly AgentLogger logger;

  // Ordered by priority: index 0 = highest priority
  private readonly Need[] needs;

  // Resolved from Strategy.FulfilledNeedName at construction time
  private readonly Dictionary<string, Strategy> strategies;

  // Preserved task state per need — allows resuming interrupted work
  private readonly Dictionary<string, Task> activeTasks = new Dictionary<string, Task>();

  private Need currentNeed;
  private string lastLoggedNeedName; // Track to avoid duplicate logs
  private bool hasLoggedNoNeedsMessage; // Track to avoid duplicate logs when no needs are present

  public AgentBrain(Agent agent, GameConfig config)
  {
    this.agent = agent;
    this.logger = agent.logger;

    needs = new Need[]
    {
            new HungerNeed(config),   // highest priority
            new ShelterNeed()
    };

    // Each strategy self-declares the need it fulfils via FulfilledNeedName
    Strategy[] registeredStrategies = new Strategy[]
    {
            new ForageStrategy(),
            new SedentaryStrategy()
    };

    strategies = new Dictionary<string, Strategy>();
    foreach (Strategy strategy in registeredStrategies)
      strategies[strategy.FulfilledNeedName] = strategy;
  }

  public void Tick()
  {
    // If there is an active task that is still running for the need, keep executing it
    if (currentNeed != null &&
        activeTasks.TryGetValue(currentNeed.Name, out Task runningTask) &&
        !runningTask.IsComplete())
    {
      runningTask.Execute();
    }

    // No active task — re-evaluate needs
    // if (!hasLoggedNoNeedsMessage)
    //   AgentDebug.Log($"<{agent.name}>: evaluates needs.");
    Need unsatisfiedNeed = null;
    if (TimeManager.Instance != null && TimeManager.Instance.totalTicks % 100 == 0)
      unsatisfiedNeed = EvaluateNeeds();
    else
      return;

    if (unsatisfiedNeed == null)
    {
      // No active task — re-evaluate needs
      if (!hasLoggedNoNeedsMessage)
      {
        logger?.Log("has no needs to fulfil.");
        hasLoggedNoNeedsMessage = true;
      }
      currentNeed = null;
      return;
    }

    // Check if this is a new need
    if (currentNeed != unsatisfiedNeed)
    {
      logger?.Log($"has new need to fulfil: [{unsatisfiedNeed.Name}].");
      currentNeed = unsatisfiedNeed;
      lastLoggedNeedName = unsatisfiedNeed.Name;
      hasLoggedNoNeedsMessage = false;
    }

    // Create a fresh task only if none exists or the previous one already completed
    if (!activeTasks.TryGetValue(currentNeed.Name, out Task existingTask) || existingTask.IsComplete())
    {
      if (!strategies.TryGetValue(currentNeed.Name, out Strategy strategy))
      {
        logger?.LogWarning($"no strategy registered for need [{currentNeed.Name}].");
        return;
      }

      logger?.Log($"will use strategy [{strategy.GetType().Name}] to fulfil [{currentNeed.Name}].");
      Task newTask = strategy.GetRootTask(agent);
      activeTasks[currentNeed.Name] = newTask;
      logger?.Log($"sets task [{newTask.Name}] to fulfil [{currentNeed.Name}].");
    }

    activeTasks[currentNeed.Name].Execute();
  }

  // Returns the highest-priority unsatisfied need, or null if all are satisfied
  private Need EvaluateNeeds()
  {
    foreach (Need need in needs)
    {
      if (!need.IsFulfilled(agent))
        return need;
    }
    return null;
  }
}
