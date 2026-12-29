using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Where villagers can walk, and the way around what they cannot cross. Tiles are 1x1 squares centered on whole numbers.
/// Somebody who stands on a blocked tile, such as a new construction site, can always walk out of it.
/// </summary>
public class WalkMap
{
  private const int StraightCost = 10;
  private const int DiagonalCost = 14;
  private const int NotReached = -1;

  private readonly int width;
  private readonly int height;
  private readonly bool[] isBlocked;

  // Kept from one search to the next, to allocate nothing. Costs are valid only for the tiles reached by the current search.
  private readonly int[] costs;
  private readonly int[] previous;
  private readonly int[] reachedBy;
  private int search;
  private readonly TileQueue queue = new TileQueue();
  private readonly List<Vector2Int> path = new List<Vector2Int>();

  /// <summary>Changes each time a tile is blocked: routes found before may be wrong.</summary>
  public int Version { get; private set; }

  public WalkMap(int width, int height)
  {
    this.width = width;
    this.height = height;
    isBlocked = new bool[width * height];
    costs = new int[width * height];
    previous = new int[width * height];
    reachedBy = new int[width * height];
  }

  public void Block(Vector2Int position)
  {
    isBlocked[GetIndex(position)] = true;
    Version++;
  }

  public bool IsBlocked(Vector2Int position) => isBlocked[GetIndex(position)];

  /// <summary>The closest tile that can be walked on, which is the given one if it can.</summary>
  public Vector2Int GetClosestFree(Vector2Int position)
  {
    for (int radius = 0; radius < Mathf.Max(width, height); radius++)
    {
      Vector2Int closest = position;
      int closestDistance = int.MaxValue;
      for (int x = position.x - radius; x <= position.x + radius; x++)
      {
        for (int y = position.y - radius; y <= position.y + radius; y++)
        {
          var candidate = new Vector2Int(x, y);
          int dx = x - position.x, dy = y - position.y;
          int distance = dx * dx + dy * dy;
          if (distance < closestDistance && IsInside(candidate) && !IsBlocked(candidate))
          {
            closest = candidate;
            closestDistance = distance;
          }
        }
      }
      if (closestDistance < int.MaxValue)
        return closest;
    }
    return position;
  }

  /// <summary>
  /// Fills the route with the points to walk to in a straight line, one after the other. The last one is the target.
  /// Without any way, the route goes straight to the target: a villager who walks through a wall is better than one who is stuck.
  /// </summary>
  /// <returns>False if there is no way</returns>
  public bool FindRoute(Vector2 from, Vector2Int target, List<Vector2> route)
  {
    route.Clear();
    bool hasWay = true;
    if (!IsClear(from, target))
    {
      hasWay = FindPath(GetTile(from), target);
      if (hasWay)
        AddTurns(from, route);
    }
    route.Add(target);
    return hasWay;
  }

  /// <summary>Whether somebody can walk in a straight line to the middle of a tile. Passing between two blocked corners is not possible.</summary>
  public bool IsClear(Vector2 from, Vector2Int target)
  {
    Vector2Int tile = GetTile(from);
    Vector2 way = target - from;
    int stepX = way.x < 0f ? -1 : 1;
    int stepY = way.y < 0f ? -1 : 1;
    // Share of the way until the next border of a tile, and between two of them
    float shareX = way.x == 0f ? float.MaxValue : 1f / Mathf.Abs(way.x);
    float shareY = way.y == 0f ? float.MaxValue : 1f / Mathf.Abs(way.y);
    float nextX = way.x == 0f ? float.MaxValue : (0.5f + (tile.x - from.x) * stepX) * shareX;
    float nextY = way.y == 0f ? float.MaxValue : (0.5f + (tile.y - from.y) * stepY) * shareY;

    while (tile != target)
    {
      bool isLeaving = IsBlocked(tile);
      bool isLastColumn = tile.x == target.x, isLastRow = tile.y == target.y;
      if (!isLastColumn && !isLastRow && Mathf.Abs(nextX - nextY) < 0.0001f)
      {
        // Through a corner: both tiles beside it must be free
        if (!isLeaving && (IsBlocked(new Vector2Int(tile.x + stepX, tile.y)) || IsBlocked(new Vector2Int(tile.x, tile.y + stepY))))
          return false;
        tile = new Vector2Int(tile.x + stepX, tile.y + stepY);
        nextX += shareX;
        nextY += shareY;
      }
      else if (isLastRow || !isLastColumn && nextX < nextY)
      {
        tile = new Vector2Int(tile.x + stepX, tile.y);
        nextX += shareX;
      }
      else
      {
        tile = new Vector2Int(tile.x, tile.y + stepY);
        nextY += shareY;
      }
      if (!isLeaving && IsBlocked(tile))
        return false;
    }
    return true;
  }

