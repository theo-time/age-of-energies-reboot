using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System.Text;

/// <summary>
/// Manages game statistics collection at regular intervals.
/// Data is structured to support: UI display, charting, and CSV export.
/// </summary>
[DefaultExecutionOrder(100)] // Initialize after other managers
public class StatisticsManager : MonoBehaviour
{
  public static StatisticsManager Instance { get; private set; }

  [Header("Collection Settings")]
  [Min(1)]
  [Tooltip("Collect statistics every N ticks")]
  public int collectionInterval = 60; // Default: collect every 60 ticks

  [Header("Data Retention")]
  [Min(10)]
  [Tooltip("Maximum number of snapshots to keep in memory")]
  public int maxSnapshots = 1000;

  // All collected statistics snapshots
  private List<StatisticsSnapshot> snapshots = new List<StatisticsSnapshot>();

  // References to other managers
  private Population population;
  private GridEnvironment gridEnvironment;
  private NaturalResourceManager naturalResourceManager;

  // Cached resource types for iteration
  private static readonly ResourceType[] resourceTypes = { ResourceType.Wood, ResourceType.Berries };

  // Task groups shown in the panel and exported to CSV, see GetTaskCategory
  private static readonly string[] taskCategories = { "Idle", "Berries", "BuildHome", "PublicWork", "Job", "Heating", "Leaving", "Rest", "Moving", "Exploration", "Other" };

  public StatisticsSnapshot LatestSnapshot => snapshots.Count > 0 ? snapshots[snapshots.Count - 1] : null;
  public List<StatisticsSnapshot> AllSnapshots => new List<StatisticsSnapshot>(snapshots);
  public int SnapshotCount => snapshots.Count;

  /// <summary>One record per day since the start of the game, for the charts. Never trimmed.</summary>
  public VillageHistory History { get; } = new VillageHistory();

  void Awake()
  {
    if (Instance != null && Instance != this)
    {
      Destroy(gameObject);
      return;
    }
    Instance = this;
  }

  void Start()
  {
    // Get references to other managers
    population = Population.Instance;
    gridEnvironment = GridEnvironment.Instance;
    naturalResourceManager = NaturalResourceManager.Instance;

    // Validate references
    if (population == null)
      Debug.LogError("StatisticsManager: Population instance not found!");
    if (gridEnvironment == null)
      Debug.LogError("StatisticsManager: GridEnvironment instance not found!");
    if (naturalResourceManager == null)
      Debug.LogWarning("StatisticsManager: NaturalResourceManager instance not found!");

    // Subscribe to simulation ticks
    if (TimeManager.Instance != null)
    {
      TimeManager.Instance.OnSimulationTick += OnSimulationTick;
      Debug.Log($"StatisticsManager initialized. Collection interval: {collectionInterval} ticks");
    }
    else
    {
      Debug.LogError("StatisticsManager: TimeManager instance not found!");
    }
  }

  void OnDestroy()
  {
    if (TimeManager.Instance != null)
    {
      TimeManager.Instance.OnSimulationTick -= OnSimulationTick;
    }
  }

  // The game can wait for the player before its first tick, with the interface already on screen
  void Update()
  {
    if (snapshots.Count > 0)
      return;
    CollectStatistics(0);
    if (History.DayCount == 0)
      RecordDay();
  }

  private void OnSimulationTick(long currentTick)
  {
    if (TimeManager.Instance.Calendar.Day >= History.DayCount)
      RecordDay();

    // Only collect at specified intervals
    if (currentTick % collectionInterval != 0)
      return;

    CollectStatistics(currentTick);
  }

