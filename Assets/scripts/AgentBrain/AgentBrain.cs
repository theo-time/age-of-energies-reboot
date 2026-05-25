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

  // Ordered by priority: index 0 = highest priority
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
            new HungerNeed(config),   // priority 1: highest priority
            new RestNeed(config),     // priority 2
            new ShelterNeed(),        // priority 3
    };

    // Each strategy self-declares the need it fulfils via FulfilledNeedName
    Strategy[] registeredStrategies = new Strategy[]
    {
            new ForageStrategy(),
            new SedentaryStrategy(),
            new RestStrategy()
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
  // If currentNeed is provided, only checks needs with higher priority (lower number) for performance
  private Need EvaluateNeeds(Need currentNeed = null)
  {
    int minPriority = currentNeed?.Priority ?? int.MaxValue;

    foreach (Need need in needs)
    {
      // Only check needs with higher priority than current
      if (need.Priority >= minPriority)
        continue;

      if (!need.IsFulfilled(agent))
        return need;
    }
    return null;
  }

  public Tile FindResource(string resourceName, int minAmount = 1)
  {

    // If in explorationMode, only search every N ticks to avoid excessive pathfinding while wandering
    if (explorationLastCheckedTick.HasValue && (agent.age - explorationLastCheckedTick.Value) <= explorationCheckEachTick)
    {
      // agent.logger?.LogInfo($"Currently exploring. Skipping resource search for {resourceName} this tick {explorationLastCheckedTick}/{agent.age}.");
      // Ensure agent keeps moving during exploration (in case stopMoving was called elsewhere)
      agent.SetIsMoving(true);
      return null;
    }

    // Fast null check: cast to object to bypass Unity's operator overload
    if ((object)agent.currentTile == null)
    {
      logger?.LogWarning($"cannot search resource [{resourceName}] because currentTile is null.");
      return null;
    }

    logger?.LogInfo($"Searching for nearby tiles with at least {minAmount} {resourceName}. last checked at tick {explorationLastCheckedTick}, now tick {agent.age}.");
    explorationLastCheckedTick = agent.age;
    List<Tile> neighboringTiles = GridEnvironment.Instance.GetNeighboringTiles(agent.currentTile, 4);
    List<Tile> tilesWithResource = new List<Tile>();

    foreach (Tile tile in neighboringTiles)
    {
      if (tile.GetResourceAmount(resourceName) > minAmount)
      {
        tilesWithResource.Add(tile);
      }
    }

    if (tilesWithResource.Count == 0)
    {

      logger?.LogInfo($"No nearby tiles with resource {resourceName} found. Exploring randomly.");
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

    Tile chosenTile = tilesWithResource[Random.Range(0, tilesWithResource.Count)];
    agent.logger?.LogInfo($"Resetting target tile to {chosenTile.name} with {chosenTile.GetResourceAmount(resourceName)} {resourceName} on it.");
    agent.setTargetTile(chosenTile);
    exploringSinceTick = null;
    explorationLastCheckedTick = null;
    return chosenTile;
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

  public void OnHitBoundary()
  {
    if (exploringSinceTick.HasValue)
    {
      agent.SetMovementDirection(GetRandomExplorationDirection());
    }
    else
    {
      Debug.LogWarning($"Agent {agent.name} has hit a boundary outside of exploration mode at tick {agent.age}");
      Debug.LogWarning($"Agent position: {agent.transform.position}, current tile: {agent.currentTile?.name}, target tile: {agent.targetTile?.name}");
      // Log agent direction, isMoving state, and current task for debugging
      Debug.LogWarning($"Agent direction: {agent.Direction}, isMoving: {agent.IsMoving}");
      if (currentTask != null)
        Debug.LogError($"Current task: {currentTask.name}, fulfilled need: {currentTask.fulfilledNeed.Name}");
      else
        Debug.LogError("No current task.");
    }
  }

}