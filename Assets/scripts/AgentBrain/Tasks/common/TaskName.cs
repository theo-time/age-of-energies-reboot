/// <summary>
/// Enum defining all possible task types in the game.
/// </summary>
public enum TaskName
{
  // Basic movement tasks
  MoveToTile,
  MoveToHomePosition,
  MoveToHome,

  // Resource gathering tasks
  Forage,
  ForageBerries,
  StockFood,
  ChopWood,
  GatherHeatingWood,

  // Rest and recovery tasks
  Rest,
  EnterHome,
  ExitHome,
  PerformRest,

  // Building tasks
  ChooseHomePosition,
  SetConstructionSite,
  ConstructBuilding,
  BuildHouse,
  SetHome,
  ClaimAbandonedHome,

  // Village tasks
  WorkAtWorkplace,
  LeaveMap
}
