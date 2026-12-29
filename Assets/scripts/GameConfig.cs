using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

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

  [System.Serializable]
  public class AgentConfig
  {
    [Header("Movement")]
    [Tooltip("Agent movement speed in units per tick")]
    public float moveSpeed = 0.03f;

    [Header("Building")]
    [Tooltip("Construction progress per tick")]
    public float buildingSpeed = 0.0005f;

    [Header("Life Cycle")]
    [FormerlySerializedAs("starvationRate")]
    [Tooltip("Hunger increase per tick")]
    public float hungerIncreasePerTick = 0.01f;

    [Tooltip("Starting hunger level (randomized ±20% at spawn)")]
    public float startingHunger = 30f;

    [Tooltip("Energy decrease per tick")]
    public float energyDecreasePerTick = 0.005f;

    [Tooltip("Starting energy level (randomized ±20% at spawn)")]
    public float startingEnergy = 80f;

    [FormerlySerializedAs("reproductionRate")]
    [Tooltip("Probability of reproduction per tick (0.001 = 0.1% chance per tick)")]
    public float reproductionProbability = 0.001f;

    [Tooltip("Hunger level above which reproduction is suppressed")]
    public float reproductionHungerThreshold = 60f;

    [Header("Performance")]
    [Min(1)]
    [Tooltip("Agent brain updates every N simulation ticks (higher = better performance, lower responsiveness)")]
    public int brainTickRate = 5;

    [Tooltip("Age at which agent dies naturally")]
    public int naturalDeathAge = 1000000;

    [Header("Needs Thresholds")]
    [Tooltip("Hunger level that triggers urgent need")]
    public float hungerThreshold = 70f;

    [Tooltip("Maximum hunger before death")]
    public float maxHunger = 100f;

    [Tooltip("Energy level below which rest is needed")]
    public float energyThreshold = 30f;

    [Min(0f)]
    [Tooltip("Days of food a villager takes along when leaving the bushes after a meal")]
    public float provisionDays = 5f;

    [Tooltip("Hunger from which a villager looks for food even when exhausted")]
    public float starvingHunger = 60f;

    [Tooltip("Energy a villager wants to have left once back home. Below, rest comes before a meal")]
    public float exhaustedEnergy = 10f;

    [Tooltip("Maximum energy")]
    public float maxEnergy = 100f;

    [Tooltip("Energy restored per tick while resting outside")]
    public float energyRestorePerTickOutside = 0.2f;

    [Tooltip("Energy restored per tick while resting inside home")]
    public float energyRestorePerTickInHome = 0.8f;

    [Tooltip("Enable agents dying from hunger")]
    public bool enableDie = true;

    [Tooltip("Enable agents reproducing")]
    public bool enableReproduce = true;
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

    [Header("Resource Visualization")]
    [Tooltip("Minimum resource amount to display visual asset")]
    public int resourceVisualThreshold = 1;

    [Header("Resource Replenishment")]
    [Tooltip("How often to run the replenishment check (in ticks)")]
    [Min(1)]
    public int replenishmentTickInterval = 200;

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
    public int ticksPerDay = 300;

    [Min(1)]
    [Tooltip("Days in each of the four seasons")]
    public int daysPerSeason = 15;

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
    public int foodReserveDays = 15;

    [Min(0f)]
    [Tooltip("Days a villager looks for berries to put aside before giving up")]
    public float reserveSearchDays = 1f;

    [Min(1)]
    [Tooltip("Days before trying again after giving up")]
    public int reserveRetryDays = 5;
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
    public float doubtPerDay = 0.1f;

    [Tooltip("Days after which a place seen empty is worth a look again")]
    public int daysToGrowBack = 20;

    [Tooltip("What each day missing before that costs")]
    public float emptyPlaceCostPerDay = 5f;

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
    public int radius = 12;

    [Range(0, 8)]
    [Tooltip("Built tiles around a house that bother nobody")]
    public int comfortableNeighbours = 2;

    [Min(0f)]
    [Tooltip("Tiles a villager would rather walk than have one neighbour too many")]
    public float crowdingCost = 2f;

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
    public int daysBetween = 15;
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
    [Tooltip("Days of real work each worker owes the field in spring and summer. They also eat, sleep and walk, so keep it well below the length of the two seasons.")]
    public float workDaysPerWorker = 12f;
  }

  [System.Serializable]
  public class ColdConfig
  {
    [Min(0)]
    [Tooltip("Wood a lived-in house burns over the whole winter")]
    public int heatingWoodPerWinter = 150;

    [Min(1)]
    [Tooltip("Houses burn wood every N ticks")]
    public int heatingTickInterval = 30;

    [Min(0f)]
    [Tooltip("In winter, villagers go out for wood when their pile lasts less than this many days")]
    public float lowWoodPileDays = 5f;

    [Tooltip("Warmth of a villager who is not cold at all. Death at 0.")]
    public float maxWarmth = 100f;

    [Min(0.1f)]
    [Tooltip("Winter days without a fire before a villager dies of cold")]
    public float daysToFreeze = 11f;

    [Min(0.1f)]
    [Tooltip("Days to warm up completely by the fire, or once winter is over")]
    public float daysToWarmUp = 2f;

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
    public float goodDayGain = 1f;

    [Tooltip("Hunger above which the day counts as hungry")]
    public float hungryAbove = 60f;

    [Tooltip("Lost after a hungry day")]
    public float hungryLoss = 2f;

    [Range(0f, 1f)]
    [Tooltip("Tax villagers find normal")]
    public float acceptedTaxRate = 0.2f;

    [Tooltip("Lost for each point of tax (1%) above the accepted rate")]
    public float lossPerTaxPoint = 0.05f;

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
