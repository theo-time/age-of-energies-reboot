using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Centralized game configuration using ScriptableObject.
/// Create an asset via: Assets > Create > Game Config
/// Reference this single asset in all managers to ensure consistent values.
/// </summary>
[CreateAssetMenu(fileName = "GameConfig", menuName = "Game Config", order = 0)]
public class GameConfig : ScriptableObject
{
  [Header("Agent Configuration")]
  public AgentConfig agent = new AgentConfig();

  [Header("Population Configuration")]
  public PopulationConfig population = new PopulationConfig();

  [Header("Environment Configuration")]
  public EnvironmentConfig environment = new EnvironmentConfig();

  [Header("Buildings Configuration")]
  public BuildingsConfig buildings = new BuildingsConfig();

  [Header("Calendar Configuration")]
  public CalendarConfig calendar = new CalendarConfig();

  [Header("Village Configuration")]
  public VillageConfig village = new VillageConfig();

  [Header("Settlement Configuration")]
  public SettlementConfig settlement = new SettlementConfig();

  [Header("Knowledge Configuration")]
  public KnowledgeConfig knowledge = new KnowledgeConfig();

  [Header("Gift Configuration")]
  public GiftConfig gifts = new GiftConfig();

  [Header("Farm Configuration")]
  public FarmConfig farm = new FarmConfig();

  [Header("Cold Configuration")]
  public ColdConfig cold = new ColdConfig();

  [Header("Loyalty Configuration")]
  public LoyaltyConfig loyalty = new LoyaltyConfig();

  [Header("Session Configuration")]
  public SessionConfig session = new SessionConfig();

  [Header("Debug Configuration")]
  public DebugConfig debug = new DebugConfig();

  [Header("Camera Configuration")]
  public CameraConfig camera = new CameraConfig();

  /// <summary>Raised when a setting is changed by hand in the Editor, so that a running game follows.</summary>
  public event System.Action Changed;

  void OnValidate() => Changed?.Invoke();

  /// <summary>
  /// Villagers. Durations are in hours, days and years, never in ticks: SimulationRates converts them.
  /// Work is counted in waking days, the time one villager is awake in a day.
  /// </summary>
  [System.Serializable]
  public class AgentConfig
  {
    [Header("Waking and sleeping")]
    [Min(0.1f)]
    [Tooltip("Hours a rested villager stays awake before being tired (energy from its maximum to the threshold)")]
    public float wakingHours = 16f;

    [Min(0.1f)]
    [Tooltip("Hours a tired villager sleeps at home to be fully rested")]
    public float sleepHours = 8f;

    [Min(0.1f)]
    [Tooltip("The same without a home")]
    public float sleepHoursOutside = 12f;

    [Header("Work and movement, per waking day")]
    [Min(0.1f)]
    [Tooltip("Tiles walked in a waking day of walking")]
    public float tilesPerWakingDay = 64f;

    [Min(1f)]
    [Tooltip("Berries picked in a waking day of picking")]
    public float berriesPerWakingDay = 500f;

    [Min(1f)]
    [Tooltip("Wood chopped in a waking day of chopping")]
    public float woodPerWakingDay = 250f;

    [Header("Food. One food takes away one point of hunger")]
    [Min(0f)]
    [Tooltip("Food one villager eats in a year")]
    public float foodPerYear = 360f;

    [Min(0.1f)]
    [Tooltip("Days after a full meal before a villager is hungry again")]
    public float daysBetweenMeals = 1f;

    [Min(0f)]
    [Tooltip("Days of food a villager takes along when leaving the bushes after a meal")]
    public float provisionDays = 2f;

    [Tooltip("Hunger from which a villager looks for food even when exhausted")]
    public float starvingHunger = 60f;

    [Tooltip("Hunger that kills")]
    public float maxHunger = 100f;

    [Tooltip("Hunger of new villagers (randomized ±20%)")]
    public float startingHunger = 10f;

    [Header("Energy")]
    [Tooltip("Energy of a rested villager")]
    public float maxEnergy = 100f;

    [Tooltip("Energy below which a villager is tired")]
    public float energyThreshold = 30f;

    [Tooltip("Energy a villager wants to have left once back home. Below, rest comes before a meal")]
    public float exhaustedEnergy = 10f;

    [Tooltip("Energy of new villagers (randomized ±20%)")]
    public float startingEnergy = 80f;

    [Header("Life cycle")]
    [Min(0f)]
    [Tooltip("Children a villager who always eats enough has in a year, on average")]
    public float childrenPerYear = 0.22f;

