using System.Collections.Generic;
using UnityEngine;

public class Population : MonoBehaviour
{

  public static Population Instance { get; private set; }

  [SerializeField] private GameConfig config;
  public GameObject agentPrefab;
  public int populationSize = 0;
  public int deadAgents = 0;

  private List<Agent> agents = new List<Agent>();

  private static int agentId = 0;

  void Awake()
  {
    if (Instance != null) Destroy(gameObject);
    else Instance = this;
  }

  void Start()
  {
    for (int i = 0; i < config.population.startingSize; i++)
    {
      Vector3 randomPosition = new Vector3(
        Random.Range(config.population.spawnAreaMin.x, config.population.spawnAreaMax.x),
        Random.Range(config.population.spawnAreaMin.y, config.population.spawnAreaMax.y),
        -3
      );
      SpawnAgent(randomPosition);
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

  public void RemoveAgent(Agent agent)
  {
    agents.Remove(agent);
    populationSize = agents.Count;
    deadAgents++;
  }

  public List<Agent> GetAgents()
  {
    return agents;
  }


}
