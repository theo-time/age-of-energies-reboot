using System.Collections.Generic;
using NUnit.Framework;

public class GameCalendarTests
{
  private static GameCalendar RunUntil(GameCalendar calendar, long lastTick, long firstTick = 1)
  {
    for (long tick = firstTick; tick <= lastTick; tick++)
      calendar.Advance(tick);
    return calendar;
  }

  [Test]
  public void StartsInSpringOfYearOne()
  {
    var calendar = new GameCalendar(300, 15);
    Assert.AreEqual(Season.Spring, calendar.Season);
    Assert.AreEqual(1, calendar.Year);
    Assert.AreEqual(1, calendar.DayOfSeason);
  }

  [Test]
  public void WinterStartsOnDay45AndTheYearEndsOnDay60()
  {
    var calendar = RunUntil(new GameCalendar(300, 15), 45 * 300 - 1);
    Assert.AreEqual(Season.Autumn, calendar.Season);
    Assert.AreEqual(1, calendar.DaysLeftInSeason);

    RunUntil(calendar, 45 * 300, 45 * 300);
    Assert.AreEqual(Season.Winter, calendar.Season);
    Assert.AreEqual(1, calendar.DayOfSeason);
    Assert.AreEqual(1, calendar.Year);

    RunUntil(calendar, 60 * 300, 45 * 300 + 1);
    Assert.AreEqual(Season.Spring, calendar.Season);
    Assert.AreEqual(2, calendar.Year);
  }

  [Test]
  public void EventsFireOncePerChange()
  {
    var calendar = new GameCalendar(10, 2);
    var seasons = new List<Season>();
    var years = new List<int>();
    int days = 0;
    calendar.SeasonStarted += seasons.Add;
    calendar.YearStarted += years.Add;
    calendar.DayStarted += _ => days++;

    RunUntil(calendar, 10 * 2 * 4);

    CollectionAssert.AreEqual(new[] { Season.Summer, Season.Autumn, Season.Winter, Season.Spring }, seasons);
    CollectionAssert.AreEqual(new[] { 2 }, years);
    Assert.AreEqual(8, days);
  }
}
