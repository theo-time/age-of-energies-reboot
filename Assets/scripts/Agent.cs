using UnityEngine;
using System.Collections.Generic;

public class Agent : MonoBehaviour
{
  public int age = 0;
  public float hunger = 0f; // Initialized from config
  public float energy = 100f; // Initialized from config

  public Tile homeTile;
  public Tile targetHomeTile;
  public Tile targetTile;
  public Tile currentTile;

  private Animator animator;

  // Home building with automatic cleanup
  private Building _homeBuilding;
  public Building homeBuilding
  {
    get => _homeBuilding;
    set
    {
      // Remove from previous building if exists
      if (_homeBuilding != null && _homeBuilding != value)
      {
        _homeBuilding.RemoveInhabitant(this);
      }
      _homeBuilding = value;
    }
  }

  public bool HasHome() => _homeBuilding != null;

  private bool _isInHome = false;
  public bool isInHome
  {
    get => _isInHome;
    set
    {
      if (_isInHome != value)
      {
        _isInHome = value;
        UpdateSpriteVisibility();
      }
    }
  }

  public bool isResting { get; set; } = false;

  public ResourceContainer resources = new ResourceContainer();
  public GridEnvironment GridEnvironment;

  // Grid position (simulation space - square grid)
  public Vector2 gridPosition;

  public bool IsMoving { get; private set; } = false;

  private Vector2 direction = new Vector2(0, 0);
  public Vector2 Direction => direction;
  private Population populationManager;

  // Sprite renderer for sorting order
  private SpriteRenderer spriteRenderer;
  private Transform cachedTransform;
  private float renderZ;
  private int lastSortingOrder = int.MinValue;
  private GridEnvironment gridEnvironmentRef;

  // Brain
  private AgentBrain brain;
  private int brainTickOffset; // Random offset to distribute brain computation across ticks

  // Debug
  public AgentLogger logger;

  // Config reference
  private GameConfig config;

  // Public config accessors
  public float HungerThreshold => config?.agent.hungerThreshold ?? 70f;
  public float EnergyThreshold => config?.agent.energyThreshold ?? 30f;
  public AgentBrain Brain => brain;

  public void Initialize(Population manager, int id, GameConfig gameConfig)
  {
    populationManager = manager;
    gameObject.name = "Agent_" + id;
    config = gameConfig;
    cachedTransform = transform;
    renderZ = cachedTransform.position.z;
    gridEnvironmentRef = GridEnvironment != null ? GridEnvironment : GridEnvironment.Instance;

    // Initialize from config with randomized starting hunger (±20%)
    float hungerVariation = gameConfig.agent.startingHunger * 0.2f;
    hunger = gameConfig.agent.startingHunger + Random.Range(-hungerVariation, hungerVariation);
    hunger = Mathf.Clamp(hunger, 0f, gameConfig.agent.maxHunger);

    // Initialize energy with randomized starting value (±20%)
    float energyVariation = gameConfig.agent.startingEnergy * 0.2f;
    energy = gameConfig.agent.startingEnergy + Random.Range(-energyVariation, energyVariation);
    energy = Mathf.Clamp(energy, 0f, gameConfig.agent.maxEnergy);

    // Random offset to distribute brain ticks across simulation ticks
    brainTickOffset = Random.Range(0, Mathf.Max(1, gameConfig.agent.brainTickRate));

    // Initialize grid position from spawn position (convert from isometric to grid space)
    Vector3 spawnPosition = cachedTransform.position;
    gridPosition = IsometricUtils.IsoToGrid(new Vector2(spawnPosition.x, spawnPosition.y));

    // Initialize brain and logger immediately at creation
    logger = new AgentLogger(this, config);
    brain = new AgentBrain(this, config);

    // Get sprite renderer for sorting
    spriteRenderer = cachedTransform.GetChild(0).GetComponent<SpriteRenderer>();
    if (spriteRenderer == null)
      Debug.LogError($"SpriteRenderer not found for agent {name}");

    // Get Animator on child object Sprite
    animator = cachedTransform.GetChild(0).GetComponent<Animator>();
    if (animator == null)
      Debug.LogError($"Animator not found for agent {name}");

    UpdateCurrentTile();
    UpdateSpriteVisibility();
  }

  void Start()
  {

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

    // Only decrease energy if not resting
    if (!isResting)
    {
      energy -= config.agent.energyDecreasePerTick;
    }

    // Log critical hunger state for debugging
    // if (hunger >= config.agent.hungerThreshold && age % 100 == 0)
    // {
    //   logger?.LogInfo($"Hunger status: {hunger:F1}/{config.agent.maxHunger} (threshold: {config.agent.hungerThreshold})");
    // }

    // Reproduce with probability (only if hunger is below threshold)
    if (hunger < config.agent.reproductionHungerThreshold && Random.value < config.agent.reproductionProbability && config.agent.enableReproduce)
    {
      Reproduce();
    }

    // Brain logic (optimized: only tick every N simulation ticks with random offset)
    if ((age + brainTickOffset) % config.agent.brainTickRate == 0)
    {
      brain.Tick();
    }
    // CRITICAL: if hunger or energy is critical, force brain tick regardless of schedule
    else if (hunger >= config.agent.maxHunger * 0.9f || energy <= config.agent.maxEnergy * 0.1f)
    {
      brain.Tick();
    }


    Move();
    CheckDeath();
  }

