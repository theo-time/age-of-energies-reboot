using UnityEngine;
using System.Collections.Generic;

[DefaultExecutionOrder(-100)]
public class GridEnvironment : MonoBehaviour
{
  [SerializeField] private GameConfig config;
  [SerializeField] private GameObject tilePrefab;

  private Tile[,] tileMap;

  public static GridEnvironment Instance { get; private set; }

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
  private void PopulateResourceAcrossGrid(string resourceType, float threshold, int amount)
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
  private void PopulateResourceWithPerlin(Tile tile, int x, int y, string resourceType,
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

    if (x >= 0 && x < tileMap.GetLength(0) && y >= 0 && y < tileMap.GetLength(1))
    {
      return tileMap[x, y];
    }
    else
    {
      Debug.LogWarning($"Requested tile coordinates ({x}, {y}) are out of bounds");
      return null;
    }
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


  public List<Tile> GetAvailableTilesForHome(Agent agent)
  {
    List<Tile> available = new List<Tile>();

    int width = tileMap.GetLength(0);
    int height = tileMap.GetLength(1);

    for (int i = 0; i < width; i++)
    {
      for (int j = 0; j < height; j++)
      {
        Tile tile = tileMap[i, j];
        if (tile != null && !tile.IsTarget && BuildingPlacementService.IsBuildableTile(tile))
        {
          available.Add(tile);
        }
      }
    }

    return available;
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

    Vector2Int agentGridPos = centerTile.GridPosition;
    List<Tile> nearbyTiles = GetNeighboringTiles(centerTile, maxRange);

    Building closestAbandoned = null;
    float closestDistance = float.MaxValue;

    foreach (Tile tile in nearbyTiles)
    {
      if (tile.HasBuilding())
      {
        Building building = tile.GetBuilding();

        // Check if building is abandoned (completed, has housing capacity, but no inhabitants)
        if (!(building is ConstructionSite) &&
            building.RemainingHousingCapacity > 0)
        {
          // Calculate distance
          float distance = Vector2Int.Distance(agentGridPos, tile.GridPosition);
          if (distance < closestDistance)
          {
            closestDistance = distance;
            closestAbandoned = building;
          }
        }
      }
    }

    return closestAbandoned;
  }

}
