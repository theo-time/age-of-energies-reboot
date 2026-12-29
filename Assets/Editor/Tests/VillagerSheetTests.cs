using NUnit.Framework;
using UnityEngine;

public class VillagerSheetTests
{
  [TestCase(1f, 0f, 0)]
  [TestCase(1f, 1f, 1)]
  [TestCase(0f, 1f, 2)]
  [TestCase(-1f, 0.1f, 4)]
  [TestCase(-1f, -0.1f, 4)]
  [TestCase(0f, -1f, 6)]
  [TestCase(1f, -1f, 7)]
  [TestCase(1f, -0.1f, 0)]
  public void VillagersFaceTheClosestDirection(float x, float y, int direction)
  {
    Assert.AreEqual(direction, VillagerSheet.GetDirection(new Vector2(x, y)));
  }
}
