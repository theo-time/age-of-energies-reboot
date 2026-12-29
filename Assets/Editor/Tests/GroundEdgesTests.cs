using NUnit.Framework;
using UnityEngine;

public class GroundEdgesTests
{
  // Snow around the middle of a small grass map
  private static GroundMap CreateMap(params Vector2Int[] snow)
  {
    var map = new GroundMap(3, 3);
    for (int x = 0; x < 3; x++)
    {
      for (int y = 0; y < 3; y++)
        map.Set(new Vector2Int(x, y), GroundType.Grass);
    }
    foreach (Vector2Int offset in snow)
      map.Set(Vector2Int.one + offset, GroundType.Snow);
    return map;
  }

  private static int GetMiddleEdge(params Vector2Int[] snow) => CreateMap(snow).GetEdge(Vector2Int.one, GroundType.Snow);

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
    Assert.AreEqual(-1, GetMiddleEdge());
  }

  [Test]
  public void ACornerOnlyCountsWithoutItsSides()
  {
    Assert.AreEqual(GroundEdges.GetPicture(1 << 4), GetMiddleEdge(new Vector2Int(1, 1)));
    Assert.AreEqual(GroundEdges.GetPicture(1 << 0), GetMiddleEdge(new Vector2Int(1, 1), new Vector2Int(1, 0)));
    Assert.AreEqual(GroundEdges.GetPicture(1 << 0 | 1 << 6), GetMiddleEdge(new Vector2Int(1, 0), new Vector2Int(-1, -1), new Vector2Int(1, -1)));
  }

  [Test]
  public void AGroundOnlySpreadsOverThoseBeforeIt()
  {
    GroundMap map = CreateMap(new Vector2Int(1, 0));
    Assert.AreEqual(-1, map.GetEdge(new Vector2Int(2, 1), GroundType.Grass));
    Assert.AreEqual(-1, map.GetEdge(new Vector2Int(2, 1), GroundType.Snow));
  }

  [Test]
  public void EachTileAroundAChangeIsUpdatedOnce()
  {
    GroundMap map = CreateMap();
    while (map.TryTakeOutdated(out _)) { }

    map.Set(Vector2Int.zero, GroundType.Snow);
    map.Set(Vector2Int.zero, GroundType.Grass);
    map.Set(Vector2Int.zero, GroundType.Grass);
    int count = 0;
    while (map.TryTakeOutdated(out _))
      count++;
    Assert.AreEqual(4, count);
  }
}
