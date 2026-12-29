using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>What the ground is made of. Looks only: the simulation never reads it. A type spreads over the edge of those before it.</summary>
public enum GroundType
{
  Water,
  Desert,
  Rock,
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

  private static readonly Vector2Int[] neighbours =
  {
    new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(-1, 0), new Vector2Int(0, -1),
    new Vector2Int(1, 1), new Vector2Int(-1, 1), new Vector2Int(-1, -1), new Vector2Int(1, -1)
  };

  private static readonly List<int> masks = CreateMasks();

  /// <summary>All masks that need a picture, in the order of the pictures.</summary>
  public static IReadOnlyList<int> Masks => masks;

  /// <summary>The neighbours of a tile that have the type, as a mask. 0 if there are none.</summary>
  public static int GetMask(Vector2Int position, Func<Vector2Int, bool> hasType)
  {
    int mask = 0;
    for (int i = 0; i < neighbours.Length; i++)
    {
      if (hasType(position + neighbours[i]))
        mask |= 1 << i;
    }
    return RemoveHiddenCorners(mask);
  }

  /// <summary>Where the picture of a mask is, or -1 if it needs none.</summary>
  public static int GetPicture(int mask) => mask == 0 ? -1 : masks.BinarySearch(mask);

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
