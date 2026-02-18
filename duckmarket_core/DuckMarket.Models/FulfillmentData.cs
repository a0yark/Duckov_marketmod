using System;
using Newtonsoft.Json;

namespace DuckMarket.Models;

[Serializable]
public class FulfillmentData
{
	[JsonProperty("item_type_id")]
	public int ItemTypeId { get; set; }

	[JsonProperty("item_name")]
	public string ItemName { get; set; } = "";

	[JsonProperty("quantity")]
	public int Quantity { get; set; }

	[JsonProperty("price_per_unit")]
	public long PricePerUnit { get; set; }

	[JsonProperty("total_payment")]
	public long TotalPayment { get; set; }

	[JsonProperty("durability")]
	public float? Durability { get; set; }

	[JsonProperty("durability_loss")]
	public float? DurabilityLoss { get; set; }

	[JsonProperty("supplier_id")]
	public int SupplierId { get; set; }

	[JsonProperty("supplier_name")]
	public string SupplierName { get; set; } = "";
}
