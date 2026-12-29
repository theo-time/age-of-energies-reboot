using NUnit.Framework;

public class VillageHistoryTests
{
  [Test]
  public void ProductionIsAveragedOverTheLastDays()
  {
    var history = new VillageHistory(15);
    for (int day = 0; day <= 10; day++)
      history.Record(new VillageDay { TotalFoodProduced = day <= 5 ? day * 10 : 50 + (day - 5) * 30 });

    var food = history.Get(VillageMetric.FoodPerDay);
    Assert.AreEqual(11, food.Count);
    Assert.AreEqual(0f, food[0]);
    Assert.AreEqual(10f, food[2]); // Younger than the window
    Assert.AreEqual(10f, food[5]);
    Assert.AreEqual(30f, food[10]);
  }

  [Test]
  public void BirthsAreForgottenAfterTheWindow()
  {
    var history = new VillageHistory(15);
    for (int day = 0; day <= 20; day++)
      history.Record(new VillageDay { TotalBirths = day >= 2 ? 3 : 0 });

    var births = history.Get(VillageMetric.RecentBirths);
    Assert.AreEqual(3f, births[16]);
    Assert.AreEqual(0f, births[17]);
  }

  [Test]
  public void LandIsComparedWithTheFirstDay()
  {
    var history = new VillageHistory(15);
    history.Record(new VillageDay { WoodOnLand = 200 });
    history.Record(new VillageDay { WoodOnLand = 50 });
    Assert.AreEqual(25f, history.Get(VillageMetric.WoodOnLand)[1]);
    Assert.AreEqual(0f, history.Get(VillageMetric.FoodOnLand)[1]); // No food at all: no division by zero
  }
}
