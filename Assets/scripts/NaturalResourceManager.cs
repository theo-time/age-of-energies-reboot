using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages natural resource replenishment across the grid environment.
/// Uses batching to distribute computational load over multiple ticks.
/// </summary>
[DefaultExecutionOrder(-50)]
public class NaturalResourceManager : MonoBehaviour
{
  [SerializeField] private GameConfig config;
  private GridEnvironment gridEnvironment;

  public static NaturalResourceManager Instance { get; private set; }

  // Batch management - tiles are divided into batches with staggered update offsets
  private List<Tile>[] tileBatches;
  private int batchCount;
  private int replenishmentInterval;

  // Cache of resource types and their max amounts
  private Dictionary<ResourceType, int> resourceMaxAmounts;

  void Awake()
  {
    // Singleton setup
    if (Instance != null && Instance != this)
    {
      Destroy(gameObject);
      return;
    }
    Instance = this;
  }

  void Start()
  {
    if (config == null)
    {
      Debug.LogError("NaturalResourceManager: GameConfig is not assigned!");
      return;
    }

    gridEnvironment = GridEnvironment.Instance;

    if (gridEnvironment == null)
    {
      Debug.LogError("NaturalResourceManager: GridEnvironment is not assigned!");
      return;
    }

    // We divide the replenishment interval by batch count to determine how often a batch should be processed.
    replenishmentInterval = (int)Mathf.Max(1, TimeManager.Instance.Rates.TicksPerYear / config.environment.regrowthChecksPerYear / config.environment.replenishmentBatchCount);
    batchCount = config.environment.replenishmentBatchCount;

    // Initialize resource max amounts lookup
    InitializeResourceMaxAmounts();

    // Initialize tile batches
    InitializeTileBatches();

    // Subscribe to simulation ticks
    if (TimeManager.Instance != null)
    {
      TimeManager.Instance.OnSimulationTick += OnSimulationTick;
    }
    else
    {
      Debug.LogWarning("NaturalResourceManager: TimeManager instance not found. Resource replenishment will not work.");
    }
  }

  void OnDestroy()
  {
    // Unsubscribe from simulation ticks
    if (TimeManager.Instance != null)
    {
      TimeManager.Instance.OnSimulationTick -= OnSimulationTick;
    }
  }

  /// <summary>
  /// Initialize the resource max amounts dictionary for quick lookup.
  /// </summary>
  private void InitializeResourceMaxAmounts()
  {
    resourceMaxAmounts = new Dictionary<ResourceType, int>
    {
      { ResourceType.Wood, config.environment.woodAmount },
      { ResourceType.Berries, config.environment.berriesAmount }
    };
  }

  /// <summary>
  /// Initialize tile batches by distributing all tiles across batches.
  /// Each batch will be updated at different tick offsets to spread CPU load.
  /// </summary>
  private void InitializeTileBatches()
  {
    // Get all tiles from the grid
    List<Tile> allTiles = gridEnvironment.GetAllTiles();

    if (allTiles.Count == 0)
    {
      Debug.LogWarning("NaturalResourceManager: No tiles found in grid environment.");
      return;
    }

    // Initialize batch arrays
    tileBatches = new List<Tile>[batchCount];
    for (int i = 0; i < batchCount; i++)
    {
      tileBatches[i] = new List<Tile>();
    }

    // Shuffle tiles randomly to avoid spatial clustering in batches
    ShuffleTiles(allTiles);

    // Distribute tiles across batches using round-robin after shuffling
    // This ensures even distribution while maintaining randomness
    for (int i = 0; i < allTiles.Count; i++)
    {
      int batchIndex = i % batchCount;
      tileBatches[batchIndex].Add(allTiles[i]);
    }

    Debug.Log($"NaturalResourceManager: Initialized {batchCount} batches with {allTiles.Count} total tiles " +
              $"(~{allTiles.Count / batchCount} tiles per batch). Replenishment interval: {replenishmentInterval} ticks.");
  }

