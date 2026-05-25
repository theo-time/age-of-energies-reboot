using UnityEngine;

/// <summary>
/// Utility for converting between grid coordinates and isometric projected coordinates.
/// Grid space: square grid where all simulation happens.
/// Isometric space: projected diamond view for rendering only.
/// </summary>
public static class IsometricUtils
{
  // Isometric projection parameters
  private static float halfTileWidth;
  private static float halfTileHeight;
  private static Vector2 origin = Vector2.zero;

  /// <summary>
  /// Initialize isometric projection parameters.
  /// Call this once at game start with your tile dimensions.
  /// </summary>
  public static void Initialize(float tileSize, Vector2 projectionOrigin = default)
  {
    halfTileWidth = tileSize * 0.5f;
    halfTileHeight = tileSize * 0.25f;
    origin = projectionOrigin;
  }

  /// <summary>
  /// Convert grid position to isometric projected position.
  /// Use this for rendering: transform.position = GridToIso(gridPosition)
  /// </summary>
  public static Vector2 GridToIso(Vector2 gridPos)
  {
    float isoX = (gridPos.x - gridPos.y) * halfTileWidth;
    float isoY = (gridPos.x + gridPos.y) * halfTileHeight;
    return new Vector2(isoX, isoY) + origin;
  }

  /// <summary>
  /// Convert grid direction vector to isometric direction vector.
  /// Use this for animation: convert movement direction for sprite facing.
  /// Does NOT include origin offset (only rotates the vector).
  /// </summary>
  public static Vector2 GridDirToIsoDir(Vector2 gridDir)
  {
    float isoX = (gridDir.x - gridDir.y) * halfTileWidth;
    float isoY = (gridDir.x + gridDir.y) * halfTileHeight;
    return new Vector2(isoX, isoY); // No origin offset for directions
  }

  /// <summary>
  /// Convert isometric projected position back to grid position.
  /// Use this for tile detection: Vector2 grid = IsoToGrid(worldPosition)
  /// </summary>
  public static Vector2 IsoToGrid(Vector2 isoPos)
  {
    Vector2 p = isoPos - origin;

    float u = p.x / halfTileWidth;
    float v = p.y / halfTileHeight;

    float gridX = (u + v) / 2f;
    float gridY = (v - u) / 2f;

    return new Vector2(gridX, gridY);
  }

  /// <summary>
  /// Calculate sorting order for proper overlap rendering.
  /// Objects further "back" (higher Y in iso space) should render first.
  /// Left objects (lower X in iso space) should render above right objects.
  /// </summary>
  public static int CalculateSortingOrder(Vector2 isoPosition)
  {
    return -Mathf.RoundToInt(isoPosition.y * 1000f); //- Mathf.RoundToInt(isoPosition.x * 10f);
  }
}
