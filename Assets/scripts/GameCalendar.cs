using System;

public enum Season
{
  Spring,
  Summer,
  Autumn,
  Winter
}

/// <summary>
/// Turns the tick counter into days, seasons and years. Plain class with no scene dependency:
/// TimeManager owns the running instance (TimeManager.Instance.Calendar) and any system can read it
/// or subscribe to its events. Events fire at the start of a tick, before the agents are simulated.
/// </summary>
public class GameCalendar
{
  public const int SeasonsPerYear = 4;

  public readonly int TicksPerDay;
  public readonly int DaysPerSeason;

  // Days elapsed since the start of the simulation (0-based)
  public int Day { get; private set; }
  // 1-based values, ready for display
  public int Year { get; private set; } = 1;
  public int DayOfSeason { get; private set; } = 1;
  public Season Season { get; private set; } = Season.Spring;
  public float DayProgress01 { get; private set; }

  public int DaysPerYear => DaysPerSeason * SeasonsPerYear;
  public int TicksPerSeason => TicksPerDay * DaysPerSeason;
  // Days left in the current season, today included
  public int DaysLeftInSeason => DaysPerSeason - DayOfSeason + 1;

  // Each event carries the value that has just started
  public event Action<int> DayStarted;
  public event Action<Season> SeasonStarted;
  public event Action<int> YearStarted;

  public GameCalendar(int ticksPerDay, int daysPerSeason)
  {
    TicksPerDay = Math.Max(1, ticksPerDay);
    DaysPerSeason = Math.Max(1, daysPerSeason);
  }

  /// <summary>
  /// Moves the calendar to the given tick. Must be called for every tick, in order.
  /// </summary>
  public void Advance(long tick)
  {
    DayProgress01 = (tick % TicksPerDay) / (float)TicksPerDay;

    int newDay = (int)(tick / TicksPerDay);
    if (newDay == Day)
      return;

    Season previousSeason = Season;
    int previousYear = Year;

    Day = newDay;
    Year = Day / DaysPerYear + 1;
    Season = (Season)(Day / DaysPerSeason % SeasonsPerYear);
    DayOfSeason = Day % DaysPerSeason + 1;

    // All values are up to date before any subscriber runs
    if (Year != previousYear)
      YearStarted?.Invoke(Year);
    if (Season != previousSeason)
      SeasonStarted?.Invoke(Season);
    DayStarted?.Invoke(Day);
  }
}
