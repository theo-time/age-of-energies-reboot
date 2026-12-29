using NUnit.Framework;
using UnityEngine;

public class LandMapTests
{
  private static readonly Vector2Int tile = new Vector2Int(7, 3);

  [Test]
  public void CountsWhatTilesReport()
  {
    var land = new LandMap(12, 12, 5, new[] { 1, 15 });
    land.RecordChange(tile, ResourceType.Berries, 0, 100);

    Assert.AreEqual(100, land.GetTotal(ResourceType.Berries));
    Assert.AreEqual(1, land.GetTileCount(ResourceType.Berries));
    Assert.AreEqual(1, land.CountWorthwhile(land.GetPlace(tile), ResourceType.Berries));
    Assert.AreEqual(0, land.GetTotal(ResourceType.Wood));
  }

  [Test]
  public void AnAlmostEmptyTileIsNotWorthATrip()
  {
    var land = new LandMap(12, 12, 5, new[] { 1, 15 });
    land.RecordChange(tile, ResourceType.Berries, 0, 100);
    land.RecordChange(tile, ResourceType.Berries, 100, 15);

    Assert.AreEqual(0, land.CountWorthwhile(land.GetPlace(tile), ResourceType.Berries));
    Assert.AreEqual(1, land.GetTileCount(ResourceType.Berries));
  }

  [Test]
  public void CoversMapsThatAreNotAMultipleOfThePlaceSize()
  {
    var land = new LandMap(12, 7, 5, new[] { 1, 15 });
    Assert.AreEqual(6, land.PlaceCount);
    Assert.AreEqual(5, land.GetPlace(new Vector2Int(11, 6)));
  }
}

public class PlaceMemoryTests
{
  private static PlaceMemory Create() => new PlaceMemory(4, 4, 2);

  [Test]
  public void SharingKeepsTheMostRecentNews()
  {
    PlaceMemory first = Create(), second = Create();
    first.Remember(5, 1, ResourceType.Berries, 8);
    second.Remember(5, 3, ResourceType.Berries, 0); // Picked since then
    first.Remember(9, 2, ResourceType.Wood, 4);

    first.ShareWith(second);

    Assert.AreEqual(0, first.GetTiles(5, ResourceType.Berries));
    Assert.AreEqual(3, first.GetSeenDay(5));
    Assert.AreEqual(4, second.GetTiles(9, ResourceType.Wood));
    Assert.IsFalse(second.Knows(0));
  }

  [Test]
  public void SharingAgainStillPassesOnNews()
  {
    PlaceMemory first = Create(), second = Create();
    first.Remember(5, 1, ResourceType.Berries, 8);
    first.ShareWith(second);
    second.Remember(6, 2, ResourceType.Berries, 3);
    second.ShareWith(first);

    Assert.AreEqual(3, first.GetTiles(6, ResourceType.Berries));
  }
}

public class PlaceChooserTests
{
  private const int Size = 100; // 20 x 20 places
  private readonly GameConfig.KnowledgeConfig config = new GameConfig.KnowledgeConfig
  {
    scatter = 0f, unknownPlaceCost = 20f, doubtPerDay = 0.1f, daysToGrowBack = 20, emptyPlaceCostPerDay = 5f
  };
  private readonly LandMap land = new LandMap(Size, Size, 5, new[] { 1, 15 });
  private PlaceMemory memory;

  [SetUp]
  public void CreateMemory() => memory = new PlaceMemory(land.Columns, land.Rows, land.ResourceCount);

  private int PlaceAt(int x, int y) => land.GetPlace(new Vector2Int(x, y));

  private int Choose(int x, int y, int day = 1)
  {
    return PlaceChooser.Choose(memory, land, ResourceType.Berries, new Vector2(x, y), null, day, 0, PlaceAt(x, y), config);
  }

  [Test]
  public void GoesToAPlaceTheyRemember()
  {
    memory.Remember(PlaceAt(72, 52), 1, ResourceType.Berries, 5);
    Assert.AreEqual(PlaceAt(72, 52), Choose(52, 52));
  }

  [Test]
  public void PrefersTheClosestOfTwo()
  {
    memory.Remember(PlaceAt(72, 52), 1, ResourceType.Berries, 5);
    memory.Remember(PlaceAt(37, 52), 1, ResourceType.Berries, 5);
    Assert.AreEqual(PlaceAt(37, 52), Choose(52, 52));
  }

  [Test]
  public void ExploresWhenTheKnownPlaceIsTooFar()
  {
    memory.Remember(PlaceAt(97, 97), 1, ResourceType.Berries, 5);
    int place = Choose(12, 12);
    Assert.IsFalse(memory.Knows(place));
  }

  [Test]
  public void ComesBackToAnEmptyPlaceOnlyAfterAWhile()
  {
    for (int place = 0; place < land.PlaceCount; place++)
      memory.Remember(place, 10, ResourceType.Berries, 0);
    memory.Remember(PlaceAt(67, 52), 1, ResourceType.Berries, 0); // The oldest news, so the best chance

    Assert.AreEqual(PlaceAt(67, 52), Choose(52, 52, 21));
  }

  [Test]
  public void HasNowhereToGoWhenEverythingIsInSight()
  {
    var smallLand = new LandMap(10, 10, 5, new[] { 1, 15 });
    var smallMemory = new PlaceMemory(2, 2, 2);
    Assert.AreEqual(-1, PlaceChooser.Choose(smallMemory, smallLand, ResourceType.Berries, Vector2.zero, null, 1, 0, 0, config));
  }
}