  private void RecordDay()
  {
    AgentStatistics agents = CollectAgentStatistics();
    Dictionary<ResourceType, ResourceData> resources = CollectResourceStatistics().resourceData;
    ResourceData food = resources[ResourceType.Berries];
    ResourceData wood = resources[ResourceType.Wood];
    Production production = Village.Instance.Production;
    History.Record(new VillageDay
    {
      Villagers = agents.count,
      TotalBirths = population.births,
      TotalLosses = population.causesOfDeathCount.Values.Sum() + population.departedAgents,
      Energy01 = agents.count > 0 ? 1f - agents.exhaustionAverage : 0f,
      Health01 = agents.healthAverage,
      Homeless01 = agents.homelessnessAverage,
      TotalFoodProduced = production.GetTotal(ResourceType.Berries),
      TotalWoodProduced = production.GetTotal(ResourceType.Wood),
      FoodStored = food.totalInStore,
      WoodStored = wood.totalInStore,
      FoodOnLand = food.totalInTiles,
      WoodOnLand = wood.totalInTiles
    });
  }

  private void CollectStatistics(long tick)
  {
    var snapshot = new StatisticsSnapshot
    {
      tick = tick,
      agents = CollectAgentStatistics(),
      buildings = CollectBuildingStatistics(),
      resources = CollectResourceStatistics()
    };

    snapshots.Add(snapshot);

    // Manage memory by removing old snapshots
    if (snapshots.Count > maxSnapshots)
    {
      snapshots.RemoveAt(0);
    }
  }

  private AgentStatistics CollectAgentStatistics()
  {
    if (population == null)
      return new AgentStatistics();

    var agents = population.GetAgents();
    int agentCount = agents.Count;

    if (agentCount == 0)
    {
      return new AgentStatistics
      {
        count = 0,
        homelessnessTotal = 0,
        homelessnessAverage = 0,
        starvationTotal = 0,
        starvationAverage = 0,
        exhaustionTotal = 0,
        exhaustionAverage = 0,
        departedTotal = population.departedAgents,
        taskCounts = new Dictionary<string, int>(),
        taskPercentages = new Dictionary<string, float>(),
        exploringCount = 0,
        exploringPercentage = 0
      };
    }

    float totalHomelessness = 0;
    float totalStarvation = 0;
    float totalExhaustion = 0;
    int exploringCount = 0;
    float totalCold = 0;
    float totalHealth = 0;
    int fertileCount = 0;
    var taskCounts = new Dictionary<string, int>();
    foreach (string category in taskCategories)
      taskCounts[category] = 0;

    foreach (var agent in agents)
    {
      // Homelessness: 1 if no home, 0 if has home
      if (agent.homeTile == null)
        totalHomelessness += 1;

      // Starvation: normalized hunger (0 to 1)
      float maxHunger = agent.Brain != null ? 100f : 100f; // Could get from config
      totalStarvation += Mathf.Clamp01(agent.hunger / maxHunger);

      // Exhaustion: normalized energy depletion (0 to 1, inverted since lower energy = more exhausted)
      float maxEnergy = agent.Brain != null ? 100f : 100f; // Could get from config
      totalExhaustion += Mathf.Clamp01(1f - (agent.energy / maxEnergy));

      // Cold: 0 when warm, 1 at death
      totalCold += Mathf.Clamp01(1f - agent.warmth / 100f);

      totalHealth += agent.Health01;
      if (agent.IsFertile)
        fertileCount++;

      // Task tracking
      if (agent.Brain != null)
      {
        // Check if exploring
        if (agent.Brain.exploringSinceTick.HasValue)
        {
          exploringCount++;
          taskCounts["Exploration"]++;
        }
        else
        {
          // Count by task name
          string taskName = GetCurrentTaskName(agent);
          if (taskCounts.ContainsKey(taskName))
            taskCounts[taskName]++;
          else
            taskCounts["Other"]++;
        }
      }
      else
      {
        taskCounts["Idle"]++;
      }
    }

    // Calculate percentages
    var taskPercentages = new Dictionary<string, float>();
    foreach (var kvp in taskCounts)
    {
      taskPercentages[kvp.Key] = (float)kvp.Value / agentCount * 100f;
    }

    return new AgentStatistics
    {
      count = agentCount,
      homelessnessTotal = totalHomelessness,
      homelessnessAverage = totalHomelessness / agentCount,
      starvationTotal = totalStarvation,
      starvationAverage = totalStarvation / agentCount,
      exhaustionTotal = totalExhaustion,
      exhaustionAverage = totalExhaustion / agentCount,
      coldTotal = totalCold,
      coldAverage = totalCold / agentCount,
      healthAverage = totalHealth / agentCount,
      fertileCount = fertileCount,
      loyaltyAverage = population.GetAverageLoyalty(),
      departedTotal = population.departedAgents,
      taskCounts = taskCounts,
      taskPercentages = taskPercentages,
      exploringCount = exploringCount,
      exploringPercentage = (float)exploringCount / agentCount * 100f
    };
  }

