using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class AgentBrain
{
  private readonly Agent agent;
  private readonly AgentLogger logger;
  private readonly GameConfig config;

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
    this.config = config;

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
    if (config?.debug.enableAgentStateLogs ?? true)
    {
      LogAgentState();
    }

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

      logger?.LogInfo("all needs are satisfied, no action required.");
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
        logger?.LogInfo($"has new need to fulfil: [{unsatisfiedNeed.Name}].");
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

        logger?.LogInfo($"will use strategy [{strategy.GetType().Name}] to fulfil [{unsatisfiedNeed.Name}].");
        Task newTask = strategy.GetRootTask(agent);
        activeTasks[unsatisfiedNeed.Name] = newTask;
        currentTask = newTask;
        logger?.LogInfo($"sets task [{newTask.Name}] to fulfil [{unsatisfiedNeed.Name}].");
      }
      else
      {
        // Resume existing task
        currentTask = existingTask;
        logger?.LogInfo($"resuming task [{existingTask.Name}] for need [{unsatisfiedNeed.Name}].");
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

  private void LogAgentState()
  {
    string needName = currentNeed != null ? currentNeed.Name : "none";
    string taskName = currentTask != null ? currentTask.Name : "none";
    logger?.LogInfo($"[State] Hunger: {agent.hunger:F1} | Need: {needName} | Task: {taskName}");

    // Log resources if agent has any
    var resources = agent.resources.getResources();
    if (resources.Count > 0)
    {
      string resourcesStr = string.Join(", ", System.Linq.Enumerable.Select(resources, kvp => $"{kvp.Key}: {kvp.Value}"));
      logger?.LogInfo($"[Resources] {resourcesStr}");
    }
  }
}
