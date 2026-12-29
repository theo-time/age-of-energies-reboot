using System.Collections.Generic;

/// <summary>Who is at each place of the LandMap, to know who meets whom without comparing all villagers.</summary>
public class VillagersByPlace
{
  private readonly List<Agent>[] villagers;

  public VillagersByPlace(int placeCount)
  {
    villagers = new List<Agent>[placeCount];
    for (int i = 0; i < placeCount; i++)
      villagers[i] = new List<Agent>();
  }

  /// <param name="from">Negative for somebody who arrives in the game</param>
  /// <param name="to">Negative for somebody who leaves it</param>
  public void Move(Agent agent, int from, int to)
  {
    if (from >= 0)
      villagers[from].Remove(agent);
    if (to >= 0)
      villagers[to].Add(agent);
  }

  /// <summary>In order of arrival.</summary>
  public List<Agent> GetVillagers(int place) => villagers[place];
}
