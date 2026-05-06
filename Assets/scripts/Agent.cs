using UnityEngine;
using System.Collections.Generic; // Needed for List

public class Agent : MonoBehaviour
{
  public int age = 0;
  public float hunger = 0f; // Initialized from config

  public Tile homeTile;
  public Tile targetHomeTile;
  public Tile targetTile;
  public Tile currentTile;

  public ResourceContainer resources = new ResourceContainer();
  public GridEnvironment GridEnvironment;

  // Grid position (simulation space - square grid)
  private Vector2 gridPosition;
  private Vector2 direction = new Vector2(0, 0);
  private Population populationManager;

  // Sprite renderer for sorting order
  private SpriteRenderer spriteRenderer;

  // Brain
  private AgentBrain brain;
  private int brainTickOffset; // Random offset to distribute brain computation across ticks

  // Debug
  public AgentLogger logger;

  // Config reference
  private GameConfig config;

  // Public config accessors
  public float HungerThreshold => config?.agent.hungerThreshold ?? 70f;

  public void Initialize(Population manager, int id, GameConfig gameConfig)
  {
    populationManager = manager;
    gameObject.name = "Agent_" + id;
    config = gameConfig;

    // Initialize from config with randomized starting hunger (±20%)
    float hungerVariation = gameConfig.agent.startingHunger * 0.2f;
    hunger = gameConfig.agent.startingHunger + Random.Range(-hungerVariation, hungerVariation);
    hunger = Mathf.Clamp(hunger, 0f, gameConfig.agent.maxHunger);

    // Random offset to distribute brain ticks across simulation ticks
    brainTickOffset = Random.Range(0, Mathf.Max(1, gameConfig.agent.brainTickRate));

    // Initialize grid position from spawn position (convert from isometric to grid space)
    gridPosition = IsometricUtils.IsoToGrid(new Vector2(transform.position.x, transform.position.y));

    // Initialize brain and logger immediately at creation
    logger = new AgentLogger(this, config);
    brain = new AgentBrain(this, config);

    // Get sprite renderer for sorting
    spriteRenderer = this.transform.GetChild(0).GetComponent<SpriteRenderer>();
  }

  void Start()
  {
    // Initialize is already called in SpawnAgent, nothing needed here
  }

  void Update()
  {
    // Fallback mode: if no time manager is active, tick once per rendered frame.
    if (TimeManager.Instance == null)
    {
      SimTick();
    }
  }

  public void SimTick()
  {
    // Life logic 
    age += 1;
    hunger += config.agent.hungerIncreasePerTick;

    // Log critical hunger state for debugging
    // if (hunger >= config.agent.hungerThreshold && age % 100 == 0)
    // {
    //   logger?.LogInfo($"Hunger status: {hunger:F1}/{config.agent.maxHunger} (threshold: {config.agent.hungerThreshold})");
    // }

    // Reproduce with probability (only if hunger is below threshold)
    if (hunger < config.agent.reproductionHungerThreshold && Random.value < config.agent.reproductionProbability)
    {
      Reproduce();
    }

    // Brain logic (optimized: only tick every N simulation ticks with random offset)
    if ((age + brainTickOffset) % config.agent.brainTickRate == 0)
    {
      brain.Tick();
    }
    // CRITICAL: if hunger is near death, force brain tick regardless of schedule
    else if (hunger >= config.agent.maxHunger * 0.9f)
    {
      brain.Tick();
    }

    // Movement logic in grid space (square grid simulation)
    gridPosition += direction * config.agent.moveSpeed;

    // Clamp grid position to grid bounds
    gridPosition.x = Mathf.Clamp(gridPosition.x, 0, config.environment.gridWidth - 1);
    gridPosition.y = Mathf.Clamp(gridPosition.y, 0, config.environment.gridHeight - 1);

    // Project to isometric space for rendering
    Vector2 isoPos = IsometricUtils.GridToIso(gridPosition);
    transform.position = new Vector3(isoPos.x, isoPos.y, transform.position.z);

    // Update sorting order for proper overlap
    if (spriteRenderer != null)
    {
      spriteRenderer.sortingOrder = IsometricUtils.CalculateSortingOrder(isoPos);
    }

    // TODO: optimize by only checking current tile when agent has moved a certain distance or after a certain time interval or only when needed for decision making (e.g. when looking for resources or building)
    Tile newTile = GridEnvironment.Instance.GetTileAtWorldPos(transform.position);
    // if (newTile != currentTile)
    // {
    //   if (currentTile != null)
    //     currentTile.hasAgentOnIt = false; // Clear old tile occupation
    currentTile = newTile;
    //   currentTile.hasAgentOnIt = true; // Mark tile as occupied by agent (for resource gathering and building)  
    // }

    CheckDeath();
  }

