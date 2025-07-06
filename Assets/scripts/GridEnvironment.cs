using UnityEngine;
using System.Collections.Generic; // ← Needed for Dictionary

public class GridEnvironment : MonoBehaviour
{
  [SerializeField] private GameObject tilePrefab;
  [SerializeField] private int width = 10;
  [SerializeField] private int height = 10;
  [SerializeField] private float tileSize = 1f;
  [SerializeField] private float perlinScale = 0.1f; // Controls patch size
  [SerializeField] private float woodThreshold = 0.5f; // Controls forest density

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
    GenerateEnvironment(width, height);
  }

  public void GenerateEnvironment(int x, int y)
  {
    tileMap = new Tile[x, y];

    float offsetX = Random.Range(0f, 100f); // Random offset so maps differ each run
    float offsetY = Random.Range(0f, 100f);

    for (int i = 0; i < x; i++)
    {
      for (int j = 0; j < y; j++)
      {
        Vector2 position = new Vector2(i * tileSize, j * tileSize);
        GameObject tileObj = Instantiate(tilePrefab, position, Quaternion.identity, transform);

        Tile tile = tileObj.GetComponent<Tile>();
        tile.Initialize(new Vector2Int(i, j), new Vector2(position.x, position.y));

        // === Perlin Noise to determine if this tile has wood ===
        float noise = Mathf.PerlinNoise(i * perlinScale + offsetX, j * perlinScale + offsetY);
        if (noise > woodThreshold)
        {
          tile.Resources.Add("Wood", 100); // Add wood
        }

        tileMap[i, j] = tile;
      }
    }
  }

  public Tile GetTile(int x, int y)
  {
    if (x < 0 || y < 0 || x >= tileMap.GetLength(0) || y >= tileMap.GetLength(1))
      return null;

    return tileMap[x, y];
  }

  public Tile GetTileAtPixelPos(Vector2Int position)
  {
    return GetTile(position.x, position.y);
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
        if (tile != null && !tile.isTarget)
        {
          available.Add(tile);
        }
      }
    }

    return available;
  }

}
