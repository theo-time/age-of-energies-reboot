using NUnit.Framework;
using UnityEngine;

public class RegrowthTests
{
  [Test]
  public void BareLandGrowsBackSlowly()
  {
    Assert.AreEqual(0.1f, Regrowth.GetChance(0f, 0.1f, 1f), 0.0001f);
  }

  [Test]
  public void NeighboursMakeItFaster()
  {
    Assert.Greater(Regrowth.GetChance(0.5f, 0.1f, 1f), Regrowth.GetChance(0.2f, 0.1f, 1f));
    Assert.AreEqual(1f, Regrowth.GetChance(1f, 0.1f, 1f), 0.0001f);
  }

  [Test]
  public void NothingGrowsInADeadSeason()
  {
    Assert.AreEqual(0f, Regrowth.GetChance(1f, 0.1f, 0f));
  }
}

public class SortingOrderTests
{
  // Unity stores sorting orders on 16 bits, and the highest ones are kept for the map overlays
  [TestCase(50)]
  [TestCase(80)]
  [TestCase(200)]
  public void EveryTileFitsInUnitysRangeAndFrontTilesAreAbove(int size)
  {
    IsometricUtils.Initialize(1f);
    IsometricUtils.SetMapSize(size, size);
    int front = GetOrder(0, 0), next = GetOrder(1, 0), back = GetOrder(size - 1, size - 1);
    Assert.LessOrEqual(front, 32000);
    Assert.GreaterOrEqual(back, -32000);
    // Room for the ground, trees and buildings of one tile between two rows
    Assert.Greater(front - next, 10);
  }

  private static int GetOrder(int x, int y) => IsometricUtils.CalculateSortingOrder(IsometricUtils.GridToIso(new Vector2(x, y)));
}
