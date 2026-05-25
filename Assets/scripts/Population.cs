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
  public Dictionary<string, int> causesOfDeathCount = new Dictionary<string, int>();

  private List<Agent> agents = new List<Agent>();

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

  public void SpawnAgent(Vector3 position)
  {
    GameObject newAgentObj = Instantiate(agentPrefab, position, Quaternion.identity);
    Agent newAgent = newAgentObj.GetComponent<Agent>();
    newAgent.Initialize(this, agentId, config);
    agents.Add(newAgent);
    populationSize = agents.Count;
    agentId++;
  }

  public void RemoveAgent(Agent agent, string causeOfDeath = "Unknown")
  {
    agents.Remove(agent);
    populationSize = agents.Count;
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
  }

  public List<Agent> GetAgents()
  {
    return agents;
  }


}
