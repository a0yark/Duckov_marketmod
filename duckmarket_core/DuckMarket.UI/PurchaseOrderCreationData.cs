using ItemStatsSystem;

namespace DuckMarket.UI;

public class PurchaseOrderCreationData
{
	public Item Item { get; set; }

	public int ItemTypeId { get; set; }

	public string ItemName { get; set; }

	public int Quantity { get; set; }

	public int PricePerUnit { get; set; }

	public float DurabilityRequirement { get; set; }

	public int TotalCost { get; set; }

	public int TaxFee { get; set; }

	public int FrozenAmount { get; set; }
}
