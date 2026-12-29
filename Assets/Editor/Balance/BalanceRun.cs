using System;
using System.Collections.Generic;

/// <summary>A world to play on. Same map and seed, same settings: same result.</summary>
[Serializable]
public class BalanceMap
{
  public string name;
  public int seed;
  public int size;
  public int woodTiles;
  public int berriesTiles;
  public int villagers;
}

/// <summary>One setting multiplied by a factor, for the time of a run.</summary>
[Serializable]
public class SettingChange
{
  public string path; // Field path in GameConfig, e.g. "cold.daysToFreeze"
  public float factor = 1f;

  public override string ToString() => string.IsNullOrEmpty(path) ? "" : $"{path} x{factor:0.##}";
}

[Serializable]
public class NamedValue
{
  public string name;
  public float value;
}

/// <summary>What happened on one map. Values are named, so that old reports stay readable when some are added.</summary>
[Serializable]
public class BalanceResult
{
  public string map;
  public SettingChange change = new SettingChange();
  public List<int> villagersBySeason = new List<int>();
  public List<NamedValue> values = new List<NamedValue>();

  public void Set(string name, float value) => values.Add(new NamedValue { name = name, value = value });

  public bool TryGet(string name, out float value)
  {
    NamedValue found = values.Find(entry => entry.name == name);
    value = found?.value ?? 0f;
    return found != null;
  }
}

/// <summary>The results of a series of runs, saved as a file to compare with later ones.</summary>
[Serializable]
public class BalanceReport
{
  public string name;
  public int years;
  public List<BalanceResult> results = new List<BalanceResult>();

  /// <summary>Names of all values, in the order they were first met.</summary>
  public List<string> GetValueNames()
  {
    var names = new List<string>();
    foreach (BalanceResult result in results)
    {
      foreach (NamedValue entry in result.values)
      {
        if (!names.Contains(entry.name))
          names.Add(entry.name);
      }
    }
    return names;
  }

  /// <summary>Average, lowest and highest value over the maps played with this change (none by default).</summary>
  /// <returns>False if no run has this value. A cause of death that never happened counts as 0.</returns>
  public bool Summarize(string valueName, string change, out float average, out float lowest, out float highest)
  {
    average = 0f;
    lowest = float.MaxValue;
    highest = float.MinValue;
    int count = 0;
    bool isKnown = false;
    foreach (BalanceResult result in results)
    {
      if (result.change.ToString() != change)
        continue;
      isKnown |= result.TryGet(valueName, out float value);
      average += value;
      lowest = Math.Min(lowest, value);
      highest = Math.Max(highest, value);
      count++;
    }
    if (count > 0)
      average /= count;
    return isKnown;
  }
}

/// <summary>What to play: every change on every map. No change at all counts as one.</summary>
[Serializable]
public class BalancePlan
{
  public string name = "latest";
  public int years = 3;
  public List<BalanceMap> maps = new List<BalanceMap>();
  public List<SettingChange> changes = new List<SettingChange>();

  public int RunCount => maps.Count * Math.Max(1, changes.Count);

  /// <summary>Ordinary, scarce and large worlds, several of each: one map alone says little.</summary>
  public static List<BalanceMap> StandardMaps() => new List<BalanceMap>
  {
    new BalanceMap { name = "Ordinary A", seed = 7, size = 80, woodTiles = 1600, berriesTiles = 1000, villagers = 20 },
    new BalanceMap { name = "Ordinary B", seed = 3, size = 80, woodTiles = 1600, berriesTiles = 1000, villagers = 20 },
    new BalanceMap { name = "Ordinary C", seed = 11, size = 80, woodTiles = 1600, berriesTiles = 1000, villagers = 20 },
    new BalanceMap { name = "Scarce A", seed = 7, size = 80, woodTiles = 900, berriesTiles = 400, villagers = 20 },
    new BalanceMap { name = "Scarce B", seed = 3, size = 80, woodTiles = 900, berriesTiles = 400, villagers = 20 },
    new BalanceMap { name = "Large", seed = 7, size = 160, woodTiles = 6400, berriesTiles = 4000, villagers = 60 }
  };

  /// <summary>The settings that shape the pace of life. Any number in GameConfig can be added by its path.</summary>
  public static readonly string[] MainSettings =
  {
    "agent.tilesPerWakingDay", "agent.berriesPerWakingDay", "agent.woodPerWakingDay",
    "agent.foodPerYear", "agent.sleepHours", "agent.childrenPerYear",
    "environment.regrowthChecksPerYear", "environment.berriesTileCount",
    "cold.heatingWoodPerWinter", "cold.daysToFreeze"
  };

  /// <summary>Every main setting a bit lower, then a bit higher, compared with no change at all.</summary>
  public static BalancePlan Sensitivity(string name, int years, float step = 0.2f)
  {
    var plan = new BalancePlan { name = name, years = years, maps = StandardMaps().GetRange(0, 3) };
    plan.changes.Add(new SettingChange());
    foreach (string path in MainSettings)
    {
      plan.changes.Add(new SettingChange { path = path, factor = 1f - step });
      plan.changes.Add(new SettingChange { path = path, factor = 1f + step });
    }
    return plan;
  }
}
