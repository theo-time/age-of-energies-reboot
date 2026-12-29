using UnityEngine;

/// <summary>
/// What the land holds, summed up by place: a square of a few tiles, the size of what villagers remember.
/// Tiles report their changes, so reading it never needs a look at the tiles.
/// It is the truth about the world: villagers only read it for the places they see, and rely on PlaceMemory for the others.
/// </summary>
public class LandMap
{
  public readonly int PlaceSize;
  public readonly int Columns;
  public readonly int Rows;
  public int PlaceCount => Columns * Rows;

  private readonly int[] minimumAmounts;
  private readonly int[][] worthwhileTiles; // By resource, then by place
  private readonly long[] totals;
  private readonly int[] tileCounts;

  /// <param name="minimumAmounts">For each resource, a tile with this amount or less is not worth a trip</param>
  public LandMap(int width, int height, int placeSize, int[] minimumAmounts)
  {
    PlaceSize = placeSize;
    Columns = (width + placeSize - 1) / placeSize;
    Rows = (height + placeSize - 1) / placeSize;
    this.minimumAmounts = minimumAmounts;
    worthwhileTiles = new int[minimumAmounts.Length][];
    for (int i = 0; i < worthwhileTiles.Length; i++)
      worthwhileTiles[i] = new int[PlaceCount];
    totals = new long[minimumAmounts.Length];
    tileCounts = new int[minimumAmounts.Length];
  }

  public int ResourceCount => minimumAmounts.Length;

  public int GetPlace(Vector2Int tile) => tile.y / PlaceSize * Columns + tile.x / PlaceSize;

  /// <summary>The middle of a place, on the grid.</summary>
  public Vector2 GetCenter(int place)
  {
    float half = (PlaceSize - 1) * 0.5f;
    return new Vector2(place % Columns * PlaceSize + half, place / Columns * PlaceSize + half);
  }

  public void RecordChange(Vector2Int tile, ResourceType resource, int before, int after)
  {
    int i = (int)resource;
    totals[i] += after - before;
    if (before > 0 != after > 0)
      tileCounts[i] += after > 0 ? 1 : -1;

    bool wasWorthwhile = before > minimumAmounts[i];
    bool isWorthwhile = after > minimumAmounts[i];
    if (wasWorthwhile != isWorthwhile)
      worthwhileTiles[i][GetPlace(tile)] += isWorthwhile ? 1 : -1;
  }

  public bool IsWorthwhile(ResourceType resource, int amount) => amount > minimumAmounts[(int)resource];

  /// <summary>Tiles of a place that are worth a trip.</summary>
  public int CountWorthwhile(int place, ResourceType resource) => worthwhileTiles[(int)resource][place];

  /// <summary>Everything that stands on the map.</summary>
  public long GetTotal(ResourceType resource) => totals[(int)resource];

  /// <summary>Tiles that hold any of this resource.</summary>
  public int GetTileCount(ResourceType resource) => tileCounts[(int)resource];
}
