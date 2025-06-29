using System.Collections.Generic;
using UnityEngine;

public class Population : MonoBehaviour
{
    public GameObject agentPrefab;
    public int populationSize = 0;

    private List<Agent> agents = new List<Agent>();

    void Start()
    {
        for (int i = 0; i < 5; i++)
        {
            Vector3 randomPosition = new Vector3(Random.Range(0, 5), Random.Range(0, 10), -3);
            SpawnAgent(randomPosition);
        }
    }

    public void SpawnAgent(Vector3 position)
    {
        GameObject newAgentObj = Instantiate(agentPrefab, position, Quaternion.identity);
        Agent newAgent = newAgentObj.GetComponent<Agent>();
        newAgent.Initialize(this);
        agents.Add(newAgent);
        populationSize = agents.Count;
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
