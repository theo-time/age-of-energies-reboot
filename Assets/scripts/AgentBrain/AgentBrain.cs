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
  private Task currentTask;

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
    // Execute current task if one exists
    if (currentTask != null)
    {
      bool taskComplete = currentTask.Execute();
      if (taskComplete)
      {
        activeTasks[currentNeed.Name] = null;
        currentTask = null;
        agent.stopMoving();
      }
    }

    // Evaluate needs
    Need unsatisfiedNeed = EvaluateNeeds();
    if (unsatisfiedNeed == null)
    {
      // No unsatisfied needs, do nothing or default behavior
      currentNeed = null;
      currentTask = null;
      return;
    }

    // If need changed, switch task
    if (currentNeed != unsatisfiedNeed)
    {
      if (unsatisfiedNeed != null && unsatisfiedNeed.Name == "Hunger" && agent.hunger > 90f)
      {
        logger?.LogWarning($"CRITICAL hunger detected ({agent.hunger:F1})! Switching to forage.");
      }
      else if (unsatisfiedNeed != null)
      {
        logger?.Log($"has new need to fulfil: [{unsatisfiedNeed.Name}].");
      }

      currentNeed = unsatisfiedNeed;

      // Try to resume existing task or create new one
      if (!activeTasks.TryGetValue(unsatisfiedNeed.Name, out Task existingTask) || existingTask == null)
      {
        if (!strategies.TryGetValue(unsatisfiedNeed.Name, out Strategy strategy))
        {
          logger?.LogWarning($"no strategy registered for need [{unsatisfiedNeed.Name}].");
          currentTask = null;
          return;
        }

        logger?.Log($"will use strategy [{strategy.GetType().Name}] to fulfil [{unsatisfiedNeed.Name}].");
        Task newTask = strategy.GetRootTask(agent);
        activeTasks[unsatisfiedNeed.Name] = newTask;
        currentTask = newTask;
        logger?.Log($"sets task [{newTask.Name}] to fulfil [{unsatisfiedNeed.Name}].");
      }
      else
      {
        // Resume existing task
        currentTask = existingTask;
        logger?.Log($"resuming task [{existingTask.Name}] for need [{unsatisfiedNeed.Name}].");
      }

    }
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
