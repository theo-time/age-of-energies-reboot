using UnityEngine;

public class Agent : MonoBehaviour
{
    public int age = 0;
    public float starvation = 0f;

    public Tile homeTile;
    public Tile targetTile;

    public ResourceContainer resources = new ResourceContainer();



    private Population populationManager;

    public void Initialize(Population manager)
    {
        populationManager = manager;
    }

    void Update()
    {
        age += 1;
        starvation += 0;

        // Random walk on X/Y plane
        float moveSpeed = 0.01f;
        Vector3 randomDirection = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0).normalized;
        transform.position += randomDirection * moveSpeed;
        
        Debug.Log($"Agent {gameObject.name} - Age: {age}, Starvation: {starvation} at position {transform.position}");
        
        // Ensure the agent stays within a certain range
    transform.position = new Vector3(
            Mathf.Clamp(transform.position.x, 0, 100),
            Mathf.Clamp(transform.position.y, 0, 100),
            transform.position.z
        );


        CheckDeath();
    }

    void CheckDeath()
    {
        if (age >= 1000000 || starvation >= 100f)
        {
            Die();
        }
    }

    void Die()
    {
        if (populationManager != null)
        {
            populationManager.RemoveAgent(this);
        }

        Destroy(gameObject);
    }

    public void Reproduce()
    {
        if (populationManager != null)
        {
            populationManager.SpawnAgent(transform.position);
        }
    }
}
