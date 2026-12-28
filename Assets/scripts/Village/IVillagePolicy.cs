/// <summary>
/// The rules a village currently lives under, as its villagers see them: read-only, and with no trace of
/// who decided them (the player, an AI, or nobody in a sandbox). Rulers change them through VillageOrders.
/// </summary>
public interface IVillagePolicy
{
  /// <summary>Share of everything gathered that goes to the common store, 0 to 1.</summary>
  float TaxRate { get; }
}