  private string GetCurrentTaskName(Agent agent)
  {
    if (agent.Brain == null)
      return "Idle";

    var currentTask = agent.Brain.CurrentTask;
    if (currentTask == null)
      return "Idle";

    // Map task type to statistics categories
    return GetTaskCategory(currentTask.name);
  }

  /// <summary>
  /// Maps a TaskName to a statistics category for grouping
  /// </summary>
  private string GetTaskCategory(TaskName taskName)
  {
    switch (taskName)
    {
      case TaskName.Forage:
      case TaskName.ForageBerries:
      case TaskName.StockFood:
        return "Berries";

      case TaskName.Rest:
      case TaskName.EnterHome:
      case TaskName.ExitHome:
      case TaskName.PerformRest:
        return "Rest";

      case TaskName.BuildHouse:
      case TaskName.SetConstructionSite:
      case TaskName.ChooseHomePosition:
      case TaskName.ChopWood:
      case TaskName.SetHome:
      case TaskName.ClaimAbandonedHome:
        return "BuildHome";

      case TaskName.ConstructBuilding: // Only a root task on public sites, BuildHouse covers homes
        return "PublicWork";

      case TaskName.WorkAtWorkplace:
        return "Job";

      case TaskName.GatherHeatingWood:
        return "Heating";

      case TaskName.LeaveMap:
        return "Leaving";

      case TaskName.MoveToTile:
      case TaskName.MoveToHomePosition:
      case TaskName.MoveToHome:
        return "Moving";

      default:
        return "Other";
    }
  }

  private BuildingStatistics CollectBuildingStatistics()
  {
    if (gridEnvironment == null)
      return new BuildingStatistics();

    var allTiles = gridEnvironment.GetAllTiles();
    int houseCount = 0;
    int constructionSiteCount = 0;
    int publicBuildingCount = 0;
    int inhabitedHouseCount = 0;
    int abandonedHouseCount = 0;

    foreach (var tile in allTiles)
    {
      if (tile.HasBuilding())
      {
        var building = tile.GetBuilding();
        if (building is ConstructionSite)
        {
          constructionSiteCount++;
        }
        else if (building.HousingCapacity == 0)
        {
          publicBuildingCount++;
        }
        else
        {
          houseCount++;

          if (building.Inhabitants.Count > 0)
            inhabitedHouseCount++;
          else
            abandonedHouseCount++;
        }
      }
    }

    return new BuildingStatistics
    {
      houseCount = houseCount,
      constructionSiteCount = constructionSiteCount,
      publicBuildingCount = publicBuildingCount,
      inhabitedHouseCount = inhabitedHouseCount,
      abandonedHouseCount = abandonedHouseCount
    };
  }

