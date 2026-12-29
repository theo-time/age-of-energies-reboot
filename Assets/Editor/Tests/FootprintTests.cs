using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class FootprintTests
{
  [TestCase(1)]
  [TestCase(2)]
  [TestCase(3)]
  [TestCase(4)]
  public void TheEntranceIsInsideAndTheDoorstepIsNot(int size)
  {
    var footprint = new Footprint(new Vector2Int(10, 20), size);
    Assert.AreEqual(size * size, footprint.Tiles.Distinct().Count());
    Assert.IsTrue(footprint.Tiles.Contains(footprint.Entrance));
    Assert.IsFalse(footprint.Tiles.Contains(footprint.Doorstep));
    Assert.IsTrue(footprint.Surroundings.Contains(footprint.Doorstep));
    Assert.AreEqual(4 * size + 4, footprint.Surroundings.Count());
  }

  [TestCase(1, 10f)]
  [TestCase(2, 10.5f)]
  [TestCase(3, 10f)]
  [TestCase(4, 10.5f)]
  public void ABuildingIsPlacedByItsMiddle(int size, float center)
  {
    Vector2 middle = Footprint.Around(new Vector2Int(10, 10), size).Center;
    Assert.AreEqual(center, middle.x);
    Assert.AreEqual(center, middle.y);
  }
}
