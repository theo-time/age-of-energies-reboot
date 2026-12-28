using NUnit.Framework;

public class LoyaltyTests
{
  private static Loyalty After(int days, float hunger, bool isWarm, bool isHoused, float taxRate)
  {
    var loyalty = new Loyalty(new GameConfig.LoyaltyConfig());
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