    [Min(1f)]
    [Tooltip("Age at which a villager dies of old age")]
    public float lifespanYears = 55f;

    [Tooltip("Enable agents dying")]
    public bool enableDie = true;

    [Tooltip("Enable agents reproducing")]
    public bool enableReproduce = true;

    [Header("Performance")]
    [Min(1)]
    [Tooltip("Villagers think every N simulation ticks (higher = faster game, slower reactions). Does not change how fast they work.")]
    public int brainTickRate = 5;

    public float GetGatheringPerWakingDay(ResourceType resourceType)
    {
      switch (resourceType)
      {
        case ResourceType.Berries: return berriesPerWakingDay;
        case ResourceType.Wood: return woodPerWakingDay;
        default: throw new System.ArgumentOutOfRangeException(nameof(resourceType));
      }
    }
  }

  [System.Serializable]
  public class PopulationConfig
  {
    [Tooltip("Number of agents to spawn at game start")]
    public int startingSize = 1;

    [Tooltip("Spawn area bounds (min X, min Y)")]
    public Vector2 spawnAreaMin = new Vector2(0, 0);

    [Tooltip("Spawn area bounds (max X, max Y)")]
    public Vector2 spawnAreaMax = new Vector2(10, 10);
  }

  [System.Serializable]
  public class EnvironmentConfig
  {
    [Header("Grid Settings")]
    [Tooltip("Grid width in tiles")]
    public int gridWidth = 1;

    [Tooltip("Grid height in tiles")]
    public int gridHeight = 1;

    [Tooltip("Size of each tile in world units")]
    public float tileSize = 1f;

    [Header("Procedural Generation")]
    [Tooltip("Perlin noise scale for resource distribution")]
    public float perlinScale = 0.1f;

    [Tooltip("Range for random Perlin noise offset (creates variation between worlds)")]
    public float perlinNoiseOffsetRange = 100f;

    [Tooltip("Seed of the whole simulation (0 = different every time). Same seed and settings = same world.")]
    public int randomSeed = 0;

    [Header("Wood Generation")]
    [Min(0)]
    [Tooltip("Number of tiles with trees. The densest spots of the noise map get them, so every world has the same amount of forest.")]
    public int woodTileCount = 400;

    [Tooltip("Amount of wood per tree")]
    public int woodAmount = 100;

    [Header("Berries Generation")]
    [Min(0)]
    [Tooltip("Number of tiles with berry bushes, placed like the trees")]
    public int berriesTileCount = 400;

    [Tooltip("Amount of berries per bush")]
    public int berriesAmount = 100;

    [Header("Ground (looks only)")]
    [Min(0)]
    [Tooltip("Number of desert tiles, in patches where nothing grows")]
    public int desertTileCount = 350;

    [Min(0)]
    [Tooltip("Number of rocky tiles, in patches where nothing grows")]
    public int rockTileCount = 250;

    [Min(0)]
    [Tooltip("Number of water tiles. Keep 0 for now: villagers would walk on it and build on it.")]
    public int waterTileCount = 0;

    [Header("Resource Visualization")]
    [Tooltip("Minimum resource amount to display visual asset")]
    public int resourceVisualThreshold = 1;

    [Header("Resource Replenishment")]
    [Tooltip("How many times a year each tile gets a chance to grow back")]
    [Min(0.1f)]
    public float regrowthChecksPerYear = 3f;

    [Range(0f, 1f)]
    [Tooltip("Chance to grow back at each check where nothing is left around. Living neighbours make it faster. 0 = a clearing stays bare forever.")]
    public float bareLandRegrowthChance = 0.03f;

    [Tooltip("Number of tile batches for replenishment (spreads computation over time)")]
    [Min(1)]
    public int replenishmentBatchCount = 10;
  }

  [System.Serializable]
  public class BuildingsConfig
  {
    [Tooltip("The home villagers build for themselves")]
    public BuildingData house;

    [Tooltip("The heart of the village, placed once by the ruler. Free, and villagers settle around it.")]
    public BuildingData villageCenter;

    [Tooltip("What the ruler can have built, paid by the common store")]
    public List<BuildingData> publicBuildings = new List<BuildingData>();
  }

  [System.Serializable]
  public class CalendarConfig
  {
    [Min(1)]
    [Tooltip("Simulation ticks in one day")]
    public int ticksPerDay = 2400;

