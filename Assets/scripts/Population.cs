using System.Collections.Generic;
using UnityEngine;

public class Population : MonoBehaviour
{

  public static Population Instance { get; private set; }
  public GameObject agentPrefab;
  public int populationSize = 0;

  private List<Agent> agents = new List<Agent>();

  private static int agentId = 0;

  void Awake()
  {
    if (Instance != null) Destroy(gameObject);
    else Instance = this;
  }

  void Start()
  {
    for (int i = 0; i < 1; i++)
    {
      Vector3 randomPosition = new Vector3(Random.Range(0, 30), Random.Range(0, 30), -3);
      SpawnAgent(randomPosition);
    }
  }

  public void SpawnAgent(Vector3 position)
  {
    GameObject newAgentObj = Instantiate(agentPrefab, position, Quaternion.identity);
    Agent newAgent = newAgentObj.GetComponent<Agent>();
    newAgent.Initialize(this, agentId);
    agents.Add(newAgent);
    populationSize = agents.Count;
    agentId++;
  }

  public void RemoveAgent(Agent agent)
  {
    agents.Remove(agent);
    populationSize = agents.Count;
  }

  public List<Agent> GetAgents()
  {
    return agents;
  }


}
