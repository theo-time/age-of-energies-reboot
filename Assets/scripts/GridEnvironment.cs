using UnityEngine;
using System.Collections.Generic;
using System.Linq;

[DefaultExecutionOrder(-100)]
public class GridEnvironment : MonoBehaviour
{
  [SerializeField] private GameConfig config;
  [SerializeField] private GameObject tilePrefab;

  // Internal for performance-critical direct access (e.g., Agent.UpdateCurrentTileOptimized)
  internal Tile[,] tileMap;

  public static GridEnvironment Instance { get; private set; }

  // Pre-computed distance masks for efficient distance-ordered neighbor lookups
  // Key: radius, Value: list of offset vectors sorted by distance from origin
  private static Dictionary<int, List<Vector2Int>> distanceMaskCache = new Dictionary<int, List<Vector2Int>>();

  void Awake()
  {
    // Singleton setup
    if (Instance != null && Instance != this)
    {
      Destroy(gameObject); // Empêche les doublons
      return;
    }
    Instance = this;
  }

  void Start()
  {
    // Initialize isometric projection with tile size
    IsometricUtils.Initialize(config.environment.tileSize);

    GenerateEnvironment(config.environment.gridWidth, config.environment.gridHeight);

  }

  public void GenerateEnvironment(int x, int y)
  {
    tileMap = new Tile[x, y];

    for (int i = x - 1; i >= 0; i--)
    {
      for (int j = y - 1; j >= 0; j--)
      {
        // Grid position
        Vector2 gridPos = new Vector2(i, j);

        // Project to isometric for rendering
        Vector2 isoPos = IsometricUtils.GridToIso(gridPos);

        GameObject tileObj = Instantiate(tilePrefab, isoPos, Quaternion.identity, transform);

        Tile tile = tileObj.GetComponent<Tile>();
        tile.Initialize(new Vector2Int(i, j));

        tileMap[i, j] = tile;
      }
    }

    // Generate resources using Perlin noise - each resource type gets distinct noise pattern
    PopulateResourceAcrossGrid(ResourceType.Wood, config.environment.woodThreshold, config.environment.woodAmount);
    PopulateResourceAcrossGrid(ResourceType.Berries, config.environment.berriesThreshold, config.environment.berriesAmount);
  }

  /// <summary>
  /// Populates a specific resource across the entire grid using Perlin noise.
  /// Generates random offsets internally to create distinct patterns for each resource type.
  /// </summary>
  private void PopulateResourceAcrossGrid(ResourceType resourceType, float threshold, int amount)
  {
    if (tileMap == null)
    {
      Debug.LogError("Cannot populate resources: tileMap is null");
      return;
    }

    // Generate random offsets for this resource type (consistent across all tiles)
    float offsetX = Random.Range(0f, config.environment.perlinNoiseOffsetRange);
    float offsetY = Random.Range(0f, config.environment.perlinNoiseOffsetRange);

    int width = tileMap.GetLength(0);
    int height = tileMap.GetLength(1);

    for (int i = 0; i < width; i++)
    {
      for (int j = 0; j < height; j++)
      {
        Tile tile = tileMap[i, j];
        if (tile != null)
        {
          PopulateResourceWithPerlin(tile, i, j, resourceType, offsetX, offsetY, threshold, amount);
        }
      }
    }
  }

  /// <summary>
  /// Populates a tile with a resource based on Perlin noise evaluation.
  /// </summary>
  private void PopulateResourceWithPerlin(Tile tile, int x, int y, ResourceType resourceType,
                                          float offsetX, float offsetY, float threshold, int amount)
  {
    if (tile == null)
    {
      Debug.LogWarning($"Attempted to populate null tile at ({x}, {y})");
      return;
    }

    float noise = Mathf.PerlinNoise(x * config.environment.perlinScale + offsetX,
                                     y * config.environment.perlinScale + offsetY);
    if (noise > threshold)
    {
      tile.AddResource(resourceType, amount);
      tile.SetCanGrowResource(resourceType, true);
    }
  }

