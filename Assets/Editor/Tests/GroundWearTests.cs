using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class GroundWearTests
{
  private static readonly Vector2Int tile = new Vector2Int(1, 2);

  private readonly List<bool> changes = new List<bool>();
  private GroundWear wear;

  [SetUp]
  public void CreateWear()
  {
    changes.Clear();
    wear = new GroundWear(3, 3, stepsToPath: 10f, stepsToGrass: 4f, keptPerDay: 0.5f);
    wear.Changed += (position, isPath) =>
    {
      Assert.AreEqual(tile, position);
      changes.Add(isPath);
    };
  }

  private void Walk(int steps)
  {
    for (int i = 0; i < steps; i++)
      wear.AddStep(tile);
  }

  [Test]
  public void AWalkedTileBecomesAPathOnce()
  {
    Walk(9);
    Assert.AreEqual(0, changes.Count);
    Walk(5);
    CollectionAssert.AreEqual(new[] { true }, changes);
  }

  [Test]
  public void AFewStepsADayNeverMakeAPath()
  {
    for (int day = 0; day < 50; day++)
    {
      Walk(4);
      wear.EndDay();
    }
    Assert.AreEqual(0, changes.Count);
  }

  [Test]
  public void GrassGrowsBackLaterThanItGaveWay()
  {
    Walk(10);
    wear.EndDay(); // 5 left
    Assert.AreEqual(1, changes.Count);
    wear.EndDay(); // 2.5 left
    CollectionAssert.AreEqual(new[] { true, false }, changes);

    for (int day = 0; day < 10; day++)
      wear.EndDay();
    Walk(10);
    CollectionAssert.AreEqual(new[] { true, false, true }, changes);
  }
}
