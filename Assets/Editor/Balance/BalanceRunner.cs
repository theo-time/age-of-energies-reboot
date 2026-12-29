using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using AsyncTask = System.Threading.Tasks.Task; // Task alone is what villagers do

/// <summary>
/// Plays a plan in Play Mode, as fast as the computer can, without a player: no tax change, no public works, only the
/// village centre. Settings are changed in memory only and always put back, even when Play Mode is left halfway.
/// </summary>
public static class BalanceRunner
{
  private const string ConfigPath = "Assets/GameConfig.asset";
  private const double SliceSeconds = 0.05; // Simulation between two breaths of the Editor
  private const int SamplesPerDay = 10;

  public static bool IsRunning { get; private set; }
  public static string Progress { get; private set; } = "";

  /// <summary>Reports are kept next to Assets, in version control: the reference is part of the project.</summary>
  public static string ReportFolder => Path.Combine(Path.GetDirectoryName(Application.dataPath), "BalanceReports");

  public static GameConfig LoadConfig() => AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);

  public static async Task<BalanceReport> Run(BalancePlan plan)
  {
    if (IsRunning)
      throw new InvalidOperationException("Runs are already going on.");

    IsRunning = true;
    bool wasPlaying = EditorApplication.isPlaying;
    GameConfig config = LoadConfig();
    string settings = EditorJsonUtility.ToJson(config);
    var report = new BalanceReport { name = plan.name, years = plan.years };
    try
    {
      if (!wasPlaying)
        EditorApplication.EnterPlaymode();
      await WaitUntil(() => EditorApplication.isPlaying && IsSimulationReady(null));

      List<SettingChange> changes = plan.changes.Count > 0 ? plan.changes : new List<SettingChange> { new SettingChange() };
      foreach (SettingChange change in changes)
      {
        foreach (BalanceMap map in plan.maps)
        {
          Progress = $"{report.results.Count + 1}/{plan.RunCount}: {map.name} {change}";
          EditorJsonUtility.FromJsonOverwrite(settings, config);
          Apply(config, map);
          Apply(config, change);
          report.results.Add(await Play(config, map, change, plan.years));
        }
      }
      Save(report);
    }
    finally
    {
      EditorJsonUtility.FromJsonOverwrite(settings, config);
      EditorUtility.ClearDirty(config);
      IsRunning = false;
      Progress = "";
      if (!wasPlaying && EditorApplication.isPlaying)
        EditorApplication.ExitPlaymode();
    }
    return report;
  }

  private static void Apply(GameConfig config, BalanceMap map)
  {
    GameConfig.EnvironmentConfig land = config.environment;
    land.randomSeed = map.seed;
    land.gridWidth = land.gridHeight = map.size;
    land.woodTileCount = map.woodTiles;
    land.berriesTileCount = map.berriesTiles;
    config.population.startingSize = map.villagers;
    config.population.spawnAreaMin = Vector2.one * (map.size / 2 - 5);
    config.population.spawnAreaMax = Vector2.one * (map.size / 2 + 5);
    config.session.endless = true;
  }

  /// <summary>Multiplies the setting at the given path, e.g. "cold.daysToFreeze".</summary>
  public static void Apply(GameConfig config, SettingChange change)
  {
    if (string.IsNullOrEmpty(change.path))
      return;

    object owner = config;
    string[] names = change.path.Split('.');
    for (int i = 0; i < names.Length - 1; i++)
      owner = GetField(owner, names[i], change.path).GetValue(owner);

    FieldInfo field = GetField(owner, names[names.Length - 1], change.path);
    float value = Convert.ToSingle(field.GetValue(owner)) * change.factor;
    field.SetValue(owner, field.FieldType == typeof(int) ? (object)Mathf.Max(1, Mathf.RoundToInt(value)) : value);
  }

  private static FieldInfo GetField(object owner, string name, string path)
  {
    return owner.GetType().GetField(name) ?? throw new ArgumentException($"No setting called {path}.");
  }

  private static async Task<BalanceResult> Play(GameConfig config, BalanceMap map, SettingChange change, int years)
  {
    TimeManager previous = TimeManager.Instance;
    GameSession.Instance.Restart();
    await WaitUntil(() => IsSimulationReady(previous));

    TimeManager time = TimeManager.Instance;
    time.IsPaused = true;
    PlaceCenter(map.size);
    time.IsPaused = true; // Placing the centre starts the game

    var watch = new BalanceWatch(map.name, change, SamplesPerDay);
    int ticksPerSample = Mathf.Max(1, time.Calendar.TicksPerDay / SamplesPerDay);
    long lastTick = (long)years * time.Calendar.DaysPerYear * time.Calendar.TicksPerDay;
    while (time.totalTicks < lastTick && Population.Instance.populationSize > 0)
    {
      double sliceEnd = EditorApplication.timeSinceStartup + SliceSeconds;
      while (EditorApplication.timeSinceStartup < sliceEnd && time.totalTicks < lastTick)
      {
        time.RunTicks(ticksPerSample);
        watch.Sample();
      }
      await AsyncTask.Yield();
      if (!EditorApplication.isPlaying)
        throw new OperationCanceledException("Play Mode was left during the runs.");
    }
    return watch.Finish();
  }

  private static void PlaceCenter(int mapSize)
  {
    GridEnvironment land = GridEnvironment.Instance;
    VillageOrders orders = Village.Instance.Orders;
    Tile middle = land.GetTileAtGridPosFast(Vector2.one * (mapSize / 2));
    Tile site = land.FindClosestTile(middle, 30, tile => orders.CanPlaceBuilding(orders.VillageCenter, tile).IsValid);
    orders.PlaceBuilding(orders.VillageCenter, site);
    MapToolController.Instance.Select(null);
  }

  private static bool IsSimulationReady(TimeManager previous)
  {
    return TimeManager.Instance != null && !ReferenceEquals(TimeManager.Instance, previous)
      && Population.Instance != null && Population.Instance.populationSize > 0
      && MapToolController.Instance != null && Village.Instance != null && Village.Instance.Orders != null
      && StatisticsManager.Instance != null && StatisticsManager.Instance.SnapshotCount > 0;
  }

  private static async AsyncTask WaitUntil(Func<bool> condition)
  {
    double end = EditorApplication.timeSinceStartup + 30;
    while (!condition())
    {
      if (EditorApplication.timeSinceStartup > end)
        throw new TimeoutException("The game did not start.");
      await AsyncTask.Delay(20);
    }
  }

  private static void Save(BalanceReport report)
  {
    Directory.CreateDirectory(ReportFolder);
    File.WriteAllText(GetPath(report.name), JsonUtility.ToJson(report, true));
  }

  public static BalanceReport Load(string name)
  {
    string path = GetPath(name);
    return File.Exists(path) ? JsonUtility.FromJson<BalanceReport>(File.ReadAllText(path)) : null;
  }

  public static string[] ListReports()
  {
    return Directory.Exists(ReportFolder)
      ? Directory.GetFiles(ReportFolder, "*.json").Select(Path.GetFileNameWithoutExtension).OrderBy(name => name).ToArray()
      : new string[0];
  }

  private static string GetPath(string name) => Path.Combine(ReportFolder, name + ".json");
}