  /// <summary>
  /// Get tile at specific grid coordinates. Returns null if out of bounds.
  /// </summary>
  public Tile GetTileAtGridPos(Vector2 gridPos)
  {
    int x = Mathf.FloorToInt(gridPos.x + 0.5f);
    int y = Mathf.FloorToInt(gridPos.y + 0.5f);
    Tile tile = tileMap[x, y];
    if ((object)tile == null)
    {
      Debug.LogWarning($"Requested tile coordinates ({x}, {y}) are out of bounds");
      return null;
    }
    return tile;
  }

  public Tile GetTileAtGridPosFast(Vector2 gridPos)
  {
    int x = Mathf.FloorToInt(gridPos.x + 0.5f);
    int y = Mathf.FloorToInt(gridPos.y + 0.5f);
    return tileMap[x, y];
  }

  /// <summary>
  /// Get tile at a given isometric world position.
  /// Converts from projected isometric coordinates back to grid indices.
  /// </summary>
  public Tile GetTileAtWorldPos(Vector2 worldPos)
  {
    Vector2 gridPos = IsometricUtils.IsoToGrid(worldPos);
    return GetTileAtGridPos(gridPos);
  }

  // Function to get neighboring tiles in an certain discrete radius (number of tiles) around a given tile
  public List<Tile> GetNeighboringTiles(Tile centerTile, int radius = 1)
  {
    List<Tile> neighbors = new List<Tile>();

    int centerX = centerTile.GridPosition.x;
    int centerY = centerTile.GridPosition.y;

    int width = tileMap.GetLength(0);
    int height = tileMap.GetLength(1);

    for (int dx = -radius; dx <= radius; dx++)
    {
      for (int dy = -radius; dy <= radius; dy++)
      {
        if (dx == 0 && dy == 0) continue; // Skip the center tile itself

        int neighborX = centerX + dx;
        int neighborY = centerY + dy;

        if (neighborX >= 0 && neighborX < width && neighborY >= 0 && neighborY < height)
        {
          Tile neighborTile = tileMap[neighborX, neighborY];
          if (neighborTile != null)
          {
            neighbors.Add(neighborTile);
          }
        }
      }
    }

    return neighbors;
  }

  /// <summary>
  /// Generates or retrieves pre-computed distance mask for a given radius.
  /// The mask contains offset vectors sorted by Euclidean distance from origin.
  /// This is cached to avoid recomputing the same radius multiple times.
  /// </summary>
  private static List<Vector2Int> GetOrCreateDistanceMask(int radius)
  {
    if (distanceMaskCache.TryGetValue(radius, out List<Vector2Int> cachedMask))
    {
      return cachedMask;
    }

    // Build list of all offsets within the square radius
    List<(Vector2Int offset, float distance)> offsetsWithDistance = new List<(Vector2Int, float)>();

    for (int dx = -radius; dx <= radius; dx++)
    {
      for (int dy = -radius; dy <= radius; dy++)
      {
        if (dx == 0 && dy == 0) continue; // Skip center

        Vector2Int offset = new Vector2Int(dx, dy);
        float distance = Mathf.Sqrt(dx * dx + dy * dy);
        offsetsWithDistance.Add((offset, distance));
      }
    }

    // Sort by distance (closest first)
    offsetsWithDistance.Sort((a, b) => a.distance.CompareTo(b.distance));

    // Extract just the offsets
    List<Vector2Int> sortedOffsets = offsetsWithDistance.Select(x => x.offset).ToList();

    // Cache for future use
    distanceMaskCache[radius] = sortedOffsets;

    return sortedOffsets;
  }

  /// <summary>
  /// Get neighboring tiles sorted by Euclidean distance (closest first).
  /// Uses pre-computed distance mask for optimal performance - avoid recomputing distances.
  /// Ideal for pathfinding and resource searches where closest tiles should be checked first.
  /// </summary>
  public List<Tile> GetNeighboringTilesSorted(Tile centerTile, int radius = 1)
  {
    List<Tile> neighbors = new List<Tile>();

    int centerX = centerTile.GridPosition.x;
    int centerY = centerTile.GridPosition.y;

    int width = tileMap.GetLength(0);
    int height = tileMap.GetLength(1);

    // Get pre-computed distance-sorted offsets
    List<Vector2Int> sortedOffsets = GetOrCreateDistanceMask(radius);

    // Apply offsets in distance order
    foreach (Vector2Int offset in sortedOffsets)
    {
      int neighborX = centerX + offset.x;
      int neighborY = centerY + offset.y;

      // Bounds check
      if (neighborX >= 0 && neighborX < width && neighborY >= 0 && neighborY < height)
        neighbors.Add(tileMap[neighborX, neighborY]);
    }

    return neighbors;
  }

