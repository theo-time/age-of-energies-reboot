using System.Collections.Generic;
using UnityEngine;

/// <summary>What the ground of each tile is made of, and which tiles need another edge since it changed.</summary>
public class GroundMap
{
  private const int Outside = -1;

  // One more tile on each side, so that the neighbours of a tile on the map always exist
  private readonly int[,] types;
  private readonly bool[,] isOutdated;
  private readonly Queue<Vector2Int> outdated = new Queue<Vector2Int>();

  public GroundMap(int width, int height)
  {
    types = new int[width + 2, height + 2];
    isOutdated = new bool[width + 2, height + 2];
    for (int x = 0; x < width + 2; x++)
    {
      for (int y = 0; y < height + 2; y++)
        types[x, y] = Outside;
    }
  }

  /// <returns>False if nothing changed</returns>
  public bool Set(Vector2Int position, GroundType type)
  {
    if (types[position.x + 1, position.y + 1] == (int)type)
      return false;
    types[position.x + 1, position.y + 1] = (int)type;

    for (int x = position.x - 1; x <= position.x + 1; x++)
    {
      for (int y = position.y - 1; y <= position.y + 1; y++)
      {
        if (types[x + 1, y + 1] == Outside || isOutdated[x + 1, y + 1])
          continue;
        isOutdated[x + 1, y + 1] = true;
        outdated.Enqueue(new Vector2Int(x, y));
      }
    }
    return true;
  }

  /// <summary>Takes the tile whose edges have been wrong for the longest time.</summary>
  /// <returns>False if all are right</returns>
  public bool TryTakeOutdated(out Vector2Int position)
  {
    if (!outdated.TryDequeue(out position))
      return false;
    isOutdated[position.x + 1, position.y + 1] = false;
    return true;
  }

  /// <summary>The picture of a type that spreads over a tile, see GroundEdges, or -1 if it does not reach it.</summary>
  public int GetEdge(Vector2Int position, GroundType type)
  {
    if ((int)type <= types[position.x + 1, position.y + 1])
      return -1;
    int mask = 0;
    for (int i = 0; i < GroundEdges.Neighbours.Count; i++)
    {
      Vector2Int neighbour = position + GroundEdges.Neighbours[i];
      if (types[neighbour.x + 1, neighbour.y + 1] == (int)type)
        mask |= 1 << i;
    }
    return GroundEdges.GetPicture(mask);
  }
}
