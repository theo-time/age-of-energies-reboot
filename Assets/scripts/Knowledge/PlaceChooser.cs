using UnityEngine;

/// <summary>
/// Where to go for a resource that is not in sight. Every place has a price, in tiles to walk: places known to hold some
/// cost their distance, the others cost more. So villagers go where they remember, and explore when that is closer or safer.
/// </summary>
public static class PlaceChooser
{
  /// <param name="home">Trips far from home cost more. Null if homeless</param>
  /// <param name="taste">Differs between villagers, so that they do not all pick the same place</param>
  /// <param name="skippedPlace">Where the villager stands: this place and those around it are in sight</param>
  /// <returns>The place, or -1 if there is no other</returns>
  public static int Choose(PlaceMemory memory, LandMap land, ResourceType resource, Vector2 from, Vector2? home,
    int day, int taste, int skippedPlace, GameConfig.KnowledgeConfig config)
  {
    int best = -1;
    float bestPrice = float.MaxValue;
    int ownColumn = skippedPlace % land.Columns, ownRow = skippedPlace / land.Columns;

    // From near to far, until the distance alone costs more than the best place: large maps are rarely searched whole
    int lastRing = Mathf.Max(land.Columns, land.Rows);
    for (int ring = 2; ring < lastRing && (ring - 1) * land.PlaceSize < bestPrice; ring++)
    {
      int firstRow = Mathf.Max(0, ownRow - ring), endRow = Mathf.Min(land.Rows - 1, ownRow + ring);
      for (int row = firstRow; row <= endRow; row++)
      {
        // The first and last rows of the ring are whole, the others only have their two ends
        int step = Mathf.Abs(row - ownRow) == ring ? 1 : ring * 2;
        for (int column = ownColumn - ring; column <= ownColumn + ring; column += step)
        {
          if (column < 0 || column >= land.Columns)
            continue;
          int place = row * land.Columns + column;
          float price = GetDoubt(memory, resource, place, day, config);
          if (price >= bestPrice)
            continue;

          Vector2 center = land.GetCenter(place);
          price += Vector2.Distance(from, center);
          if (home.HasValue)
            price += Vector2.Distance(home.Value, center) * config.homePull;
          price += (((place + 1) * 73856093 ^ taste * 19349663) & 255) / 255f * config.scatter;

          if (price < bestPrice)
          {
            bestPrice = price;
            best = place;
          }
        }
      }
    }
    return best;
  }

  // What not being sure to find anything is worth
  private static float GetDoubt(PlaceMemory memory, ResourceType resource, int place, int day, GameConfig.KnowledgeConfig config)
  {
    if (!memory.Knows(place))
      return config.unknownPlaceCost;

    int age = day - memory.GetSeenDay(place);
    if (memory.GetTiles(place, resource) > 0)
      return Mathf.Min(age * config.doubtPerDay, config.unknownPlaceCost);

    // Seen empty: it takes time before it is worth another look
    return config.unknownPlaceCost + Mathf.Max(0, config.daysToGrowBack - age) * config.emptyPlaceCostPerDay;
  }
}
