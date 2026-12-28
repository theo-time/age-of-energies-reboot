using UnityEngine;

/// <summary>
/// A village: its policy, its common store, and the orders a ruler can give it.
/// Villagers reach theirs through Agent.Village, never through Instance, so that a map can hold several later.
/// </summary>
[DefaultExecutionOrder(-10)]
public class Village : MonoBehaviour
{
  [SerializeField] private GameConfig config;

  public static Village Instance { get; private set; }

  private VillagePolicy policy;
  public IVillagePolicy Policy => policy;
  public CommonStore Store { get; private set; }
  public Production Production { get; } = new Production();
  public PublicWorks Works { get; private set; }
  public VillageOrders Orders { get; private set; }

  void Awake()
  {
    if (Instance != null && Instance != this)
    {
      Destroy(gameObject);
      return;
    }
    Instance = this;

    Store = new CommonStore();
    Store.SetCapacity(ResourceType.Berries, config.village.foodCapacity);
    Store.Deposit(ResourceType.Berries, config.village.startingFood);
    Store.Deposit(ResourceType.Wood, config.village.startingWood);

    policy = new VillagePolicy();
    Works = new PublicWorks(Store, Production);
    Orders = new VillageOrders(policy, Works, config);
    Orders.SetTaxRate(config.village.startingTaxRate);
  }
}
