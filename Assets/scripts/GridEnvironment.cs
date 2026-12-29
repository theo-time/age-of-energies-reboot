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

  // Every building and construction site on the map, kept up to date by Tile
  private readonly List<Building> buildings = new List<Building>();
  public IReadOnlyList<Building> Buildings => buildings;

  public void RegisterBuilding(Building building) => buildings.Add(building);
  public void UnregisterBuilding(Building building) => buildings.Remove(building);

  // Pre-computed distance masks for efficient distance-ordered neighbor lookups
  // Key: radius, Value: list of offset vectors sorted by distance from origin
  private static Dictionary<int, List<Vector2Int>> distanceMaskCache = new Dictionary<int, List<Vector2Int>>();

  [SerializeField] private MapView map;
  /// <summary>Draws the ground and what grows on it.</summary>
  public MapView Map => map;

  /// <summary>What the land holds, summed up by place. Tiles keep it up to date.</summary>
  public LandMap Land { get; private set; }

  /// <summary>Where villagers can walk.</summary>
  public WalkMap Ways { get; private set; }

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
    IsometricUtils.SetMapSize(config.environment.gridWidth, config.environment.gridHeight);

    // First Start() to run (see DefaultExecutionOrder), so the seed covers the world and everything after it
    if (config.environment.randomSeed != 0)
      Random.InitState(config.environment.randomSeed);

    Map.Initialize(config.environment.gridWidth, config.environment.gridHeight);
    GenerateEnvironment(config.environment.gridWidth, config.environment.gridHeight);

  }

  public void GenerateEnvironment(int x, int y)
  {
    tileMap = new Tile[x, y];
    Ways = new WalkMap(x, y);
    Land = new LandMap(x, y, config.knowledge.placeSize, config.knowledge.GetMinimumAmounts());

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
        tile.Initialize(new Vector2Int(i, j), Map, Land);

        tileMap[i, j] = tile;
      }
    }

    // Generate resources using Perlin noise - each resource type gets distinct noise pattern
    PopulateResourceAcrossGrid(ResourceType.Wood, config.environment.woodTileCount, config.environment.woodAmount);
    PopulateResourceAcrossGrid(ResourceType.Berries, config.environment.berriesTileCount, config.environment.berriesAmount);
    PaintGround();
  }

  /// <summary>
  /// Lays desert, rock and water where nothing grows, one tile away from trees and bushes. Desert and rock are looks only,
  /// villagers walk around water. It must not change the random numbers of the simulation: a seed gives the same game whatever the ground looks like.
  /// </summary>
  private void PaintGround()
  {
    Random.State simulationRandom = Random.state;
    PaintPatches(GroundType.Desert, config.environment.desertTileCount);
    PaintPatches(GroundType.Rock, config.environment.rockTileCount);
    PaintPatches(GroundType.Water, config.environment.waterTileCount);
    Random.state = simulationRandom;
  }

  private void PaintPatches(GroundType ground, int tileCount)
  {
    float offsetX = Random.Range(0f, config.environment.perlinNoiseOffsetRange);
    float offsetY = Random.Range(0f, config.environment.perlinNoiseOffsetRange);
    float scale = config.environment.perlinScale;

    var patches = GetAllTiles()
      .Where(tile => !tile.CanGrowAnything() && !GetNeighboringTiles(tile).Exists(neighbour => neighbour.CanGrowAnything()))
      .OrderByDescending(tile => Mathf.PerlinNoise(tile.GridPosition.x * scale + offsetX, tile.GridPosition.y * scale + offsetY))
      .Take(tileCount);

    foreach (Tile tile in patches)
    {
      tile.SetBareGround(ground);
      if (ground == GroundType.Water)
        Ways.Block(tile.GridPosition);
    }
  }

  /// <summary>
  /// Puts a resource on the given number of tiles, where Perlin noise is highest.
  /// Random offsets give each resource type its own pattern. Picking a number of tiles instead of a noise
  /// threshold keeps the patches but gives every world the same amount of resources.
  /// </summary>
  private void PopulateResourceAcrossGrid(ResourceType resourceType, int tileCount, int amount)
  {
    float offsetX = Random.Range(0f, config.environment.perlinNoiseOffsetRange);
    float offsetY = Random.Range(0f, config.environment.perlinNoiseOffsetRange);
    float scale = config.environment.perlinScale;

    var densestTiles = GetAllTiles()
      .OrderByDescending(tile => Mathf.PerlinNoise(tile.GridPosition.x * scale + offsetX, tile.GridPosition.y * scale + offsetY))
      .Take(tileCount);

    foreach (Tile tile in densestTiles)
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

  /// <summary>
  /// Safe version for positions that can be outside the map, such as the mouse.
  /// </summary>
  public bool TryGetTile(Vector2 gridPos, out Tile tile)
  {
    int x = Mathf.FloorToInt(gridPos.x + 0.5f);
    int y = Mathf.FloorToInt(gridPos.y + 0.5f);
    bool isInside = x >= 0 && x < tileMap.GetLength(0) && y >= 0 && y < tileMap.GetLength(1);
    tile = isInside ? tileMap[x, y] : null;
    return isInside;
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

  /// <summary>The tile at a position, or the closest one where villagers can walk.</summary>
  public Tile GetClosestFreeTile(Vector2 gridPos)
  {
    int x = Mathf.Clamp(Mathf.FloorToInt(gridPos.x + 0.5f), 0, tileMap.GetLength(0) - 1);
    int y = Mathf.Clamp(Mathf.FloorToInt(gridPos.y + 0.5f), 0, tileMap.GetLength(1) - 1);
    Vector2Int free = Ways.GetClosestFree(new Vector2Int(x, y));
    return GetTile(free);
  }

  /// <summary>The tiles of one place of the LandMap.</summary>
  public IEnumerable<Tile> GetTilesOfPlace(int place)
  {
    int startX = place % Land.Columns * Land.PlaceSize;
    int startY = place / Land.Columns * Land.PlaceSize;
    int endX = Mathf.Min(startX + Land.PlaceSize, tileMap.GetLength(0));
    int endY = Mathf.Min(startY + Land.PlaceSize, tileMap.GetLength(1));
    for (int x = startX; x < endX; x++)
    {
      for (int y = startY; y < endY; y++)
        yield return tileMap[x, y];
    }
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
  /// The tile on the border of the map that is straight ahead on the shortest way out.
  /// </summary>
  public Tile GetClosestEdgeTile(Tile tile)
  {
    int x = tile.GridPosition.x, y = tile.GridPosition.y;
    int lastX = tileMap.GetLength(0) - 1, lastY = tileMap.GetLength(1) - 1;
    int distance = Mathf.Min(x, lastX - x, y, lastY - y);

    if (distance == x) return tileMap[0, y];
    if (distance == lastX - x) return tileMap[lastX, y];
    return distance == y ? tileMap[x, 0] : tileMap[x, lastY];
  }

  /// <summary>
  /// The tile and those around it, such as what a brush covers. Shorter at the edge of the map.
  /// </summary>
  public List<Tile> GetFootprint(Tile centerTile, int radius)
  {
    List<Tile> footprint = GetNeighboringTiles(centerTile, radius);
    footprint.Add(centerTile);
    return footprint;
  }

  /// <summary>The tiles a building stands on. They are all on the map once the place has been validated.</summary>
  public List<Tile> GetLand(Tile entrance, BuildingData data)
  {
    return new Footprint(entrance.GridPosition, data.Size).Tiles.Select(GetTile).ToList();
  }

  /// <summary>The land of a building and the square around it, as far as it is on the map.</summary>
  public IEnumerable<Tile> GetSquare(Tile entrance, BuildingData data)
  {
    foreach (Vector2Int position in new Footprint(entrance.GridPosition, data.Size).GetTilesWithin(data.SquareWidth))
    {
      if (TryGetTile(position, out Tile tile))
        yield return tile;
    }
  }

  /// <summary>For positions that are known to be on the map.</summary>
  public Tile GetTile(Vector2Int position) => tileMap[position.x, position.y];

  /// <summary>Gives a building its land, and keeps the way to its entrance free.</summary>
  public void TakeLand(Tile entrance, BuildingData data)
  {
    foreach (Tile tile in GetLand(entrance, data))
    {
      tile.Cover(entrance, data.ClearsLand);
      if (data.BlocksWay && tile != entrance)
        Ways.Block(tile.GridPosition);
    }
    GetTile(new Footprint(entrance.GridPosition, data.Size).Doorstep).KeepFree();
    foreach (Tile tile in GetSquare(entrance, data))
      tile.KeepFree();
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

  // Find the entrance of a home that could be built around the agent
  public Tile GetAvailableTileForHome(Agent agent, BuildingData house)
  {
    if (agent?.currentTile == null) return null;

    // Look close first, then further away, so that a crowded area never leaves the agent without a tile
    int maxRadius = Mathf.Max(tileMap.GetLength(0), tileMap.GetLength(1));
    for (int radius = 5; ; radius *= 2)
    {
      Tile tile = FindClosestTile(agent.currentTile, Mathf.Min(radius, maxRadius), candidate => HomeSiteChooser.CanSettle(agent, candidate, house));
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
