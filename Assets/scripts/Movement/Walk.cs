using System.Collections.Generic;
using UnityEngine;

/// <summary>A villager on the way to a tile, around buildings. Looks for another way when something is built.</summary>
public class Walk
{
  private readonly WalkMap map;
  private readonly List<Vector2> route = new List<Vector2>();
  private int next;
  private int mapVersion;
  private Vector2Int target;

  /// <summary>Where the villager is heading now, not normalized. Zero once they have arrived.</summary>
  public Vector2 Heading { get; private set; }

  public Walk(WalkMap map)
  {
    this.map = map;
  }

  public void Start(Vector2 from, Vector2Int target)
  {
    this.target = target;
    FindRoute(from);
  }

  /// <returns>The position after walking the given distance. It never goes past the target.</returns>
  public Vector2 Advance(Vector2 position, float distance)
  {
    if (mapVersion != map.Version)
      FindRoute(position);

    while (next < route.Count)
    {
      Heading = route[next] - position;
      float left = Heading.magnitude;
      if (left > distance)
        return position + Heading * (distance / left);
      distance -= left;
      position = route[next];
      next++;
    }
    Heading = Vector2.zero;
    return position;
  }

  private void FindRoute(Vector2 from)
  {
    mapVersion = map.Version;
    map.FindRoute(from, target, route);
    next = 0;
    Heading = route[0] - from;
  }
}