  private ResourceStatistics CollectResourceStatistics()
  {
    if (gridEnvironment == null)
      return new ResourceStatistics();

    var allTiles = gridEnvironment.GetAllTiles();
    var resourceData = new Dictionary<ResourceType, ResourceData>();

    // Initialize resource data for each resource type
    foreach (var resourceType in resourceTypes)
    {
      resourceData[resourceType] = new ResourceData
      {
        totalOnMap = 0,
        totalInAgents = 0,
        totalInTiles = 0,
        percentageInAgents = 0,
        percentageInTiles = 0,
        averagePerTile = 0,
        tileCount = 0
      };
    }

    // Count resources in tiles
    foreach (var resourceType in resourceTypes)
    {
      ResourceData data = resourceData[resourceType];
      foreach (var tile in allTiles)
      {
        int amount = tile.GetResourceAmount(resourceType);
        data.totalInTiles += amount;
        if (amount > 0)
          data.tileCount++;
      }
    }

    // Count resources in agents
    if (population != null)
    {
      foreach (var agent in population.GetAgents())
      {
        var agentResources = agent.resources.getResources();
        foreach (var kvp in agentResources)
        {
          if (resourceData.ContainsKey(kvp.Key))
          {
            resourceData[kvp.Key].totalInAgents += kvp.Value;
          }
        }
      }
    }

    // Calculate derived values
    foreach (var resourceType in resourceTypes)
    {
      var data = resourceData[resourceType];
      if (Village.Instance != null)
        data.totalInStore = Village.Instance.Store.GetAmount(resourceType);
      data.totalOnMap = data.totalInTiles + data.totalInAgents + data.totalInStore;

      if (data.totalOnMap > 0)
      {
        data.percentageInAgents = (float)data.totalInAgents / data.totalOnMap * 100f;
        data.percentageInTiles = (float)data.totalInTiles / data.totalOnMap * 100f;
      }

      if (data.tileCount > 0)
      {
        data.averagePerTile = (float)data.totalInTiles / data.tileCount;
      }
    }

    return new ResourceStatistics
    {
      resourceData = resourceData
    };
  }

  /// <summary>
  /// Clear all collected statistics
  /// </summary>
  public void ClearStatistics()
  {
    snapshots.Clear();
    Debug.Log("StatisticsManager: All statistics cleared");
  }

  /// <summary>
  /// Export all statistics to CSV format
  /// </summary>
  public string ExportToCSV()
  {
    if (snapshots.Count == 0)
      return "No data to export";

    var csv = new StringBuilder();

    // Build header row
    var headers = new List<string> { "Tick" };

    // Agent headers
    headers.AddRange(new[] {
      "Agents_Count",
      "Agents_HomelessnessTotal",
      "Agents_HomelessnessAverage",
      "Agents_StarvationTotal",
      "Agents_StarvationAverage",
      "Agents_ExhaustionTotal",
      "Agents_ExhaustionAverage",
      "Agents_ColdTotal",
      "Agents_ColdAverage",
      "Agents_HealthAverage",
      "Agents_FertileCount",
      "Agents_LoyaltyAverage",
      "Agents_DepartedTotal"
    });

    foreach (string category in taskCategories)
    {
      headers.Add($"Agents_Task_{category}_Count");
      headers.Add($"Agents_Task_{category}_Percent");
    }

    // Building headers
    headers.AddRange(new[] {
      "Buildings_HouseCount",
      "Buildings_ConstructionSiteCount",
      "Buildings_PublicCount",
      "Buildings_InhabitedCount",
      "Buildings_AbandonedCount"
    });

    // Resource headers (for each resource type)
    foreach (var resourceType in resourceTypes)
    {
      headers.AddRange(new[] {
        $"Resource_{resourceType}_TotalOnMap",
        $"Resource_{resourceType}_TotalInAgents",
        $"Resource_{resourceType}_TotalInTiles",
        $"Resource_{resourceType}_TotalInStore",
        $"Resource_{resourceType}_PercentInAgents",
        $"Resource_{resourceType}_PercentInTiles",
        $"Resource_{resourceType}_AveragePerTile"
      });
    }

    csv.AppendLine(string.Join(",", headers));

    // Build data rows
    foreach (var snapshot in snapshots)
    {
      var row = new List<string> { snapshot.tick.ToString() };

      // Agent data
      row.Add(snapshot.agents.count.ToString());
      row.Add(snapshot.agents.homelessnessTotal.ToString("F2"));
      row.Add(snapshot.agents.homelessnessAverage.ToString("F4"));
      row.Add(snapshot.agents.starvationTotal.ToString("F2"));
      row.Add(snapshot.agents.starvationAverage.ToString("F4"));
      row.Add(snapshot.agents.exhaustionTotal.ToString("F2"));
      row.Add(snapshot.agents.exhaustionAverage.ToString("F4"));

      row.Add(snapshot.agents.coldTotal.ToString("F2"));
      row.Add(snapshot.agents.coldAverage.ToString("F4"));
      row.Add(snapshot.agents.healthAverage.ToString("F4"));
      row.Add(snapshot.agents.fertileCount.ToString());
      row.Add(snapshot.agents.loyaltyAverage.ToString("F2"));
      row.Add(snapshot.agents.departedTotal.ToString());

      // Task data
      foreach (string category in taskCategories)
      {
        row.Add(snapshot.agents.taskCounts.GetValueOrDefault(category, 0).ToString());
        row.Add(snapshot.agents.taskPercentages.GetValueOrDefault(category, 0f).ToString("F2"));
      }

      // Building data
      row.Add(snapshot.buildings.houseCount.ToString());
      row.Add(snapshot.buildings.constructionSiteCount.ToString());
      row.Add(snapshot.buildings.publicBuildingCount.ToString());
      row.Add(snapshot.buildings.inhabitedHouseCount.ToString());
      row.Add(snapshot.buildings.abandonedHouseCount.ToString());

      // Resource data
      foreach (var resourceType in resourceTypes)
      {
        var resourceData = snapshot.resources.resourceData.GetValueOrDefault(resourceType, new ResourceData());
        row.Add(resourceData.totalOnMap.ToString());
        row.Add(resourceData.totalInAgents.ToString());
        row.Add(resourceData.totalInTiles.ToString());
        row.Add(resourceData.totalInStore.ToString());
        row.Add(resourceData.percentageInAgents.ToString("F2"));
        row.Add(resourceData.percentageInTiles.ToString("F2"));
        row.Add(resourceData.averagePerTile.ToString("F2"));
      }

      csv.AppendLine(string.Join(",", row));
    }

    return csv.ToString();
  }

