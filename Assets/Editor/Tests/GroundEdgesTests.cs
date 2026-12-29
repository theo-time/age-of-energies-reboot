using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class GroundEdgesTests
{
  private static int GetMask(params Vector2Int[] others)
  {
    var tiles = new HashSet<Vector2Int>(others);
    return GroundEdges.GetMask(Vector2Int.zero, tiles.Contains);
  }

  [Test]
  public void ThereIsOnePicturePerUsefulMask()
  {
    Assert.AreEqual(46, GroundEdges.Masks.Count);
    for (int i = 0; i < GroundEdges.Masks.Count; i++)
      Assert.AreEqual(i, GroundEdges.GetPicture(GroundEdges.Masks[i]));
  }

  [Test]
  public void ATileAloneNeedsNoPicture()
  {
    Assert.AreEqual(-1, GroundEdges.GetPicture(GetMask()));
  }

  [Test]
  public void ACornerOnlyCountsWithoutItsSides()
  {
    Assert.AreEqual(1 << 4, GetMask(new Vector2Int(1, 1)));
    Assert.AreEqual(1 << 0, GetMask(new Vector2Int(1, 1), new Vector2Int(1, 0)));
    Assert.AreEqual(1 << 0 | 1 << 6, GetMask(new Vector2Int(1, 0), new Vector2Int(-1, -1), new Vector2Int(1, -1)));
  }
}
