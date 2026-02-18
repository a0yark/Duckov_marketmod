using System;
using Newtonsoft.Json;

namespace DuckMarket.Network;

[Serializable]
public class PendingReturnItem
{
	[JsonProperty("item_type_id")]
	public int item_type_id { get; set; }

	[JsonProperty("item_name")]
	public string item_name { get; set; }

	[JsonProperty("quantity")]
	public int quantity { get; set; }

	[JsonProperty("durability")]
	public float? durability { get; set; }

	[JsonProperty("max_durability")]
	public float? max_durability { get; set; }

	[JsonProperty("durability_loss")]
	public float? durability_loss { get; set; }
}
