using System;
using Newtonsoft.Json;

namespace DuckMarket.Models;

[Serializable]
public class PurchaseOrdersData
{
	[JsonProperty("total")]
	public int Total { get; set; }

	[JsonProperty("orders")]
	public PurchaseOrder[] Orders { get; set; } = Array.Empty<PurchaseOrder>();
}