    [Min(1)]
    [Tooltip("Days in each of the four seasons")]
    public int daysPerSeason = 5;

    [Header("Regrowth by season")]
    [Tooltip("Multiplies the chance that a tile grows back (0 = nothing grows, 1 = normal)")]
    [Range(0f, 1f)] public float springRegrowth = 1f;
    [Range(0f, 1f)] public float summerRegrowth = 1f;
    [Range(0f, 1f)] public float autumnRegrowth = 1f;
    [Range(0f, 1f)] public float winterRegrowth = 0f;

    public float GetRegrowthMultiplier(Season season)
    {
      switch (season)
      {
        case Season.Spring: return springRegrowth;
        case Season.Summer: return summerRegrowth;
        case Season.Autumn: return autumnRegrowth;
        default: return winterRegrowth;
      }
    }
  }

  [System.Serializable]
  public class VillageConfig
  {
    [Header("Tax")]
    [Range(0f, 1f)]
    [Tooltip("Share of everything gathered that goes to the common store at the start of the game")]
    public float startingTaxRate = 0.2f;

    [Range(0f, 1f)]
    [Tooltip("Highest tax a ruler can set")]
    public float maxTaxRate = 0.5f;

    [Header("Common store")]
    [Min(0)]
    [Tooltip("Food the common store can hold without a granary. Wood is unlimited.")]
    public int foodCapacity = 500;

    [Min(0)] public int startingFood = 0;
    [Min(0)] public int startingWood = 0;

    [Header("Distribution at the start of the game")]
    [Tooltip("Who eats from the common store")]
    public DistributionRule startingFoodDistribution = DistributionRule.Nobody;

    [Tooltip("Whose fire burns wood from the common store")]
    public DistributionRule startingWoodDistribution = DistributionRule.Nobody;

    [Tooltip("A villager who finds no berries nearby counts as needy from this hunger on. " +
             "Higher than the hunger that sends them out to forage, so that they search for a while first.")]
    public float storeMealHungerThreshold = 50f;

    [Header("Villagers' own reserves")]
    [Min(0)]
    [Tooltip("In autumn, each villager puts aside food for this many days")]
    public int foodReserveDays = 5;

    [Min(0f)]
    [Tooltip("Days a villager looks for berries to put aside before giving up")]
    public float reserveSearchDays = 0.33f;

    [Min(1)]
    [Tooltip("Days before trying again after giving up")]
    public int reserveRetryDays = 2;
  }

  /// <summary>How villagers find resources. Costs are in tiles to walk.</summary>
  [System.Serializable]
  public class KnowledgeConfig
  {
    [Min(1)]
    [Tooltip("Side of a place, in tiles. Villagers see the place where they are and those around it")]
    public int placeSize = 5;

    [Min(0)]
    [Tooltip("A tile with this many berries or less is not worth a trip")]
    public int minimumBerries = 15;

    [Min(0)]
    [Tooltip("A tile with this much wood or less is not worth a trip")]
    public int minimumWood = 1;

    [Header("Sharing")]
    [Tooltip("Villagers tell those they meet what they know about the land")]
    public bool shareKnowledge = true;

    [Min(0)]
    [Tooltip("How many villagers they talk to when they come to a place")]
    public int talksPerPlace = 3;

    [Header("Choosing where to go")]
    [Tooltip("What not knowing a place costs")]
    public float unknownPlaceCost = 20f;

    [Tooltip("What each day since the last news of a full place costs")]
    public float doubtPerDay = 0.3f;

    [Tooltip("Days after which a place seen empty is worth a look again")]
    public int daysToGrowBack = 7;

    [Tooltip("What each day missing before that costs")]
    public float emptyPlaceCostPerDay = 15f;

    [Tooltip("How much the distance to home counts, compared to the distance to walk now")]
    public float homePull = 0.5f;

    [Tooltip("Random part of the choice, so that villagers spread out")]
    public float scatter = 6f;

    public int[] GetMinimumAmounts()
    {
      var amounts = new int[System.Enum.GetValues(typeof(ResourceType)).Length];
      amounts[(int)ResourceType.Berries] = minimumBerries;
      amounts[(int)ResourceType.Wood] = minimumWood;
      return amounts;
    }
  }

  [System.Serializable]
  public class SettlementConfig
  {
    [Min(1)]
    [Tooltip("Villagers look for a home site up to this many tiles from the village centre")]
    public int radius = 16;

    [Range(0, 8)]
    [Tooltip("Buildings touching a house that bother nobody")]
    public int comfortableNeighbours = 0;