  public void ChooseHomePosition()
  {
    List<Tile> availableTiles = GridEnvironment.Instance.GetAvailableTilesForHome(this);

    if (availableTiles == null || availableTiles.Count == 0)
      return;

    // Choisir une tile aléatoire dans les tile disponibles à proximité (par exemple, dans un rayon de 5 tiles)
    List<Tile> nearbyTiles = new List<Tile>();
    foreach (Tile tile in availableTiles)
    {
      if (Vector2.Distance(tile.WorldPosition, gridPosition) <= 10f) // Adjust the radius as needed
      {
        nearbyTiles.Add(tile);
      }
    }
    if (nearbyTiles.Count == 0)
    {
      Debug.LogWarning("No nearby tiles found for agent " + gameObject.name);
      return;
    }
    Tile chosenTile = nearbyTiles[Random.Range(0, nearbyTiles.Count)];


    // Assigner et marquer
    targetHomeTile = chosenTile;

    // Debug.Log($"<{gameObject.name}>: a choisi la tile {chosenTile.name} comme objectif.");
  }

  public void moveTowardsTile(Tile target)
  {
    if (target == null) return;

    // Use grid position for direction calculation, not isometric projected position
    Vector2 targetGridPosition = target.WorldPosition;

    direction = (targetGridPosition - gridPosition).normalized; // Normalized direction vector
  }

  public Tile findResource(string resourceName)
  {
    List<Tile> neighboringTiles = GridEnvironment.Instance.GetNeighboringTiles(currentTile, 4);
    List<Tile> tilesWithResource = new List<Tile>();

    // Debug.Log($"neighboringTiles count: {neighboringTiles.Count}");
    foreach (Tile tile in neighboringTiles)
    {
      if (tile.Resources.GetAmount(resourceName) > 0)
      {
        // Debug.Log($"Tile {tile.name} has resource {resourceName} with amount: {tile.Resources.GetAmount(resourceName)}");
        tilesWithResource.Add(tile);
      }
    }
    // Debug.Log($"tilesWithResource count: {tilesWithResource.Count}");

    if (tilesWithResource == null || tilesWithResource.Count == 0)
      return null;

    // Choisir une tile aléatoire avec la ressource
    Tile chosenTile = tilesWithResource[Random.Range(0, tilesWithResource.Count)];
    setTargetTile(chosenTile);

    // Debug.Log($"Agent {gameObject.name} a trouvé la ressource {resourceName} sur la tile {chosenTile.name}.");
    return chosenTile;
  }

  void CheckDeath()
  {
    if (age >= config.agent.naturalDeathAge || hunger >= config.agent.maxHunger)
    {
      // Log critical info before death for debugging
      logger?.LogWarning($"DEATH IMMINENT - Age: {age}, Hunger: {hunger:F2}");
      Die();
    }
  }

  void Die()
  {
    if (populationManager != null)
    {
      populationManager.RemoveAgent(this);
    }
    logger?.LogInfo($"has died. Age: {age}, Hunger: {hunger}");
    clearTargetTile();
    Destroy(gameObject);
  }

  public void stopMoving()
  {
    clearTargetTile();
    direction = Vector2.zero; // Stop movement
  }

  public void setTargetTile(Tile tile)
  {
    if (tile == null)
    {
      Debug.LogError("Attempted to set target tile to null for agent " + gameObject.name);
      return;
    }
    clearTargetTile();
    targetTile = tile;
    targetTile.SetTarget();
  }

  public void clearTargetTile()
  {
    if (targetTile != null)
    {
      targetTile.ClearTarget();
      targetTile = null;
    }
  }

  public bool IsOnTile(Tile tile)
  {
    if (tile == null) return false;
    return currentTile != null && currentTile.GridPosition == tile.GridPosition;
  }

  public void Reproduce()
  {
    if (populationManager != null)
    {
      // Spawn offspring at current grid position (will be projected to isometric by new agent)
      Vector2 spawnIsoPos = IsometricUtils.GridToIso(gridPosition);
      populationManager.SpawnAgent(new Vector3(spawnIsoPos.x, spawnIsoPos.y, transform.position.z));
    }
  }

  public float GetBuildingSpeed()
  {
    return config.agent.buildingSpeed;
  }

}
