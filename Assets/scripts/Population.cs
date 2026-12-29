using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(100)]
public class Population : MonoBehaviour
{

  public static Population Instance { get; private set; }

  [SerializeField] private GameConfig config;
  [SerializeField] private GameObject agentPrefab;
  public int populationSize = 0;
  public int deadAgents = 0;
  public int departedAgents = 0;
  public int births = 0;
  public int collapses = 0;

  // For whoever tells or records the story of the village
  public event System.Action<Agent> Born;
  public event System.Action<Agent, string> Died; // With the cause of death
  public event System.Action<Agent> Departed;
  public event System.Action<Agent> Collapsed; // Out of energy, but alive
  public Dictionary<string, int> causesOfDeathCount = new Dictionary<string, int>();

  private List<Agent> agents = new List<Agent>();

  /// <summary>Who is where. Available once the map is generated.</summary>
  public VillagersByPlace VillagersByPlace { get; private set; }

  private static int agentId = 0;

  void Awake()
  {
    if (Instance != null) Destroy(gameObject);
    else Instance = this;

    // Reset agent ID counter for each play session
    agentId = 0;

    // Initialize causes of death dictionary
    causesOfDeathCount.Clear();

    // Load agent prefab from Resources if not assigned in Inspector
    if (agentPrefab == null)
    {
      agentPrefab = Resources.Load<GameObject>("Prefabs/Blob");
      if (agentPrefab == null)
      {
        Debug.LogError("Failed to load agent prefab from Resources/Prefabs/Blob. Make sure Blob.prefab exists in Assets/Resources/Prefabs/");
      }
    }
  }

  void Start()
  {
    VillagersByPlace = new VillagersByPlace(GridEnvironment.Instance.Land.PlaceCount);
    for (int i = 0; i < config.population.startingSize; i++)
    {
      // Spawn in grid space, then project to isometric
      Vector2 randomGridPos = new Vector2(
        Random.Range(config.population.spawnAreaMin.x, config.population.spawnAreaMax.x),
        Random.Range(config.population.spawnAreaMin.y, config.population.spawnAreaMax.y)
      );
      Vector2 isoPos = IsometricUtils.GridToIso(randomGridPos);
      Vector3 spawnPosition = new Vector3(isoPos.x, isoPos.y, -3);
      SpawnAgent(spawnPosition);
    }
  }

  /// <summary>A villager is born in the village, unlike the first ones who only appear.</summary>
  public void RecordBirth(Vector3 position)
  {
    births++;
    Born?.Invoke(SpawnAgent(position));
  }

  public Agent SpawnAgent(Vector3 position)
  {
    GameObject newAgentObj = Instantiate(agentPrefab, position, Quaternion.identity);
    Agent newAgent = newAgentObj.GetComponent<Agent>();
    newAgent.Initialize(this, agentId, config);
    agents.Add(newAgent);
    populationSize = agents.Count;
    agentId++;
    return newAgent;
  }

  /// <summary>An agent has left the map alive.</summary>
  public void RecordDeparture(Agent agent)
  {
    Remove(agent);
    departedAgents++;
    Departed?.Invoke(agent);
  }

  public void RecordCollapse(Agent agent)
  {
    collapses++;
    Collapsed?.Invoke(agent);
  }

  private void Remove(Agent agent)
  {
    agents.Remove(agent);
    populationSize = agents.Count;
  }

  public void RecordDeath(Agent agent, string causeOfDeath)
  {
    Remove(agent);
    deadAgents++;

    // Track cause of death
    if (causesOfDeathCount.ContainsKey(causeOfDeath))
    {
      causesOfDeathCount[causeOfDeath]++;
    }
    else
    {
      causesOfDeathCount[causeOfDeath] = 1;
    }
    Died?.Invoke(agent, causeOfDeath);
  }

  /// <summary>Average loyalty of the villagers, 0 when nobody is left.</summary>
  public float GetAverageLoyalty()
  {
    float total = 0f;
    foreach (Agent agent in agents)
      total += agent.Loyalty.Value;
    return agents.Count > 0 ? total / agents.Count : 0f;
  }

  public List<Agent> GetAgents()
  {
    return agents;
  }


}