  /// <summary>
  /// Save CSV export to file
  /// </summary>
  public void SaveCSV(string filePath)
  {
    string csv = ExportToCSV();
    System.IO.File.WriteAllText(filePath, csv);
    Debug.Log($"StatisticsManager: CSV exported to {filePath}");
  }

  // DEBUG: Display statistics on screen
  void OnGUI()
  {
    var snapshot = LatestSnapshot;
    if (snapshot == null || !TimeManager.ShowDebugPanels)
      return;

    GUIStyle style = new GUIStyle(GUI.skin.label);
    style.fontSize = 14;
    style.normal.textColor = Color.white;

    GUIStyle headerStyle = new GUIStyle(style);
    headerStyle.fontStyle = FontStyle.Bold;
    headerStyle.fontSize = 16;

    float boxWidth = 350f;
    float boxHeight = Screen.height - 20f;
    float boxX = Screen.width - boxWidth - 10f;
    Rect boxRect = new Rect(boxX, 10, boxWidth, boxHeight);

    // Draw slightly transparent dark background
    GUI.color = new Color(0f, 0f, 0f, 0.85f);
    GUI.DrawTexture(boxRect, Texture2D.whiteTexture);
    GUI.color = Color.white;

    GUILayout.BeginArea(boxRect);
    GUILayout.BeginVertical();

    GUILayout.Label("STATISTICS DEBUG", headerStyle);
    GUILayout.Label($"Tick: {snapshot.tick}", style);
    GUILayout.Label($"Snapshots: {snapshots.Count}/{maxSnapshots}", style);
    GUILayout.Space(10);

    // Agent Statistics
    GUILayout.Label("=== AGENTS ===", headerStyle);
    GUILayout.Label($"Count: {snapshot.agents.count}", style);
    GUILayout.Label($"Homelessness: {snapshot.agents.homelessnessTotal:F0} ({snapshot.agents.homelessnessAverage:F2} avg)", style);
    GUILayout.Label($"Starvation: {snapshot.agents.starvationTotal:F1} ({snapshot.agents.starvationAverage:F3} avg)", style);
    GUILayout.Label($"Exhaustion: {snapshot.agents.exhaustionTotal:F1} ({snapshot.agents.exhaustionAverage:F3} avg)", style);
    GUILayout.Label($"Cold: {snapshot.agents.coldTotal:F1} ({snapshot.agents.coldAverage:F3} avg)", style);
    GUILayout.Label($"Loyalty: {snapshot.agents.loyaltyAverage:F0} avg, {snapshot.agents.departedTotal} departed", style);
    GUILayout.Label($"Exploring: {snapshot.agents.exploringCount} ({snapshot.agents.exploringPercentage:F1}%)", style);
    GUILayout.Space(5);

    GUILayout.Label("Tasks:", headerStyle);
    if (snapshot.agents.taskCounts != null)
    {
      foreach (var task in snapshot.agents.taskCounts.OrderByDescending(kvp => kvp.Value))
      {
        float percentage = snapshot.agents.taskPercentages.GetValueOrDefault(task.Key, 0f);
        GUILayout.Label($"  {task.Key}: {task.Value} ({percentage:F1}%)", style);
      }
    }
    GUILayout.Space(10);

    // Building Statistics
    GUILayout.Label("=== BUILDINGS ===", headerStyle);
    GUILayout.Label($"Houses: {snapshot.buildings.houseCount}", style);
    GUILayout.Label($"  Inhabited: {snapshot.buildings.inhabitedHouseCount}", style);
    GUILayout.Label($"  Abandoned: {snapshot.buildings.abandonedHouseCount}", style);
    GUILayout.Label($"Construction Sites: {snapshot.buildings.constructionSiteCount}", style);
    GUILayout.Label($"Public Buildings: {snapshot.buildings.publicBuildingCount}", style);
    GUILayout.Space(10);

    // Resource Statistics
    GUILayout.Label("=== RESOURCES ===", headerStyle);
    if (snapshot.resources.resourceData != null)
    {
      foreach (var resourceType in resourceTypes)
      {
        if (snapshot.resources.resourceData.TryGetValue(resourceType, out var data))
        {
          GUILayout.Label($"{resourceType}:", headerStyle);
          GUILayout.Label($"  Total: {data.totalOnMap}", style);
          GUILayout.Label($"  In Agents: {data.totalInAgents} ({data.percentageInAgents:F1}%)", style);
          GUILayout.Label($"  In Tiles: {data.totalInTiles} ({data.percentageInTiles:F1}%)", style);
          GUILayout.Label($"  In Store: {data.totalInStore}", style);
          GUILayout.Label($"  Avg/Tile: {data.averagePerTile:F2}", style);
          GUILayout.Space(5);
        }
      }
    }

    GUILayout.EndVertical();
    GUILayout.EndArea();
  }
}

