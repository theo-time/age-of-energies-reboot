using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The square of tiles a building stands on. It is known by its entrance: the tile of the square where villagers go in,
/// work on the site and come out. The entrance is always in the middle of the side of low x, at the front left on
/// screen, so that no building hides its own door.
/// </summary>
public readonly struct Footprint
{
  public readonly Vector2Int Entrance;
  public readonly int Size;

  public Footprint(Vector2Int entrance, int size)
  {
    Entrance = entrance;
    Size = size;
  }

  /// <summary>The footprint with the given tile in its middle, or as close to it as an even size allows.</summary>
  public static Footprint Around(Vector2Int middle, int size) => new Footprint(new Vector2Int(middle.x - (size - 1) / 2, middle.y), size);

  /// <summary>The tile of lowest x and y.</summary>
  private Vector2Int Corner => new Vector2Int(Entrance.x, Entrance.y - (Size - 1) / 2);

  /// <summary>The middle of the square, between two tiles if the size is even.</summary>
  public Vector2 Center => Corner + Vector2.one * ((Size - 1) / 2f);

  /// <summary>The tile outside, in front of the entrance. It must stay free.</summary>
  public Vector2Int Doorstep => new Vector2Int(Entrance.x - 1, Entrance.y);

  public IEnumerable<Vector2Int> Tiles => GetSquare(Corner, Size);

  /// <summary>The tiles that touch the square, corners included, one after the other all the way around.</summary>
  public IEnumerable<Vector2Int> Surroundings
  {
    get
    {
      Vector2Int corner = Corner - Vector2Int.one;
      int side = Size + 1;
      for (int i = 0; i < side; i++)
        yield return new Vector2Int(corner.x + i, corner.y);
      for (int i = 0; i < side; i++)
        yield return new Vector2Int(corner.x + side, corner.y + i);
      for (int i = 0; i < side; i++)
        yield return new Vector2Int(corner.x + side - i, corner.y + side);
      for (int i = 0; i < side; i++)
        yield return new Vector2Int(corner.x, corner.y + side - i);
    }
  }

  /// <summary>The tiles of the square and of a band of the given width around it.</summary>
  public IEnumerable<Vector2Int> GetTilesWithin(int width) => GetSquare(Corner - new Vector2Int(width, width), Size + 2 * width);

  public bool Contains(Vector2Int position)
  {
    Vector2Int corner = Corner;
    return position.x >= corner.x && position.x < corner.x + Size && position.y >= corner.y && position.y < corner.y + Size;
  }

  private static IEnumerable<Vector2Int> GetSquare(Vector2Int corner, int size)
  {
    for (int x = 0; x < size; x++)
    {
      for (int y = 0; y < size; y++)
        yield return new Vector2Int(corner.x + x, corner.y + y);
    }
  }
}
