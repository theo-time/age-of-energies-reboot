using NUnit.Framework;
using UnityEngine;

public class SimulationRatesTests
{
  private GameConfig config;

  [SetUp]
  public void CreateConfig()
  {
    config = ScriptableObject.CreateInstance<GameConfig>();
    config.calendar.ticksPerDay = 2400;
    config.calendar.daysPerSeason = 5;
    config.agent.wakingHours = 16f;
    config.agent.sleepHours = 8f;
    config.agent.foodPerYear = 360f;
    config.agent.tilesPerWakingDay = 64f;
  }

  [TearDown]
  public void DestroyConfig() => Object.DestroyImmediate(config);

  [Test]
  public void ADayAwakeAndANightBringEnergyBackToTheSameLevel()
  {
    var rates = new SimulationRates(config);
    Assert.AreEqual(1600f, rates.TicksPerWakingDay, 0.01f);
    Assert.AreEqual(rates.EnergyLossPerTick * 1600f, rates.EnergyGainPerTickAtHome * 800f, 0.01f);
  }

  [Test]
  public void AYearOfHungerIsTheFoodOfAYear()
  {
    var rates = new SimulationRates(config);
    Assert.AreEqual(360f, rates.HungerPerTick * rates.TicksPerYear, 0.01f);
    Assert.AreEqual(18f, rates.FoodPerDay, 0.001f);
  }

  [Test]
  public void LongerDaysKeepEveryDailyAndYearlyAmount()
  {
    var before = new SimulationRates(config);
    float walked = before.WalkPerTick * before.TicksPerWakingDay;
    float work = before.GetWorkPerTick(1.5f) * before.TicksPerWakingDay;

    config.calendar.ticksPerDay = 1200;
    var after = new SimulationRates(config);
    Assert.AreEqual(walked, after.WalkPerTick * after.TicksPerWakingDay, 0.001f);
    Assert.AreEqual(work, after.GetWorkPerTick(1.5f) * after.TicksPerWakingDay, 0.001f);
    Assert.AreEqual(before.FoodPerDay, after.FoodPerDay, 0.001f);
  }
}

public class GatheringWorkTests
{
  private readonly object here = new object(), there = new object();

  [Test]
  public void SmallStepsAddUpToWholeUnits()
  {
    var work = new GatheringWork();
    int units = 0;
    for (int i = 0; i < 10; i++)
      units += work.Work(here, ResourceType.Wood, 0.3f);
    Assert.AreEqual(3, units);
  }

  [Test]
  public void MovingLosesTheUnitThatWasStarted()
  {
    var work = new GatheringWork();
    work.Work(here, ResourceType.Wood, 0.9f);
    Assert.AreEqual(0, work.Work(there, ResourceType.Wood, 0.2f));
    Assert.IsFalse(work.IsOn(here, ResourceType.Wood));
  }
}
