/// <summary>
/// Enum defining all possible task types in the game.
/// </summary>
public enum TaskName
{
  // Basic movement tasks
  MoveToTile,
  MoveToHomePosition,

  // Resource gathering tasks
  Forage,
  ForageBerries,
  ChopWood,

  // Building tasks
  ChooseHomePosition,
  SetConstructionSite,
  ConstructBuilding,
  BuildHouse,
  SetHome,
  ClaimAbandonedHome
}