    [Min(0f)]
    [Tooltip("Tiles a villager would rather walk than have one neighbour too many")]
    public float crowdingCost = 3f;

    [Min(0f)]
    [Tooltip("Tiles a villager would rather walk than build on trees or berries")]
    public float wildLandCost = 3f;

    [Min(0f)]
    [Tooltip("Randomness of the choice, in tiles. 0 gives a very regular village.")]
    public float scatter = 1.5f;
  }

  [System.Serializable]
  public class GiftConfig
  {
    [Min(0)] public int foodPerVillager = 20;
    [Min(0)] public int woodPerVillager = 25;

    [Tooltip("Loyalty each villager gains with a gift")]
    public float loyaltyGain = 5f;

    [Min(1)]
    [Tooltip("Days before the same resource can be given again")]
    public int daysBetween = 5;
  }

  [System.Serializable]
  public class FarmConfig
  {
    [Min(1)]
    [Tooltip("Villagers needed to tend the whole field")]
    public int workers = 2;

    [Min(0)]
    [Tooltip("Food a fully tended field gives to the common store over the autumn")]
    public int foodPerHarvest = 1440;

    [Min(0.1f)]
    [Tooltip("Waking days of real work each worker owes the field in spring and summer. They also eat and walk, so keep it well below the length of the two seasons.")]
    public float workDaysPerWorker = 4f;
  }

  [System.Serializable]
  public class ColdConfig
  {
    [Min(0)]
    [Tooltip("Wood a lived-in house burns over the whole winter")]
    public int heatingWoodPerWinter = 150;

    [Min(1)]
    [Tooltip("Houses burn wood every N ticks")]
    public int heatingTickInterval = 80;

    [Min(0f)]
    [Tooltip("In winter, villagers go out for wood when their pile lasts less than this many days")]
    public float lowWoodPileDays = 1.7f;

    [Tooltip("Warmth of a villager who is not cold at all. Death at 0.")]
    public float maxWarmth = 100f;

    [Min(0.1f)]
    [Tooltip("Winter days without a fire before a villager dies of cold")]
    public float daysToFreeze = 3.7f;

    [Min(0.1f)]
    [Tooltip("Days to warm up completely by the fire, or once winter is over")]
    public float daysToWarmUp = 0.7f;

    public bool IsCold(Season season) => season == Season.Winter;
  }

  [System.Serializable]
  public class LoyaltyConfig
  {
    [Range(0f, 100f)]
    [Tooltip("Loyalty of a new villager")]
    public float starting = 70f;

    [Header("Change per day")]
    [Tooltip("Gained after a day fed, warm and housed")]
    public float goodDayGain = 3f;

    [Tooltip("Hunger above which the day counts as hungry")]
    public float hungryAbove = 60f;

    [Tooltip("Lost after a hungry day")]
    public float hungryLoss = 6f;

    [Range(0f, 1f)]
    [Tooltip("Tax villagers find normal")]
    public float acceptedTaxRate = 0.2f;

    [Tooltip("Lost for each point of tax (1%) above the accepted rate")]
    public float lossPerTaxPoint = 0.15f;

    [Header("Thresholds")]
    [Range(0f, 100f)]
    [Tooltip("Below this, villagers use closed land and pay no tax")]
    public float disobeyBelow = 40f;

    [Range(0f, 100f)]
    [Tooltip("Below this, villagers leave the map for good")]
    public float leaveBelow = 20f;
  }

  [System.Serializable]
  public class SessionConfig
  {
    [Min(1)]
    [Tooltip("The game is won at the end of this year if anyone still lives in the village")]
    public int yearsToSurvive = 10;

    [Tooltip("Sandbox: the game never ends")]
    public bool endless = false;
  }

  [System.Serializable]
  public class DebugConfig
  {
    [Tooltip("Enable agent logging to console")]
    public bool enableAgentConsoleLogs = true;

    [Tooltip("Store logs to files in Assets/Logs/Runs")]
    public bool enableAgentFileLogs = true;
    [Tooltip("Enable agent state logging in brain ticks")]
    public bool enableAgentStateLogs = false;

    [Tooltip("Show the debug panels at start. F1 shows or hides them while playing.")]
    public bool showDebugPanels = false;


  }

  [System.Serializable]
  public class CameraConfig
  {
    [Tooltip("Center camera on spawn area instead of grid center at initialization")]
    public bool enableInitCameraOnSpawnArea = false;
  }
}