  /// <summary>
  /// Fisher-Yates shuffle algorithm for randomizing tile order.
  /// </summary>
  private void ShuffleTiles(List<Tile> tiles)
  {
    for (int i = tiles.Count - 1; i > 0; i--)
    {
      int randomIndex = Random.Range(0, i + 1);
      Tile temp = tiles[i];
      tiles[i] = tiles[randomIndex];
      tiles[randomIndex] = temp;
    }
  }

  /// <summary>
  /// Called every simulation tick. Determines which batch to process based on current tick.
  /// </summary>
  private void OnSimulationTick(long currentTick)
  {

    // Check if it's time to run replenishment
    if (currentTick % replenishmentInterval != 0)
      return;

    // Nothing grows back in some seasons (winter by default). Batches skipped here wait for their next turn.
    float seasonMultiplier = config.calendar.GetRegrowthMultiplier(TimeManager.Instance.Calendar.Season);
    if (seasonMultiplier <= 0f)
      return;

    // Determine which batch to process this replenishment cycle
    // This ensures each batch gets processed at different times
    int batchIndex = (int)((currentTick / replenishmentInterval) % batchCount);

    // Debug.Log($"T{currentTick} [NaturalResourceManager] : Processing batch {batchIndex}/{batchCount} ");

    // Process the selected batch
    ProcessTileBatch(tileBatches[batchIndex], seasonMultiplier);
  }

  /// <summary>
  /// Process a batch of tiles for resource replenishment.
  /// </summary>
  private void ProcessTileBatch(List<Tile> batch, float seasonMultiplier)
  {
    foreach (Tile tile in batch)
    {
      if (tile == null)
        continue;

      // Process each resource type
      foreach (var resourceType in resourceMaxAmounts.Keys)
      {
        TryReplenishResource(tile, resourceType, seasonMultiplier);
      }
    }
  }

  /// <summary>
  /// Attempt to replenish a specific resource on a tile based on neighboring tile density.
  /// </summary>
  private void TryReplenishResource(Tile tile, ResourceType resourceType, float seasonMultiplier)
  {
    // Skip if cannot grow this resource type on this tile
    if (!tile.GetCanGrowResource(resourceType))
      return;
    // Get current resource amount
    int currentAmount = tile.GetResourceAmount(resourceType);
    int maxAmount = resourceMaxAmounts[resourceType];

    // Skip if already at max
    if (currentAmount >= maxAmount)
      return;

    // Skip if Tile is not suitable for this resource type (e.g. water tile for wood)
    if (!isTileSuitableForResource(tile, resourceType))
      return;

    // Get neighbors including the tile itself (distance 1 = 3x3 grid = up to 9 tiles)
    List<Tile> neighbors = gridEnvironment.GetNeighboringTiles(tile, 1);
    neighbors.Add(tile); // Include the center tile itself

    // Calculate total resource in neighborhood
    int totalResourceInNeighborhood = 0;
    foreach (Tile neighbor in neighbors)
    {
      if (neighbor != null)
      {
        totalResourceInNeighborhood += neighbor.GetResourceAmount(resourceType);
      }
    }

    // Calculate replenishment probability
    // The fuller the neighborhood the better, and a small chance even on completely bare land
    int neighborCount = neighbors.Count;
    float maxPossibleResourceInNeighborhood = maxAmount * neighborCount;
    float density = totalResourceInNeighborhood / maxPossibleResourceInNeighborhood;
    float replenishmentProbability = Regrowth.GetChance(density, config.environment.bareLandRegrowthChance, seasonMultiplier);

    // Random draw
    if (Random.value < replenishmentProbability)
    {
      // Success! Replenish to max
      int amountToAdd = maxAmount - currentAmount;
      tile.AddResource(resourceType, amountToAdd);
    }
  }

  private bool isTileSuitableForResource(Tile tile, ResourceType resourceType)
  {
    if (tile.GetBuilding() != null)
    {
      return false; // No resources on tiles with buildings
    }
    return true;
  }
}