  // A*: the shortest way from tile to tile, in the 8 directions
  private bool FindPath(Vector2Int start, Vector2Int target)
  {
    path.Clear();
    if (IsBlocked(target) && !IsBlocked(start))
      return false;

    search++;
    queue.Clear();
    Reach(GetIndex(start), 0, NotReached, target);
    int targetIndex = GetIndex(target);
    while (queue.Count > 0)
    {
      int index = queue.Dequeue(out int estimate);
      if (index == targetIndex)
      {
        for (int step = index; step != NotReached; step = previous[step])
          path.Add(GetPosition(step));
        path.Reverse();
        return true;
      }
      Vector2Int position = GetPosition(index);
      if (estimate > costs[index] + GetDistance(position, target))
        continue; // A shorter way to this tile was found since

      for (int dx = -1; dx <= 1; dx++)
      {
        for (int dy = -1; dy <= 1; dy++)
        {
          if (dx == 0 && dy == 0 || !CanStep(position, dx, dy))
            continue;
          int cost = costs[index] + (dx != 0 && dy != 0 ? DiagonalCost : StraightCost);
          int neighbour = GetIndex(new Vector2Int(position.x + dx, position.y + dy));
          if (reachedBy[neighbour] != search || cost < costs[neighbour])
            Reach(neighbour, cost, index, target);
        }
      }
    }
    return false;
  }

  private void Reach(int index, int cost, int from, Vector2Int target)
  {
    reachedBy[index] = search;
    costs[index] = cost;
    previous[index] = from;
    queue.Enqueue(index, cost + GetDistance(GetPosition(index), target));
  }

  private bool CanStep(Vector2Int position, int dx, int dy)
  {
    var next = new Vector2Int(position.x + dx, position.y + dy);
    if (!IsInside(next))
      return false;
    if (IsBlocked(position))
      return true;
    return !IsBlocked(next) && !IsBlocked(new Vector2Int(next.x, position.y)) && !IsBlocked(new Vector2Int(position.x, next.y));
  }

  // Keeps only the tiles of the path where a villager has to turn
  private void AddTurns(Vector2 from, List<Vector2> route)
  {
    Vector2 last = from;
    for (int i = 2; i < path.Count; i++)
    {
      if (IsClear(last, path[i]))
        continue;
      last = path[i - 1];
      route.Add(last);
    }
  }

  private static int GetDistance(Vector2Int a, Vector2Int b)
  {
    int dx = Mathf.Abs(a.x - b.x), dy = Mathf.Abs(a.y - b.y);
    return StraightCost * Mathf.Max(dx, dy) + (DiagonalCost - StraightCost) * Mathf.Min(dx, dy);
  }

  private static Vector2Int GetTile(Vector2 position) => new Vector2Int(Mathf.FloorToInt(position.x + 0.5f), Mathf.FloorToInt(position.y + 0.5f));
  private bool IsInside(Vector2Int position) => position.x >= 0 && position.x < width && position.y >= 0 && position.y < height;
  private int GetIndex(Vector2Int position) => position.x * height + position.y;
  private Vector2Int GetPosition(int index) => new Vector2Int(index / height, index % height);

  /// <summary>Tiles in the order of their estimate, lowest first: a binary heap.</summary>
  private class TileQueue
  {
    private readonly List<(int estimate, int tile)> heap = new List<(int, int)>();

    public int Count => heap.Count;
    public void Clear() => heap.Clear();

    public void Enqueue(int tile, int estimate)
    {
      heap.Add((estimate, tile));
      int child = heap.Count - 1;
      while (child > 0 && heap[(child - 1) / 2].estimate > estimate)
      {
        heap[child] = heap[(child - 1) / 2];
        child = (child - 1) / 2;
      }
      heap[child] = (estimate, tile);
    }

    public int Dequeue(out int estimate)
    {
      int tile = heap[0].tile;
      estimate = heap[0].estimate;
      (int estimate, int tile) moved = heap[heap.Count - 1];
      heap.RemoveAt(heap.Count - 1);
      if (heap.Count == 0)
        return tile;

      int parent = 0;
      while (true)
      {
        int child = 2 * parent + 1;
        if (child >= heap.Count)
          break;
        if (child + 1 < heap.Count && heap[child + 1].estimate < heap[child].estimate)
          child++;
        if (heap[child].estimate >= moved.estimate)
          break;
        heap[parent] = heap[child];
        parent = child;
      }
      heap[parent] = moved;
      return tile;
    }
  }
}