  /// <summary>
  /// Finds the closest tile satisfying a given condition within a specified radius.
  /// Uses distance-sorted search for optimal performance - stops as soon as a match is found.
  /// </summary>
  /// <param name="centerTile">The tile to search around</param>
  /// <param name="radius">Maximum search radius in tiles</param>
  /// <param name="condition">Predicate function (Tile -> bool) that returns true if tile satisfies the condition</param>
  /// <returns>The closest tile satisfying the condition, or null if none found</returns>
  public Tile FindClosestTile(Tile centerTile, int radius, System.Func<Tile, bool> condition)
  {
    if (centerTile == null || condition == null) return null;

    int centerX = centerTile.GridPosition.x;
    int centerY = centerTile.GridPosition.y;

    int width = tileMap.GetLength(0);
    int height = tileMap.GetLength(1);

    // Get pre-computed distance-sorted offsets
    List<Vector2Int> sortedOffsets = GetOrCreateDistanceMask(radius);

    // Check tiles in distance order - first match is guaranteed to be closest
    foreach (Vector2Int offset in sortedOffsets)
    {
      int neighborX = centerX + offset.x;
      int neighborY = centerY + offset.y;

      // Bounds check
      if (neighborX >= 0 && neighborX < width && neighborY >= 0 && neighborY < height)
      {
        Tile candidateTile = tileMap[neighborX, neighborY];
        if (condition(candidateTile))
          return candidateTile;
      }
    }

    return null; // No tile found satisfying condition
  }

  // Find buildable tiles for home in a radius around the agents
  public Tile GetAvailableTileForHome(Agent agent)
  {
    if (agent?.currentTile == null) return null;

    // Look close first, then further away, so that a crowded area never leaves the agent without a tile
    int maxRadius = Mathf.Max(tileMap.GetLength(0), tileMap.GetLength(1));
    for (int radius = 5; ; radius *= 2)
    {
      Tile tile = FindClosestTile(agent.currentTile, Mathf.Min(radius, maxRadius), candidate => BuildingPlacementService.IsBuildableTile(candidate));
      if (tile != null || radius >= maxRadius)
        return tile;
    }
  }


  public List<Tile> GetAllTiles()
  {
    List<Tile> allTiles = new List<Tile>();
    int width = tileMap.GetLength(0);
    int height = tileMap.GetLength(1);

    for (int i = 0; i < width; i++)
    {
      for (int j = 0; j < height; j++)
      {
        Tile tile = tileMap[i, j];
        if (tile != null)
        {
          allTiles.Add(tile);
        }
      }
    }

    return allTiles;
  }

  /// <summary>
  /// Finds an abandoned building (completed, with housing capacity but no inhabitants) within range of the agent.
  /// </summary>
  /// <param name="centerTile">The tile around which to search for an abandoned home</param>
  /// <param name="maxRange">Maximum distance in tiles to search</param>
  /// <returns>An abandoned building, or null if none found</returns>
  public Building FetchAbandonedHomeInRange(Tile centerTile, int maxRange = 10)
  {
    if (centerTile == null) return null;

    // Use FindClosestTile with condition for abandoned buildings
    Tile foundTile = FindClosestTile(centerTile, maxRange, tile =>
    {
      if (!tile.HasBuilding()) return false;

      Building building = tile.GetBuilding();
      return !(building is ConstructionSite) && building.RemainingHousingCapacity > 0;
    });

    return foundTile?.GetBuilding();
  }

  /// <summary>
  /// Finds an unfinished house whose builder is gone, or null if there is none within range.
  /// </summary>
  public ConstructionSite FetchAbandonedHomeSiteInRange(Tile centerTile, int maxRange = 10)
  {
    Tile foundTile = FindClosestTile(centerTile, maxRange, tile =>
      tile.HasBuilding() && tile.GetBuilding() is ConstructionSite site
      && (object)site.Owner == null && site.TargetData.HousingCapacity > 0);

    return foundTile?.GetBuilding() as ConstructionSite;
  }

}
