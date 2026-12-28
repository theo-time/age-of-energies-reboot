using System.Collections.Generic;
using NUnit.Framework;

public class DistributionTests
{
  private class Villager : IGiftReceiver
  {
    public int Received;
    public float Loyalty;

    public void ReceiveGift(ResourceType resourceType, int amount, float loyalty)
    {
      Received += amount;
      Loyalty += loyalty;
    }
  }

  private readonly GameConfig.GiftConfig config = new GameConfig.GiftConfig { foodPerVillager = 10, daysBetween = 15, loyaltyGain = 5f };
  private List<Villager> villagers;
  private CommonStore store;
  private Gifts gifts;
  private int day;

  [SetUp]
  public void SetUp()
  {
    day = 0;
    villagers = new List<Villager> { new Villager(), new Villager() };
    store = new CommonStore();
    gifts = new Gifts(store, config, () => villagers, () => day);
  }

  [TestCase(DistributionRule.Nobody, false, false)]
  [TestCase(DistributionRule.Needy, false, true)]
  [TestCase(DistributionRule.Everyone, true, true)]
  public void TheRuleSaysWhoIsServed(DistributionRule rule, bool servesOthers, bool servesNeedy)
  {
    Assert.AreEqual(servesOthers, rule.Allows(isNeedy: false));
    Assert.AreEqual(servesNeedy, rule.Allows(isNeedy: true));
  }

  [Test]
  public void AGiftIsForEverybodyOrNobody()
  {
    store.Deposit(ResourceType.Berries, 19);
    Assert.IsFalse(gifts.Give(ResourceType.Berries));
    Assert.AreEqual(19, store.GetAmount(ResourceType.Berries));

    store.Deposit(ResourceType.Berries, 6);
    Assert.IsTrue(gifts.Give(ResourceType.Berries));
    Assert.AreEqual(5, store.GetAmount(ResourceType.Berries));
    Assert.AreEqual(10, villagers[1].Received);
    Assert.AreEqual(5f, villagers[1].Loyalty);
  }

  [Test]
  public void TheSameGiftHasToWait()
  {
    store.Deposit(ResourceType.Berries, 1000);
    gifts.Give(ResourceType.Berries);
    day = 14;
    Assert.AreEqual(1, gifts.GetDaysToWait(ResourceType.Berries));
    Assert.IsFalse(gifts.Give(ResourceType.Berries));
    day = 15;
    Assert.IsTrue(gifts.Give(ResourceType.Berries));
  }
}
