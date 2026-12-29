/// <summary>
/// The order in which a villager looks after their needs, most urgent first. Insert new needs at their place.
/// </summary>
public enum NeedPriority
{
  Departure, // Nothing matters any more to somebody who has decided to go
  Starvation, // Hunger and tiredness come twice: once when they become dangerous, once in time
  Exhaustion,
  Hunger,
  Rest,
  Warmth,
  Shelter,
  FoodReserve,
  Job, // A commitment, so before the works anyone can do
  PublicWork
}
