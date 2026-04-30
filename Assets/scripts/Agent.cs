using UnityEngine;
using System.Collections.Generic; // Needed for List

public class Agent : MonoBehaviour
{
  public int age = 0;
  public float hunger = 0f;

  public float buildingSpeed = 0.0005f;

  public Tile homeTile;
  public Tile targetHomeTile;
  public Tile targetTile;
  public Tile currentTile;

  public ResourceContainer resources = new ResourceContainer();
  public GridEnvironment GridEnvironment;
  private Vector2 direction = new Vector2(0, 0);
  public float moveSpeed = 0.03f; // Adjust speed as needed
  private Population populationManager;

  // Brain
  public Strategy currentStrategy;
  private Task currentTask;

  public void Initialize(Population manager, int id)
  {
    populationManager = manager;
    gameObject.name = "Agent_" + id;
  }

  void Start()
  {
    // Choisir une stratégie initiale
    currentStrategy = new SedentaryStrategy();
    currentTask = currentStrategy.GetRootTask(this);
  }

  void Update()
  {
    // Life logic 
    age += 1;
    hunger += 0;

    // Reproduce each 1000 ticks
    if (age % 1000 == 0)
    {
      Reproduce();
    }

    // Brain logic
    if (currentTask != null)
    {
      if (currentTask.IsComplete())
      {
        // currentTask = currentStrategy.GetRootTask(this); // recommencer
        // Agent Stop Moving
        direction = new Vector2(0, 0);
      }
      else
      {
        currentTask.Execute(); // avance dans les sous-tâches
      }
    }

    // Movement logic
    transform.position += new Vector3(direction.x, direction.y, 0) * moveSpeed;
    currentTile = GridEnvironment.Instance.GetTileAtPixelPos(new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.y)));

    // Debug.Log($"Agent is at position {transform.position} on tile {currentTile?.name ?? "null"} and target tile {targetHomeTile?.name ?? "null"}");

    // Ensure the agent stays within a certain range
    transform.position = new Vector3(
          Mathf.Clamp(transform.position.x, 0, 100),
          Mathf.Clamp(transform.position.y, 0, 100),
          transform.position.z
      );


    CheckDeath();
  }

  public void ChooseHomePosition()
  {
    Debug.LogWarning("<" + gameObject.name + ">: choosing a home position.");
    List<Tile> availableTiles = GridEnvironment.Instance.GetAvailableTilesForHome(this);

    if (availableTiles == null || availableTiles.Count == 0)
      return;

    // Choisir une tile aléatoire dans les tile disponibles à proximité (par exemple, dans un rayon de 5 tiles)
    List<Tile> nearbyTiles = new List<Tile>();
    foreach (Tile tile in availableTiles)
    {
      if (Vector2.Distance(tile.WorldPosition, transform.position) <= 10f) // Adjust the radius as needed
      {
        nearbyTiles.Add(tile);
      }
    }
    if (nearbyTiles.Count == 0)
    {
      Debug.LogWarning("No nearby tiles found for agent " + gameObject.name);
      return;
    }
    Tile chosenTile = nearbyTiles[Random.Range(0, nearbyTiles.Count)];


    // Assigner et marquer
    targetHomeTile = chosenTile;
    chosenTile.isTarget = true;

    Debug.Log($"<{gameObject.name}>: a choisi la tile {chosenTile.name} comme objectif.");
  }

  public void moveTowardsTile(Tile target)
  {
    if (target == null) return;

    Vector2 targetPosition = target.WorldPosition;
    Vector2 currentPosition = transform.position;

    direction = (targetPosition - currentPosition).normalized; // Normalized direction vector
  }

  public Tile findResource(string resourceName)
  {
    List<Tile> neighboringTiles = GridEnvironment.Instance.GetNeighboringTiles(currentTile, 4);
    List<Tile> tilesWithResource = new List<Tile>();

    // Debug.Log($"neighboringTiles count: {neighboringTiles.Count}");
    foreach (Tile tile in neighboringTiles)
    {
      tile.isConsidered = true; // Marquer la tile comme considérée
      if (tile.Resources.GetAmount(resourceName) > 0)
      {
        // Debug.Log($"Tile {tile.name} has resource {resourceName} with amount: {tile.Resources.GetAmount(resourceName)}");
        tilesWithResource.Add(tile);
      }
    }
    // Debug.Log($"tilesWithResource count: {tilesWithResource.Count}");

    if (tilesWithResource == null || tilesWithResource.Count == 0)
      return null;

    // Choisir une tile aléatoire avec la ressource
    Tile chosenTile = tilesWithResource[Random.Range(0, tilesWithResource.Count)];
    targetTile = chosenTile;
    // chosenTile.isTarget = true;

    Debug.Log($"Agent {gameObject.name} a trouvé la ressource {resourceName} sur la tile {chosenTile.name}.");
    return chosenTile;
  }

  void CheckDeath()
  {
    if (age >= 1000000 || hunger >= 100f)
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

  public void stopMoving()
  {
    direction = Vector2.zero; // Stop movement
  }

  public bool IsOnTile(Tile tile)
  {
    if (tile == null) return false;
    return currentTile != null && currentTile.GridPosition == tile.GridPosition;
  }

  public void Reproduce()
  {
    if (populationManager != null)
    {
      populationManager.SpawnAgent(transform.position);
    }
  }

  public float GetBuildingSpeed()
  {
    return buildingSpeed;
  }

}
