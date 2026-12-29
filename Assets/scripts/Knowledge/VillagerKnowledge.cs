using System.Collections.Generic;
using UnityEngine;

/// <summary>How a villager stands with a resource they look for.</summary>
public enum SearchResult
{
  InSight, // They go to a tile they see (Agent.targetTile)
  Remembered, // They walk to a place where there should be some
  Exploring // They know of nothing, and go and see
}

/// <summary>
/// What a villager knows about the land, and how they use it to find resources. They look around when they enter a place,
/// and tell the villagers they meet there what they know. Between two places nothing is computed.
/// </summary>
public class VillagerKnowledge
{
  private const int NoPlace = -1;

  private static readonly ResourceType[] resources = (ResourceType[])System.Enum.GetValues(typeof(ResourceType));

  private readonly Agent agent;
  private readonly GameConfig.KnowledgeConfig config;
  private readonly LandMap land;
  private readonly VillagersByPlace villagers;
  private readonly int taste;

  public PlaceMemory Memory { get; }

  private int place = NoPlace;

  // The current search
  private ResourceType searched;
  private int destination = NoPlace;
  private int placeOfLastSearch = NoPlace;
  private bool isExploring;

  /// <summary>Whether the villager looks for something without knowing where it is.</summary>
  public bool IsExploring => destination != NoPlace && isExploring;

  public VillagerKnowledge(Agent agent, GameConfig.KnowledgeConfig config, LandMap land, VillagersByPlace villagers, int taste)
  {
    this.agent = agent;
    this.config = config;
    this.land = land;
    this.villagers = villagers;
    this.taste = taste;
    Memory = new PlaceMemory(land.Columns, land.Rows, land.ResourceCount);
  }

  /// <summary>Call this when the villager steps on another tile.</summary>
  public void OnTileChanged(Tile tile)
  {
    int newPlace = land.GetPlace(tile.GridPosition);
    if (newPlace == place)
      return;

    villagers.Move(agent, place, newPlace);
    place = newPlace;
    LookAround();
    if (config.shareKnowledge)
      TalkWithNeighbours();
  }

  /// <summary>Call this when the villager is gone.</summary>
  public void OnGone()
  {
    villagers.Move(agent, place, NoPlace);
    place = NoPlace;
  }

  public void StopSearching()
  {
    destination = NoPlace;
    placeOfLastSearch = NoPlace;
  }

  /// <summary>Makes the villager walk to the closest tile in sight, else to the most promising place they know.</summary>
  public SearchResult Search(ResourceType resource)
  {
    // On the way, with nothing new to see
    if (destination != NoPlace && searched == resource && placeOfLastSearch == place)
    {
      if (!agent.IsMoving)
        WalkToDestination();
      return isExploring ? SearchResult.Exploring : SearchResult.Remembered;
    }

    if (destination == NoPlace)
      LookAround(); // Others may have gathered here since the villager came
    bool isNewSearch = destination == NoPlace || searched != resource;
    searched = resource;
    placeOfLastSearch = place;

    Tile tile = IsInSight(resource) ? FindTileInSight(resource) : null;
    if ((object)tile != null)
    {
      StopSearching();
      agent.setTargetTile(tile);
      agent.moveTowardsTile(tile);
      return SearchResult.InSight;
    }

    if (isNewSearch || !IsWorthGoingOn(resource))
      ChooseDestination(resource);
    return isExploring ? SearchResult.Exploring : SearchResult.Remembered;
  }

  private void ChooseDestination(ResourceType resource)
  {
    Vector2? home = agent.HasHome() ? agent.homeBuilding.Tile.GridPosition : (Vector2?)null;
    int day = TimeManager.Instance.Calendar.Day;
    destination = PlaceChooser.Choose(Memory, land, resource, agent.gridPosition, home, day, taste, place, config);
    isExploring = destination == NoPlace || Memory.GetTiles(destination, resource) == 0;
    if (destination != NoPlace)
      WalkToDestination();
    else
      agent.stopMoving(); // The whole map is in sight, and empty
  }

  private void WalkToDestination()
  {
    Vector2 center = land.GetCenter(destination);
    agent.moveTowardsTile(GridEnvironment.Instance.GetClosestFreeTile(center));
  }

  // The destination may have come in sight, or somebody told that it is empty
  private bool IsWorthGoingOn(ResourceType resource)
  {
    if (IsNear(destination))
      return false;
    return isExploring || Memory.GetTiles(destination, resource) > 0;
  }

  private bool IsNear(int other)
  {
    return Mathf.Abs(other % land.Columns - place % land.Columns) <= 1 && Mathf.Abs(other / land.Columns - place / land.Columns) <= 1;
  }

  // The place where the villager stands, and those around it
  private void LookAround()
  {
    int day = TimeManager.Instance.Calendar.Day;
    int column = place % land.Columns, row = place / land.Columns;
    for (int y = Mathf.Max(0, row - 1); y <= row + 1 && y < land.Rows; y++)
    {
      for (int x = Mathf.Max(0, column - 1); x <= column + 1 && x < land.Columns; x++)
      {
        int seen = y * land.Columns + x;
        foreach (ResourceType resource in resources)
          Memory.Remember(seen, day, resource, CountUsable(seen, resource));
      }
    }
  }

  // Closed land is of no use to those who obey
  private int CountUsable(int seen, ResourceType resource)
  {
    int count = land.CountWorthwhile(seen, resource);
    if (count == 0 || agent.Village.Policy.ClosedTileCount == 0 || !agent.Loyalty.Obeys)
      return count;

    int usable = 0;
    foreach (Tile tile in GridEnvironment.Instance.GetTilesOfPlace(seen))
    {
      if (IsUsable(tile, resource))
        usable++;
    }
    return usable;
  }

  private bool IsUsable(Tile tile, ResourceType resource)
  {
    return land.IsWorthwhile(resource, tile.GetResourceAmount(resource)) && agent.MayUseTile(tile);
  }

  private bool IsInSight(ResourceType resource)
  {
    int column = place % land.Columns, row = place / land.Columns;
    for (int y = Mathf.Max(0, row - 1); y <= row + 1 && y < land.Rows; y++)
    {
      for (int x = Mathf.Max(0, column - 1); x <= column + 1 && x < land.Columns; x++)
      {
        if (Memory.GetTiles(y * land.Columns + x, resource) > 0)
          return true;
      }
    }
    return false;
  }

  private Tile FindTileInSight(ResourceType resource)
  {
    return GridEnvironment.Instance.FindClosestTile(agent.currentTile, land.PlaceSize * 2 - 1, tile => IsUsable(tile, resource));
  }

  private void TalkWithNeighbours()
  {
    List<Agent> neighbours = villagers.GetVillagers(place);
    int talks = 0;
    // The last ones to arrive bring the freshest news
    for (int i = neighbours.Count - 1; i >= 0 && talks < config.talksPerPlace; i--)
    {
      Agent neighbour = neighbours[i];
      if ((object)neighbour == (object)agent)
        continue;
      Memory.ShareWith(neighbour.Knowledge.Memory);
      talks++;
    }
  }
}
