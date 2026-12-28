/// <summary>
/// How likely wood or berries are to grow back on a tile, each time the tile is checked.
/// </summary>
public static class Regrowth
{
  /// <param name="density">What is left on the tile and around it, 0 (bare) to 1 (untouched)</param>
  /// <param name="bareLandChance">Chance on completely bare land, so that no clearing stays dead forever</param>
  /// <param name="seasonMultiplier">0 when nothing grows</param>
  public static float GetChance(float density, float bareLandChance, float seasonMultiplier)
  {
    return seasonMultiplier * (bareLandChance + (1f - bareLandChance) * density);
  }
}
