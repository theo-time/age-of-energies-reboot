using UnityEngine;
using System.Collections.Generic;

public class Agent : MonoBehaviour, IGiftReceiver
{
  public int age = 0;
  public float hunger = 0f; // Initialized from config
  public float energy = 100f; // Initialized from config
  public float warmth = 100f; // Initialized from config. Only drops in winter, without a fire.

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
      // Fast null check: cast to object to bypass Unity's operator overload
      if ((object)_homeBuilding != null && _homeBuilding != value)
      {
        _homeBuilding.RemoveInhabitant(this);
      }
      _homeBuilding = value;
    }
  }

  public bool HasHome() => (object)_homeBuilding != null;

  // The house this agent is building for itself. Set only through ConstructionSite.SetOwner.
  [System.NonSerialized] public ConstructionSite homeSite;
  public bool HasHomeSite() => homeSite != null;

  // Set only through Workplace.AddWorker and RemoveWorker
  [System.NonSerialized] public Workplace workplace;
  public bool HasWorkplace() => (object)workplace != null;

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

  // The village this agent belongs to: its policy, its common store
  public Village Village { get; private set; }
  public TaxAccount TaxAccount { get; } = new TaxAccount();
  public Loyalty Loyalty { get; private set; }
  private int lastLoyaltyDay;
  [System.NonSerialized] public int nextStockingDay; // No search for winter food before this day
  private bool isLeavingMap;

  /// <summary>
  /// Whether this villager accepts to gather or settle on a tile. The forest law only binds those who still obey.
  /// </summary>
  public bool MayUseTile(Tile tile) => !Village.Policy.IsClosed(tile.GridPosition) || !Loyalty.Obeys;

  // Grid position (simulation space - square grid)
  public Vector2 gridPosition;

  public bool IsMoving = false;

  private Vector2 direction = new Vector2(0, 0);
  public Vector2 Direction => direction;
  private Population populationManager;

  // Sprite renderer for sorting order
  private SpriteRenderer spriteRenderer;
  private Transform cachedTransform;
  private float renderZ;
  private int lastSortingOrder = int.MinValue;
  private Vector2 lastRenderedGridPosition;
  private GridEnvironment gridEnvironmentRef;

  // Brain
  private AgentBrain brain;
  private int brainTickOffset; // Random offset to distribute brain computation across ticks

  /// <summary>What this villager knows about the land.</summary>
  public VillagerKnowledge Knowledge { get; private set; }

  /// <summary>The berries or the tree this villager is busy with.</summary>
  public GatheringWork Gathering { get; } = new GatheringWork();

  /// <summary>Whether the last moment of work was picking berries. Only for the animation.</summary>
  [System.NonSerialized] public bool IsPicking;
  private bool isShownPicking;

  /// <summary>Out of energy: asleep on the spot, and deaf to every need until there is enough to walk home.</summary>
  public bool HasCollapsed { get; private set; }

  /// <summary>From the moment it is time to go and rest, until energy is full again.</summary>
  public bool IsTired { get; private set; }

  /// <summary>Energy below which this villager would not get home without collapsing, with a margin. Grows with the distance.</summary>
  public float EnergyToReachHome
  {
    get
    {
      float walk = HasHome() ? Vector2.Distance(gridPosition, _homeBuilding.Tile.GridPosition) : 0f;
      return config.agent.exhaustedEnergy + walk / rates.WalkPerTick * rates.EnergyLossPerTick;
    }
  }

  /// <summary>A full rest is over.</summary>
  public void OnRested() => IsTired = false;

  // Debug
  public AgentLogger logger;

  // Config reference
  private GameConfig config;

  private GameCalendar calendar;
  private SimulationRates rates;

  /// <summary>1 = fine, 0 = dead: the worse of hunger and cold. Tiredness is told apart by energy.</summary>
  public float Health01 => Mathf.Clamp01(Mathf.Min(1f - hunger / config.agent.maxHunger, warmth / config.cold.maxWarmth));

  /// <summary>Whether this villager eats enough to have children: not when a meal is late.</summary>
  public bool IsFertile => hunger < HungerThreshold;

  // Public config accessors
  public SimulationRates Rates => rates;
  public float HungerThreshold => rates.HungryAt;
  public float StoreMealHungerThreshold => config.village.storeMealHungerThreshold;
  public float EnergyThreshold => config?.agent.energyThreshold ?? 30f;
  public AgentBrain Brain => brain;

  public void Initialize(Population manager, int id, GameConfig gameConfig)
  {
    populationManager = manager;
    Village = Village.Instance;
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

    warmth = gameConfig.cold.maxWarmth;
    calendar = TimeManager.Instance.Calendar;
    Loyalty = new Loyalty(gameConfig.loyalty);
    lastLoyaltyDay = calendar.Day;
    rates = TimeManager.Instance.Rates;

    // Random offset to distribute brain ticks across simulation ticks
    brainTickOffset = Random.Range(0, Mathf.Max(1, gameConfig.agent.brainTickRate));

    // Initialize grid position from spawn position (convert from isometric to grid space)
    Vector3 spawnPosition = cachedTransform.position;
    gridPosition = IsometricUtils.IsoToGrid(new Vector2(spawnPosition.x, spawnPosition.y));

    // Initialize brain and logger immediately at creation
    logger = new AgentLogger(this, config);
    brain = new AgentBrain(this, config);
    Knowledge = new VillagerKnowledge(this, config.knowledge, gridEnvironmentRef.Land, manager.VillagersByPlace, id);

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


  void LateUpdate()
  {
    if (IsPicking != isShownPicking)
    {
      isShownPicking = IsPicking;
      animator.SetBool("isPicking", IsPicking);
    }

    // Update rendering once per frame, after all simulation ticks
    UpdateRendering();
  }

  public void SimTick()
  {
    // Life logic 
    age += 1;
    hunger += rates.HungerPerTick;

    // Only decrease energy if not resting
    if (!isResting)
    {
      energy -= rates.EnergyLossPerTick;
    }

    if (IsInTheCold())
      warmth -= rates.WarmthLossPerTick;
    else if (warmth < config.cold.maxWarmth)
      warmth = Mathf.Min(warmth + rates.WarmthGainPerTick, config.cold.maxWarmth);

    if (calendar.Day != lastLoyaltyDay)
    {
      lastLoyaltyDay = calendar.Day;
      Loyalty.EndDay(hunger, !IsInTheCold(), HasHome(), Village.Policy.TaxRate);
    }

    // Reproduce with probability (only if hunger is below threshold)
    if (IsFertile && Random.value < rates.BirthChancePerTick && config.agent.enableReproduce)
    {
      Reproduce();
    }

    // Brain logic (optimized: only tick every N simulation ticks with random offset)
    if (energy <= 0f && !HasCollapsed)
      Collapse();

    if (HasCollapsed)
    {
      SleepOnTheSpot();
    }
    else if ((age + brainTickOffset) % config.agent.brainTickRate == 0)
    {
      IsPicking = false;
      IsTired |= energy < Mathf.Max(config.agent.energyThreshold, EnergyToReachHome);
      brain.Tick();
    }

    Move();
    if (isLeavingMap)
      Depart();
    else
      CheckDeath();
  }

  public void ReceiveGift(ResourceType resourceType, int amount, float loyalty)
  {
    resources.Add(resourceType, amount);
    Loyalty.Gain(loyalty);
  }

  /// <summary>
  /// Takes the agent out of the game at the end of this tick, alive.
  /// </summary>
  public void LeaveMap() => isLeavingMap = true;

  /// <summary>
  /// A fire at home keeps its people warm wherever they are: going out for food or wood is not deadly by itself.
  /// </summary>
  public bool IsInTheCold()
  {
    return config.cold.IsCold(calendar.Season) && !(HasHome() && _homeBuilding.Hearth != null && _homeBuilding.Hearth.IsLit);
  }

  public void Move()
  {
    if (!IsMoving)
      return;

    // If inside a building, get out of the building first 
    if (isResting || _isInHome)
    {
      Debug.LogError($"Agent {name} movement blocked because inside a building.");
      return;
    }

    gridPosition += direction * rates.WalkPerTick;

    // Clamp grid position to grid bounds
    // Tiles are at integer positions (0, 1, ..., gridWidth-1) with centered pivots
    // Each tile "owns" a 1x1 area centered on it: tile N covers (N-0.5) to (N+0.5)
    // Valid range: -0.4 to (gridWidth-0.6) allows reaching near edges while staying on valid tiles
    Vector2 clampedGridPosition = gridPosition;
    clampedGridPosition.x = Mathf.Clamp(gridPosition.x, -0.4f, config.environment.gridWidth - 0.6f);
    clampedGridPosition.y = Mathf.Clamp(gridPosition.y, -0.4f, config.environment.gridHeight - 0.6f);
    if (clampedGridPosition.x != gridPosition.x || clampedGridPosition.y != gridPosition.y)
      brain.OnHitBoundary();
    gridPosition = clampedGridPosition;

    UpdateCurrentTile();
  }

  private void UpdateRendering()
  {
    // Skip if the drawn position is already up to date. Do not test IsMoving here: an agent can move
    // and stop within the same frame when several ticks run per frame.
    if (lastSortingOrder != int.MinValue
        && gridPosition.x == lastRenderedGridPosition.x && gridPosition.y == lastRenderedGridPosition.y) return;
    lastRenderedGridPosition = gridPosition;

    // Project grid position to isometric space for rendering
    Vector2 isoPos = IsometricUtils.GridToIso(gridPosition);
    cachedTransform.position = new Vector3(isoPos.x, isoPos.y, renderZ);

    // Update sorting order for proper overlap
    int sortingOrder = IsometricUtils.CalculateSortingOrder(isoPos);
    if (sortingOrder != lastSortingOrder)
    {
      spriteRenderer.sortingOrder = sortingOrder;
      lastSortingOrder = sortingOrder;
    }
  }

  public void UpdateCurrentTile()
  {
    Tile newTile = gridEnvironmentRef.GetTileAtGridPosFast(gridPosition);
    // Fast null check: cast to object to bypass Unity's operator overload
    if ((object)newTile == null)
    {
      Debug.LogError($"Is on tile resolved to null at grid position ({gridPosition.x}, {gridPosition.y}) for agent {name}");
      return;
    }
    if ((object)newTile == (object)currentTile)
      return;
    currentTile = newTile;
    Knowledge.OnTileChanged(newTile);
  }

  public void ChooseHomePosition()
  {
    Building center = Village.Works.Center;
    targetHomeTile = center != null ? HomeSiteChooser.Choose(this, center.Tile, config.settlement) : null;
    // No centre, or no room left around it: settle close to where they are
    if (targetHomeTile == null)
      targetHomeTile = GridEnvironment.Instance.GetAvailableTileForHome(this);

    // Debug.Log($"<{gameObject.name}>: a choisi la tile {chosenTile.name} comme objectif.");
  }

  public void moveTowardsTile(Tile targetTile)
  {
    // Fast null check: cast to object to bypass Unity's operator overload
    if ((object)targetTile == null) return;

    // Exit building first
    if (_isInHome && !ExitBuildingAction.Execute(this, homeBuilding))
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
    // Convert grid direction to isometric direction for animator (NOT a position conversion!)
    Vector2 newIsoDirection = IsometricUtils.GridDirToIsoDir(direction);

    animator.SetFloat("MoveX", newIsoDirection.x);
    animator.SetFloat("MoveY", newIsoDirection.y);
  }

  private void Collapse()
  {
    HasCollapsed = true;
    IsPicking = false;
    energy = 0f;
    brain.Stop();
    RestAction.StartResting(this);
    populationManager.RecordCollapse(this);
  }

  // Not a choice, so not a task: the brain only gets a say once awake
  private void SleepOnTheSpot()
  {
    RestAction.Execute(this, 1, config);
    if (energy < config.agent.energyThreshold)
      return;
    HasCollapsed = false;
    RestAction.StopResting(this);
    brain.Restart();
  }

  void CheckDeath()
  {
    if (config.agent.enableDie && (age >= rates.LifespanTicks || hunger >= config.agent.maxHunger || warmth <= 0))
    {
      // Log critical info before death for debugging
      string deathReason = age >= rates.LifespanTicks ? "Old Age" :
                          hunger >= config.agent.maxHunger ? "Starvation" :
                          "Cold";
      logger?.LogWarning($"DEATH IMMINENT ({deathReason}) - Age: {age}, Hunger: {hunger:F2}, Warmth: {warmth:F2}, Energy: {energy:F2}");
      Die(deathReason);
    }
  }

  void Die(string causeOfDeath = "Unknown")
  {
    LeaveEverything();
    populationManager.RecordDeath(this, causeOfDeath);
    logger?.LogInfo($"has died. Age: {age}, Hunger: {hunger}");
    Destroy(gameObject);
  }

  void Depart()
  {
    LeaveEverything();
    populationManager.RecordDeparture(this);
    logger?.LogInfo($"has left the village. Age: {age}, Loyalty: {Loyalty.Value:F0}");
    Destroy(gameObject);
  }

  // Frees every place this agent holds in the world, before it goes
  private void LeaveEverything()
  {
    Knowledge.OnGone();

    // Clear state flags using centralized action
    if (isResting)
    {
      RestAction.StopResting(this);
    }

    // Remove from home building's inhabitants
    // Fast null check: cast to object to bypass Unity's operator overload
    if ((object)homeBuilding != null)
    {
      homeBuilding.RemoveInhabitant(this);

      // If agent was inside the building, remove them
      if (_isInHome)
      {
        homeBuilding.RemoveAgentInside(this);
      }
    }

    // An unfinished house stays on the map: someone else can claim it
    if (HasHomeSite())
      homeSite.SetOwner(null);

    if (HasWorkplace())
      workplace.RemoveWorker(this);

    clearTargetTile();
  }

  public void stopMoving()
  {
    SetIsMoving(false);
    clearTargetTile();
  }

  public void setTargetTile(Tile tile)
  {
    // Fast null check: cast to object to bypass Unity's operator overload
    if ((object)tile == null)
    {
      Debug.LogError("Attempted to set target tile to null for agent " + gameObject.name);
      return;
    }
    targetTile = tile;
  }

  public void clearTargetTile()
  {
    targetTile = null;
  }

  public bool IsOnTile(Tile tile)
  {
    // Fast null checks: cast to object to bypass Unity's operator overload
    if ((object)tile == null) return false;
    // Each grid cell has a single Tile instance, so comparing references is enough
    return (object)currentTile == (object)tile;
  }

  public void Reproduce()
  {
    if (populationManager != null)
    {
      // Spawn offspring at current grid position (will be projected to isometric by new agent)
      Vector2 spawnIsoPos = IsometricUtils.GridToIso(gridPosition);
      populationManager.RecordBirth(new Vector3(spawnIsoPos.x, spawnIsoPos.y, renderZ));
    }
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
    if (_isInHome && moving)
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
