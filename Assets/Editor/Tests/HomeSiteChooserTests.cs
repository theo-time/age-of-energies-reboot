using NUnit.Framework;

public class HomeSiteChooserTests
{
  private readonly GameConfig.SettlementConfig config = new GameConfig.SettlementConfig
  {
    comfortableNeighbours = 2, crowdingCost = 2f, wildLandCost = 3f
  };

  [Test]
  public void CloserToTheCentreIsBetter()
  {
    Assert.Less(HomeSiteChooser.GetScore(3f, 0, false, config), HomeSiteChooser.GetScore(4f, 0, false, config));
  }

  [Test]
  public void AFewNeighboursAreFineButACrowdIsNot()
  {
    Assert.AreEqual(3f, HomeSiteChooser.GetScore(3f, 2, false, config));
    Assert.AreEqual(7f, HomeSiteChooser.GetScore(3f, 4, false, config));
  }

  [Test]
  public void TreesAndBushesAreSparedWhenThereIsRoomNearby()
  {
    Assert.Greater(HomeSiteChooser.GetScore(3f, 0, true, config), HomeSiteChooser.GetScore(5f, 0, false, config));
  }
}
