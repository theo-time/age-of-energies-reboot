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
  private Vector2 direction = new Vector2(0, 0);
  private Population populationManager;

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

    // Initialize brain and logger immediately at creation
    logger = new AgentLogger(this);
    brain = new AgentBrain(this, config);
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
    //   logger?.Log($"Hunger status: {hunger:F1}/{config.agent.maxHunger} (threshold: {config.agent.hungerThreshold})");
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

    // Movement logic
    transform.position += new Vector3(direction.x, direction.y, 0) * config.agent.moveSpeed;
    currentTile = GridEnvironment.Instance.GetTileAtPixelPos(new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.y)));

    // Debug.Log($"Agent is at position {transform.position} on tile {currentTile?.name ?? "null"} and target tile {targetHomeTile?.name ?? "null"}");

    // Ensure the agent stays within a certain range
    transform.position = new Vector3(
          Mathf.Clamp(transform.position.x, 0, config.environment.gridWidth - config.environment.tileSize),
          Mathf.Clamp(transform.position.y, 0, config.environment.gridHeight - config.environment.tileSize),
          transform.position.z
      );


    CheckDeath();
  }

  public void ChooseHomePosition()
  {
    Debug.LogWarning("<" + gameObject.name + ">: choosing a home position.");
    List<Tile> availableTiles = GridEnvironment.Instance.GetAvailableTilesForHome(this);

    if (availableTiles == null || availableTiles.Count == 0)
      return;

    // Choisir une tile aléatoire dans les tile disponibles à proximité (par exemple, dans un rayon de 5 tiles)
    List<Tile> nearbyTiles = new List<Tile>();
    foreach (Tile tile in availableTiles)
    {
      if (Vector2.Distance(tile.WorldPosition, transform.position) <= 10f) // Adjust the radius as needed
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

    Debug.Log($"<{gameObject.name}>: a choisi la tile {chosenTile.name} comme objectif.");
  }

  public void moveTowardsTile(Tile target)
  {
    if (target == null) return;

    Vector2 targetPosition = target.WorldPosition;
    Vector2 currentPosition = transform.position;

    direction = (targetPosition - currentPosition).normalized; // Normalized direction vector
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

    Debug.Log($"Agent {gameObject.name} a trouvé la ressource {resourceName} sur la tile {chosenTile.name}.");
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
    logger?.Log($"has died. Age: {age}, Hunger: {hunger}");
    clearTargetTile();
    Destroy(gameObject);
  }

  public void stopMoving()
  {
    Debug.Log($"<{gameObject.name}>: stopping movement.");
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
    Debug.Log("Agent " + gameObject.name + " is setting target tile to " + tile.name);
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
      populationManager.SpawnAgent(transform.position);
    }
  }

  public float GetBuildingSpeed()
  {
    return config.agent.buildingSpeed;
  }

}
