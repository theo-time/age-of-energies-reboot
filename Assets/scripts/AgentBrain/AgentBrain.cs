using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class AgentBrain
{
  private const int ExplorationDirectionLockTicks = 800;
  private const int explorationCheckEachTick = 60;

  public int brainTick { get; private set; } = 0;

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

  public int? exploringSinceTick { get; private set; }
  public int? explorationLastCheckedTick { get; private set; }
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
            new HungerNeed(config),
            new RestNeed(config),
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
    if (config?.debug.enableAgentStateLogs ?? true)
    {
      logger?.LogStateIfChanged(agent, currentNeed, currentTask, exploringSinceTick, ExplorationDirectionLockTicks);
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

  private void StartOrResumeTaskForNeed(Need need)
  {
    Task taskToStart = null;
    exploringSinceTick = null; // Reset exploration state
    explorationLastCheckedTick = null;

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

  public Tile FindResource(ResourceType resourceName, int minAmount = 1)
  {

    // If in explorationMode, only search every N ticks to avoid excessive pathfinding while wandering
    if (explorationLastCheckedTick.HasValue && (agent.age - explorationLastCheckedTick.Value) <= explorationCheckEachTick)
    {
      // agent.logger?.LogInfo($"Currently exploring. Skipping resource search for {resourceName} this tick {explorationLastCheckedTick}/{agent.age}.");
      // Ensure agent keeps moving during exploration (in case stopMoving was called elsewhere)
      agent.SetIsMoving(true);
      return null;
    }

    // logger?.LogInfo($"Searching for nearby tiles with at least {minAmount} {resourceName}. last checked at tick {explorationLastCheckedTick}, now tick {agent.age}.");
    explorationLastCheckedTick = agent.age;

    Tile tileWithResource = GridEnvironment.Instance.FindClosestTile(agent.currentTile, 4, tile => tile.GetResourceAmount(resourceName) > minAmount && agent.MayUseTile(tile));
    if (tileWithResource != null)
    {
      // agent.logger?.LogInfo($"Resetting target tile to {tileWithResource.name} with {tileWithResource.GetResourceAmount(resourceName)} {resourceName} on it.");
      agent.setTargetTile(tileWithResource);
      exploringSinceTick = null;
      explorationLastCheckedTick = null;
      return tileWithResource;
    }

    // logger?.LogInfo($"No nearby tiles with resource {resourceName} found. Exploring randomly.");
    if (exploringSinceTick.HasValue && agent.age - exploringSinceTick.Value < ExplorationDirectionLockTicks)
    {
      // Keep moving in current direction
      agent.SetIsMoving(true);
      return null;
    }
    if (exploringSinceTick.HasValue)
      logger?.LogInfo($"Changing exploration direction for resource {resourceName} after {(agent.age - exploringSinceTick.Value).ToString()} ticks of exploration.");

    if (exploringSinceTick.HasValue)
      agent.SetMovementDirection(GetRandomExplorationDirectionInCone(agent.Direction));
    else
      agent.SetMovementDirection(GetRandomExplorationDirection());
    agent.SetIsMoving(true);  // Start moving in the exploration direction
    exploringSinceTick = agent.age;
    return null;
  }

  private Vector2 GetRandomExplorationDirection()
  {
    Vector2 randomDirection = Random.insideUnitCircle;
    if (randomDirection.sqrMagnitude <= 0.000001f)
    {
      randomDirection = Vector2.right;
    }

    return randomDirection.normalized;
  }

  public Vector2 GetRandomExplorationDirectionInCone(Vector2 forward, int angle = 90)
  {
    float halfAngle = angle / 2f;
    float randomAngle = Random.Range(-halfAngle, halfAngle);
    Quaternion rotation = Quaternion.Euler(0, 0, randomAngle);
    Vector2 randomDirection = rotation * forward;
    return randomDirection.normalized;
  }

  /// <summary>The villager was about to walk out of the map.</summary>
  public void OnHitBoundary()
  {
    if (exploringSinceTick.HasValue)
    {
      // Back inland, not along the edge
      Vector2 toCenter = new Vector2(config.environment.gridWidth, config.environment.gridHeight) * 0.5f - agent.gridPosition;
      agent.SetMovementDirection(GetRandomExplorationDirectionInCone(toCenter, 150));
    }
    else if ((object)agent.targetTile != null)
    {
      // A target was just found, and the villager still walks in the direction of the search
      agent.moveTowardsTile(agent.targetTile);
    }
    else
    {
      agent.stopMoving();
    }
  }

}