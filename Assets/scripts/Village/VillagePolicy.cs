/// <summary>
/// The policy data of one village. Only VillageOrders writes to it.
/// </summary>
public class VillagePolicy : IVillagePolicy
{
  public float TaxRate { get; set; }
}
