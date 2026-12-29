using System;

/// <summary>
/// What one villager believes about the land: what they saw at each place, and on which day. It can be out of date.
/// </summary>
public class PlaceMemory
{
  private const int Never = -1;

  private readonly int columns;
  private readonly int[] seenDays; // Row after row
  private readonly byte[][] tiles; // By resource, then by place: tiles worth a trip
  private readonly long[] rowMarks; // Summary of the days of each row, to skip what two villagers know alike

  public PlaceMemory(int columns, int rows, int resourceCount)
  {
    this.columns = columns;
    seenDays = new int[columns * rows];
    Array.Fill(seenDays, Never);
    rowMarks = new long[rows];
    tiles = new byte[resourceCount][];
    for (int i = 0; i < resourceCount; i++)
      tiles[i] = new byte[columns * rows];
  }

  public bool Knows(int place) => seenDays[place] != Never;
  public int GetSeenDay(int place) => seenDays[place];
  public int GetTiles(int place, ResourceType resource) => tiles[(int)resource][place];

  public void Remember(int place, int day, ResourceType resource, int worthwhileTiles)
  {
    SetSeenDay(place, day);
    tiles[(int)resource][place] = (byte)Math.Min(worthwhileTiles, byte.MaxValue);
  }

  /// <summary>Both villagers end up with the most recent news of the two.</summary>
  public void ShareWith(PlaceMemory other)
  {
    for (int row = 0; row < rowMarks.Length; row++)
    {
      if (rowMarks[row] == other.rowMarks[row])
        continue;

      int end = (row + 1) * columns;
      for (int place = row * columns; place < end; place++)
      {
        int mine = seenDays[place], theirs = other.seenDays[place];
        if (theirs > mine)
          CopyFrom(other, place);
        else if (mine > theirs)
          other.CopyFrom(this, place);
      }
    }
  }

  private void CopyFrom(PlaceMemory other, int place)
  {
    SetSeenDay(place, other.seenDays[place]);
    for (int i = 0; i < tiles.Length; i++)
      tiles[i][place] = other.tiles[i][place];
  }

  private void SetSeenDay(int place, int day)
  {
    // Each column weighs differently, so that two rows only look alike when all their days are the same
    long weight = 0x9E3779B97F4A7C1L * (place % columns * 2 + 1);
    rowMarks[place / columns] += (day - seenDays[place]) * weight;
    seenDays[place] = day;
  }
}