  public void Move()
  {
    // Movement logic in grid space (square grid simulation)
    Vector2 previousGridPosition = gridPosition;
    if (!IsMoving)
      return;

    // If inside a building, get out of the building first 
    if (isResting || isInHome)
    {
      Debug.LogError($"Agent {name} movement blocked because inside a building.");
      return;
    }

    gridPosition += direction * config.agent.moveSpeed;

    // Clamp grid position to grid bounds
    Vector2 clampedGridPosition = gridPosition;
    clampedGridPosition.x = Mathf.Clamp(gridPosition.x, 0, config.environment.gridWidth - 1);
    clampedGridPosition.y = Mathf.Clamp(gridPosition.y, 0, config.environment.gridHeight - 1);
    if (clampedGridPosition != gridPosition)
      brain.OnHitBoundary();
    gridPosition = clampedGridPosition;

    if ((gridPosition - previousGridPosition).sqrMagnitude <= 0.000001f)
      return; // No significant movement, skip position update

    // Project to isometric space for rendering
    Vector2 isoPos = IsometricUtils.GridToIso(gridPosition);
    cachedTransform.position = new Vector3(isoPos.x, isoPos.y, renderZ);

    // Update sorting order for proper overlap
    int sortingOrder = IsometricUtils.CalculateSortingOrder(isoPos);
    if (sortingOrder != lastSortingOrder)
    {
      spriteRenderer.sortingOrder = sortingOrder;
      lastSortingOrder = sortingOrder;
    }

    UpdateCurrentTile();
  }

  public void UpdateCurrentTile()
  {
    Tile newTile = gridEnvironmentRef.GetTileAtGridPos(gridPosition);
    if (newTile == null)
    {
      Debug.LogWarning($"Is on tile resolved to null at grid position ({gridPosition.x}, {gridPosition.y}) for agent {name}");
      return;
    }
    if (newTile != currentTile)
    {
      if (currentTile != null)
        currentTile.SetHasAgentOnIt(false);
      currentTile = newTile;
      currentTile.SetHasAgentOnIt(true);
    }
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
      if (Vector2.Distance(tile.GridPosition, gridPosition) <= 10f) // Adjust the radius as needed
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

  public void moveTowardsTile(Tile targetTile)
  {
    if (targetTile == null) return;

    // Exit building first
    if (isInHome && !ExitBuildingAction.Execute(this, homeBuilding))
    {
      Debug.LogError($"Failed to exit building {homeBuilding.name} for agent {name}");
      return;
    }

    // If is resting, stop resting first
    if (isResting)
    {
      RestAction.StopResting(this);
    }

    // Use grid position for direction calculation, not isometric projected position
    Vector2 targetGridPosition = targetTile.GridPosition;

    SetMovementDirection(targetGridPosition - gridPosition); // Normalized direction vector
    SetIsMoving(true);
  }

  public void SetMovementDirection(Vector2 newDirection)
  {
    direction = newDirection.normalized;
    Vector2 newIsoDirection = IsometricUtils.GridToIso(newDirection);

    animator.SetFloat("MoveX", newIsoDirection.x);
    animator.SetFloat("MoveY", newIsoDirection.y);
  }

  void CheckDeath()
  {
    if (config.agent.enableDie && (age >= config.agent.naturalDeathAge || hunger >= config.agent.maxHunger || energy <= 0))
    {
      // Log critical info before death for debugging
      string deathReason = age >= config.agent.naturalDeathAge ? "Old Age" :
                          hunger >= config.agent.maxHunger ? "Starvation" :
                          "Exhaustion";
      logger?.LogWarning($"DEATH IMMINENT ({deathReason}) - Age: {age}, Hunger: {hunger:F2}, Energy: {energy:F2}");
      Die(deathReason);
    }
  }

  void Die(string causeOfDeath = "Unknown")
  {
    // Clear state flags using centralized action
    if (isResting)
    {
      RestAction.StopResting(this);
    }

    // Remove from home building's inhabitants
    if (homeBuilding != null)
    {
      homeBuilding.RemoveInhabitant(this);

      // If agent was inside the building, remove them
      if (isInHome)
      {
        homeBuilding.RemoveAgentInside(this);
      }
    }

    if (populationManager != null)
    {
      populationManager.RemoveAgent(this, causeOfDeath);
    }
    logger?.LogInfo($"has died. Age: {age}, Hunger: {hunger}");
    clearTargetTile();
    Destroy(gameObject);
  }

  public void stopMoving()
  {
    SetIsMoving(false);
    clearTargetTile();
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
      populationManager.SpawnAgent(new Vector3(spawnIsoPos.x, spawnIsoPos.y, renderZ));
    }
  }

  public float GetBuildingSpeed()
  {
    return config.agent.buildingSpeed;
  }

  public void SetIsMoving(bool moving)
  {
    IsMoving = moving;
    // Awake if resting 
    if (isResting && moving)
    {
      RestAction.StopResting(this);
    }
    // Get out of building if moving while inside
    if (isInHome && moving)
    {
      ExitBuildingAction.Execute(this, homeBuilding);
    }
    animator.SetBool("isRunning", IsMoving);
  }

  /// <summary>
  /// Updates sprite and animator visibility based on whether agent is inside a building.
  /// Hides sprite when inside, shows when outside.
  /// </summary>
  private void UpdateSpriteVisibility()
  {
    if (spriteRenderer != null && animator != null)
    {
      bool shouldBeVisible = !_isInHome;
      spriteRenderer.enabled = shouldBeVisible;
      animator.enabled = shouldBeVisible;
    }
  }

}
