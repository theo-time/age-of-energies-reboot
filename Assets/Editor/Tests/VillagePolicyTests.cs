using NUnit.Framework;
using UnityEngine;

public class VillagePolicyTests
{
  private VillagePolicy policy;
  private VillageOrders orders;
  private GameConfig config;

  [SetUp]
  public void SetUp()
  {
    config = ScriptableObject.CreateInstance<GameConfig>();
    policy = new VillagePolicy();
    orders = new VillageOrders(policy, new PublicWorks(new CommonStore(), new Production()), null, config);
  }

  [TearDown]
  public void TearDown()
  {
    Object.DestroyImmediate(config);
  }

  [Test]
  public void TaxStaysWithinTheAllowedRange()
  {
    orders.SetTaxRate(0.9f);
    Assert.AreEqual(config.village.maxTaxRate, policy.TaxRate);
    orders.SetTaxRate(-1f);
    Assert.AreEqual(0f, policy.TaxRate);
  }

  [Test]
  public void ClosingATileNotifiesOnce()
  {
    var position = new Vector2Int(3, 4);
    int changes = 0;
    policy.ClosedAreaChanged += (_, _) => changes++;

    orders.SetClosed(position, true);
    orders.SetClosed(position, true);
    Assert.IsTrue(policy.IsClosed(position));
    Assert.AreEqual(1, policy.ClosedTileCount);
    Assert.AreEqual(1, changes);

    orders.SetClosed(position, false);
    Assert.IsFalse(policy.IsClosed(position));
    Assert.AreEqual(2, changes);
  }
}
