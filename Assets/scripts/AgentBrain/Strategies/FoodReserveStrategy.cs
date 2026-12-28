/// <summary>
/// Strategy for the FoodReserve need: gather berries for the winter.
/// </summary>
public class FoodReserveStrategy : Strategy
{
  public override string FulfilledNeedName => "FoodReserve";

  public override Task GetRootTask(Agent agent, Need fulfilledNeed)
  {
    return new StockFoodTask(agent, null, fulfilledNeed);
  }
}
