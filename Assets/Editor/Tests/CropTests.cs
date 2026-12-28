using NUnit.Framework;

public class CropTests
{
  private static int BringInWholeSeason(Crop crop, CommonStore store)
  {
    int before = store.GetAmount(ResourceType.Berries);
    for (int day = 1; day <= 15; day++)
      crop.BringIn(day / 15f, food => store.Deposit(ResourceType.Berries, food));
    return store.GetAmount(ResourceType.Berries) - before;
  }

  [TestCase(1f, 1f, 1440)]
  [TestCase(1f, 0f, 720)]
  [TestCase(0f, 0f, 0)]
  public void HarvestFollowsTheWork(float first, float second, int expected)
  {
    var crop = new Crop(1440, 2);
    crop.Tend(0, first);
    crop.Tend(1, second);
    crop.Ripen();
    Assert.AreEqual(expected, BringInWholeSeason(crop, new CommonStore()));
    Assert.AreEqual(0, crop.Remaining);
  }

  [Test]
  public void OneWorkerCannotDoTheShareOfTwo()
  {
    var crop = new Crop(1440, 2);
    crop.Tend(0, 5f);
    Assert.AreEqual(0.5f, crop.Growth);
    Assert.IsFalse(crop.NeedsWork(0));
    Assert.IsTrue(crop.NeedsWork(1));
  }

  [Test]
  public void FoodWaitsInTheFieldWhileTheStoreIsFullAndIsLostInWinter()
  {
    var store = new CommonStore();
    store.SetCapacity(ResourceType.Berries, 500);
    var crop = new Crop(1440, 1);
    crop.Tend(0, 1f);
    crop.Ripen();
    Assert.AreEqual(500, BringInWholeSeason(crop, store));
    Assert.AreEqual(940, crop.Remaining);

    store.Withdraw(ResourceType.Berries, 100);
    crop.BringIn(1f, food => store.Deposit(ResourceType.Berries, food));
    Assert.AreEqual(840, crop.Remaining);

    crop.Clear();
    Assert.AreEqual(0, crop.Remaining);
    Assert.AreEqual(0f, crop.Growth);
  }
}
