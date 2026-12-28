using System.Collections.Generic;
using NUnit.Framework;

public class VillageStoreTests
{
  [Test]
  public void DepositStopsAtCapacityAndGranarySpaceAddsUp()
  {
    var store = new CommonStore();
    store.SetCapacity(ResourceType.Berries, 500);
    Assert.AreEqual(500, store.Deposit(ResourceType.Berries, 600));
    Assert.AreEqual(0, store.Deposit(ResourceType.Berries, 10));

    store.AddCapacity(ResourceType.Berries, 2000);
    Assert.AreEqual(2000, store.GetFreeSpace(ResourceType.Berries));
  }

  [Test]
  public void WoodIsUnlimitedAndStaysSo()
  {
    var store = new CommonStore();
    store.AddCapacity(ResourceType.Wood, 100);
    Assert.AreEqual(1000000, store.Deposit(ResourceType.Wood, 1000000));
  }

  [Test]
  public void PayingIsAllOrNothing()
  {
    var store = new CommonStore();
    store.Deposit(ResourceType.Wood, 499);
    var cost = new Dictionary<ResourceType, int> { { ResourceType.Wood, 500 } };
    Assert.IsFalse(store.TryPay(cost));
    Assert.AreEqual(499, store.GetAmount(ResourceType.Wood));

    store.Deposit(ResourceType.Wood, 1);
    Assert.IsTrue(store.TryPay(cost));
    Assert.AreEqual(0, store.GetAmount(ResourceType.Wood));
  }

  [Test]
  public void TaxIsTheSameByThePieceOrInBulk()
  {
    var byThePiece = new TaxAccount();
    int paid = 0;
    for (int i = 0; i < 500; i++)
      paid += byThePiece.GetTaxDue(ResourceType.Wood, 1, 0.2f);
    Assert.AreEqual(100, paid, 1);

    Assert.AreEqual(10, new TaxAccount().GetTaxDue(ResourceType.Berries, 50, 0.2f));
    Assert.AreEqual(0, new TaxAccount().GetTaxDue(ResourceType.Berries, 50, 0f));
  }
}
