using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class AgentBrain
{
  public int brainTick { get; private set; } = 0;

  /// <summary>Simulation ticks since the last time the villager thought. Work done in between is proportional to it.</summary>
  public int ElapsedTicks { get; private set; }
  private int lastTickAge;

  private readonly Agent agent;
  private readonly AgentLogger logger;
  private readonly GameConfig config;
  public GameConfig Config => config;

  // Sorted by priority, most urgent first
  private readonly Need[] needs;

  // Resolved from Strategy.FulfilledNeedName at construction time
  private readonly Dictionary<string, Strategy> strategies;

  // Preserved task state per need — allows resuming interrupted work
  private readonly Dictionary<string, Task> activeTasks = new Dictionary<string, Task>();

  private Need currentNeed;
  private Task currentTask;

  public Task CurrentTask => currentTask;
  public Need CurrentNeed => currentNeed;

  public AgentBrain(Agent agent, GameConfig config)
  {
    this.agent = agent;
    this.logger = agent.logger;
    this.config = config;

    needs = new Need[]
    {
            new DepartureNeed(),
            new StarvationNeed(config),
            new ExhaustionNeed(config),
            new HungerNeed(),
            new RestNeed(),
            new WarmthNeed(config),
            new ShelterNeed(),
            new FoodReserveNeed(config),
            new JobNeed(),
            new PublicWorkNeed(),
    };
    System.Array.Sort(needs, (a, b) => a.Priority.CompareTo(b.Priority));

    // Each strategy self-declares the need it fulfils via FulfilledNeedName
    Strategy[] registeredStrategies = new Strategy[]
    {
            new DepartureStrategy(),
            new StarvationStrategy(),
            new ExhaustionStrategy(),
            new ForageStrategy(),
            new SedentaryStrategy(),
            new RestStrategy(),
            new WarmthStrategy(),
            new FoodReserveStrategy(),
            new JobStrategy(),
            new PublicWorkStrategy(),
    };

    strategies = new Dictionary<string, Strategy>();
    foreach (Strategy strategy in registeredStrategies)
      strategies[strategy.FulfilledNeedName] = strategy;
  }

  public void Tick()
  {
    brainTick++;
    ElapsedTicks = agent.age - lastTickAge;
    lastTickAge = agent.age;
    if (config?.debug.enableAgentStateLogs ?? true)
    {
      logger?.LogStateIfChanged(agent, currentNeed, currentTask);
    }

    // Execute current task if one exists
    if (currentTask != null)
    {
      // Continue executing current task
      bool taskComplete = currentTask.Execute();
      if (taskComplete)
      {
        logger?.LogInfo($"Task [{currentTask.name}] complete.");
        // Only clear from activeTasks if it was resumable
        if (currentTask.isResumable)
          activeTasks[currentTask.fulfilledNeed.Name] = null;
        currentTask = null;
        currentNeed = null;
        agent.stopMoving();
      }
    }

    // Evaluate needs every tick to check for higher priority interruptions
    Need newUnsatisfiedNeed = EvaluateNeeds(currentTask?.fulfilledNeed);

    // Check if a higher priority need has emerged that should interrupt current task
    if (newUnsatisfiedNeed != null)
    {
      if (currentTask != null)
        logger?.LogInfo($"Interrupting task [{currentTask.name}] due to higher priority need [{newUnsatisfiedNeed.Name}].");
      else
        logger?.LogInfo($"New unsatisfied need [{newUnsatisfiedNeed.Name}] detected.");
      agent.stopMoving();
      StartOrResumeTaskForNeed(newUnsatisfiedNeed);
    }

  }

  /// <summary>Forgets what the villager was doing, until Restart.</summary>
  public void Stop()
  {
    currentTask = null;
    currentNeed = null;
    agent.Knowledge.StopSearching();
    agent.stopMoving();
  }

  /// <summary>Thinks again from now on. The time in between was not work.</summary>
  public void Restart() => lastTickAge = agent.age;

  private void StartOrResumeTaskForNeed(Need need)
  {
    Task taskToStart = null;
    agent.Knowledge.StopSearching();

    // Check if we have a resumable task for this need
    if (activeTasks.TryGetValue(need.Name, out Task existingTask) && existingTask != null)
    {
      logger?.LogInfo($"Resuming existing task [{existingTask.name}] for need [{need.Name}].");
      taskToStart = existingTask;
    }
    else
    {
      // No existing task - create a new one from the appropriate strategy
      if (strategies.TryGetValue(need.Name, out Strategy strategy))
      {
        taskToStart = strategy.GetRootTask(agent, need);
        logger?.LogInfo($"Starting new task [{taskToStart.name}] for need [{need.Name}] using strategy [{strategy.GetType().Name}].");
        // Only track if resumable
        if (taskToStart.isResumable)
          activeTasks[need.Name] = taskToStart;
      }
      else
      {
        Debug.LogError($"No strategy found to fulfill need [{need.Name}].");
        return;
      }
    }

    currentTask = taskToStart;
  }

  // Returns the highest-priority unsatisfied need, or null if all are satisfied
  private Need EvaluateNeeds(Need currentNeed = null)
  {
    foreach (Need need in needs)
    {
      // Only a more urgent need can interrupt the current one, and all the following ones are less urgent
      if (currentNeed != null && need.Priority >= currentNeed.Priority)
        break;

      if (!need.IsFulfilled(agent))
        return need;
    }
    return null;
  }

  /// <summary>The villager was about to walk out of the map.</summary>
  public void OnHitBoundary()
  {
    if ((object)agent.targetTile != null)
      agent.moveTowardsTile(agent.targetTile);
    else
      agent.stopMoving();
  }

}