#region Data Structures

/// <summary>
/// Complete snapshot of game statistics at a specific tick
/// </summary>
[System.Serializable]
public class StatisticsSnapshot
{
  public long tick;
  public AgentStatistics agents;
  public BuildingStatistics buildings;
  public ResourceStatistics resources;
}

/// <summary>
/// Agent-related statistics
/// </summary>
[System.Serializable]
public class AgentStatistics
{
  public int count;
  public float homelessnessTotal;
  public float homelessnessAverage;
  public float starvationTotal;
  public float starvationAverage;
  public float exhaustionTotal;
  public float exhaustionAverage;
  public float coldTotal;
  public float coldAverage;
  public float healthAverage; // 1 = fine, see Agent.Health01
  public int fertileCount; // Fed enough to have children
  public float loyaltyAverage;
  public int departedTotal; // Since the start of the game
  public Dictionary<string, int> taskCounts;
  public Dictionary<string, float> taskPercentages;
  public int exploringCount;
  public float exploringPercentage;
}

/// <summary>
/// Building-related statistics
/// </summary>
[System.Serializable]
public class BuildingStatistics
{
  public int houseCount;
  public int constructionSiteCount;
  public int publicBuildingCount;
  public int inhabitedHouseCount;
  public int abandonedHouseCount;
}

/// <summary>
/// Resource-related statistics (contains data for all resource types)
/// </summary>
[System.Serializable]
public class ResourceStatistics
{
  public Dictionary<ResourceType, ResourceData> resourceData;
}

/// <summary>
/// Data for a specific resource type
/// </summary>
[System.Serializable]
public class ResourceData
{
  public int totalOnMap;
  public int totalInAgents;
  public int totalInTiles;
  public int totalInStore;
  public float percentageInAgents;
  public float percentageInTiles;
  public float averagePerTile;
  public int tileCount; // Number of tiles with this resource
}

#endregion
