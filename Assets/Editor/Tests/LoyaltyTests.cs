using NUnit.Framework;

public class LoyaltyTests
{
  // Not the settings of the game: these tests are about the rules
  private static readonly GameConfig.LoyaltyConfig config = new GameConfig.LoyaltyConfig
  {
    starting = 70f, goodDayGain = 1f, hungryAbove = 60f, hungryLoss = 2f, acceptedTaxRate = 0.2f, lossPerTaxPoint = 0.05f,
    disobeyBelow = 40f, leaveBelow = 20f
  };

  private static Loyalty After(int days, float hunger, bool isWarm, bool isHoused, float taxRate)
  {
    var loyalty = new Loyalty(config);
    for (int day = 0; day < days; day++)
      loyalty.EndDay(hunger, isWarm, isHoused, taxRate);
    return loyalty;
  }

  [Test]
  public void AGoodLifeMakesVillagersLoyalUpToTheMaximum()
  {
    Assert.AreEqual(80f, After(10, 20f, true, true, 0.2f).Value, 0.01f);
    Assert.AreEqual(Loyalty.Max, After(100, 20f, true, true, 0f).Value);
  }

  [Test]
  public void ColdOrHomelessDaysBringNothing()
  {
    Assert.AreEqual(70f, After(10, 20f, false, true, 0.2f).Value, 0.01f);
    Assert.AreEqual(70f, After(10, 20f, true, false, 0.2f).Value, 0.01f);
  }

  [Test]
  public void HungerAndHighTaxLeadToCheatingThenLeaving()
  {
    // -2 for hunger and -1.5 for 30 tax points too many = -3.5 a day
    Assert.IsTrue(After(8, 80f, true, true, 0.5f).Obeys);

    Loyalty cheater = After(9, 80f, true, true, 0.5f);
    Assert.IsFalse(cheater.Obeys);
    Assert.IsFalse(cheater.WantsToLeave);

    Assert.IsTrue(After(15, 80f, true, true, 0.5f).WantsToLeave);
  }
}
