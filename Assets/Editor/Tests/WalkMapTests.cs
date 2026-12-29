using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class WalkMapTests
{
  private readonly List<Vector2> route = new List<Vector2>();

  // Rows from y = 0 up, # = blocked
  private static WalkMap CreateMap(params string[] rows)
  {
    var map = new WalkMap(rows[0].Length, rows.Length);
    for (int y = 0; y < rows.Length; y++)
    {
      for (int x = 0; x < rows[y].Length; x++)
      {
        if (rows[y][x] == '#')
          map.Block(new Vector2Int(x, y));
      }
    }
    return map;
  }

  private static bool CrossesABlockedTile(WalkMap map, Vector2 from, List<Vector2> route)
  {
    foreach (Vector2 to in route)
    {
      for (int i = 0; i <= 200; i++)
      {
        Vector2 position = from + (to - from) * (i / 200f);
        if (map.IsBlocked(new Vector2Int(Mathf.FloorToInt(position.x + 0.5f), Mathf.FloorToInt(position.y + 0.5f))))
          return true;
      }
      from = to;
    }
    return false;
  }

  [Test]
  public void WithNothingInTheWayTheRouteIsStraight()
  {
    WalkMap map = CreateMap(".....", "..#..", ".....");
    Assert.IsTrue(map.FindRoute(new Vector2(0.3f, 0f), new Vector2Int(4, 0), route));
    Assert.AreEqual(1, route.Count);
  }

  [Test]
  public void VillagersWalkAroundABuilding()
  {
    WalkMap map = CreateMap(".......", "..##...", "..##...", "..##...", ".......");
    var from = new Vector2(0f, 2f);
    Assert.IsTrue(map.FindRoute(from, new Vector2Int(6, 2), route));
    Assert.Greater(route.Count, 1);
    Assert.IsTrue(route[route.Count - 1] == new Vector2(6f, 2f));
    Assert.IsFalse(CrossesABlockedTile(map, from, route));
  }

  [Test]
  public void NobodySlipsBetweenTwoCorners()
  {
    WalkMap map = CreateMap("..#.", ".#..", "....");
    Assert.IsFalse(map.IsClear(new Vector2(1f, 0f), new Vector2Int(2, 1)));
  }

  [Test]
  public void WhoeverIsOnANewSiteCanLeaveIt()
  {
    WalkMap map = CreateMap(".....", ".###.", ".###.", ".###.", ".....");
    Assert.IsTrue(map.FindRoute(new Vector2(2f, 2f), new Vector2Int(4, 4), route));
  }

  [Test]
  public void WithoutAnyWayVillagersGoStraight()
  {
    WalkMap map = CreateMap(".#.", ".#.", ".#.");
    Assert.IsFalse(map.FindRoute(new Vector2(0f, 1f), new Vector2Int(2, 1), route));
    Assert.AreEqual(1, route.Count);
  }

  [Test]
  public void AWalkEndsOnItsTargetAndFindsAnotherWayWhenSomethingIsBuilt()
  {
    WalkMap map = CreateMap(".......", ".......", ".......");
    var walk = new Walk(map);
    var position = new Vector2(0f, 1f);
    walk.Start(position, new Vector2Int(6, 1));
    position = walk.Advance(position, 1f);
    map.Block(new Vector2Int(3, 1));

    for (int i = 0; i < 20; i++)
    {
      position = walk.Advance(position, 0.5f);
      Assert.IsFalse(map.IsBlocked(new Vector2Int(Mathf.FloorToInt(position.x + 0.5f), Mathf.FloorToInt(position.y + 0.5f))));
    }
    Assert.IsTrue(position == new Vector2(6f, 1f));
    Assert.IsTrue(walk.Heading == Vector2.zero);
  }

  [Test]
  public void ABuildingCannotCloseOffAPlace()
  {
    WalkMap map = CreateMap("......", "###...", "..#...", "..#...", "......");
    var gap = new Footprint(new Vector2Int(2, 4), 1);
    Assert.IsFalse(map.CanBlock(gap));
    Assert.IsTrue(map.CanBlock(new Footprint(new Vector2Int(4, 2), 1)));
  }

  [Test]
  public void ABuildingCanFillAGapWhenThereIsAnotherWay()
  {
    WalkMap map = CreateMap("......", ".#.#..", "......", "......");
    Assert.IsTrue(map.CanBlock(new Footprint(new Vector2Int(2, 1), 1)));
  }

  [Test]
  public void ANewSiteIsLeftByTheShortestWay()
  {
    WalkMap map = CreateMap(".....", ".###.", ".###.", ".###.", ".....");
    Assert.AreEqual(new Vector2Int(2, 0), map.GetClosestFree(new Vector2Int(2, 1)));
  }
}
