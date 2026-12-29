using System.Collections.Generic;
using UnityEngine;

/// <summary>What the ground is made of. Looks only: the simulation never reads it. A type spreads over the edge of those before it.</summary>
public enum GroundType
{
  Water,
  Desert,
  Rock,
  Path,
  Paved,
  Grass,
  Snow
}

/// <summary>
/// Finds which picture blends a tile with its neighbours. A mask has one bit per neighbour of another type:
/// the four sides, then the four corners. A corner next to a side of the same type adds nothing, so it is left out.
/// ArtSource/ground.py draws the pictures with the same bits, in the order of Masks.
/// </summary>
public static class GroundEdges
{
  private const int SideCount = 4;

  /// <summary>Where the neighbour of each bit is.</summary>
  public static readonly IReadOnlyList<Vector2Int> Neighbours = new[]
  {
    new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0), new Vector2Int(0, -1),
    new Vector2Int(1, 1), new Vector2Int(-1, 1), new Vector2Int(-1, -1), new Vector2Int(1, -1)
  };

  private static readonly List<int> masks = CreateMasks();

  /// <summary>All masks that need a picture, in the order of the pictures.</summary>
  public static IReadOnlyList<int> Masks => masks;

  /// <summary>Where the picture is for these neighbours, or -1 if there are none.</summary>
  public static int GetPicture(int mask) => mask == 0 ? -1 : masks.BinarySearch(RemoveHiddenCorners(mask));

  private static int RemoveHiddenCorners(int mask)
  {
    int result = mask;
    for (int corner = 0; corner < SideCount; corner++)
    {
      bool hasSide = (mask & (1 << corner)) != 0 || (mask & (1 << ((corner + 1) % SideCount))) != 0;
      if (hasSide)
        result &= ~(1 << (corner + SideCount));
    }
    return result;
  }

  private static List<int> CreateMasks()
  {
    var result = new List<int>();
    for (int mask = 1; mask < 1 << 8; mask++)
    {
      if (RemoveHiddenCorners(mask) == mask)
        result.Add(mask);
    }
    return result;
  }
}
