using System;
using Newtonsoft.Json;

namespace DuckMarket.Network;

[Serializable]
public class WebSocketMessage
{
	[JsonProperty("type")]
	public string? type { get; set; }

	[JsonProperty("message")]
	public string? message { get; set; }

	[JsonProperty("timestamp")]
	public string? timestamp { get; set; }

	[JsonProperty("notification_id")]
	public int? notification_id { get; set; }

	[JsonProperty("purchase_id")]
	public int? purchase_id { get; set; }

	[JsonProperty("item_name")]
	public string? item_name { get; set; }

	[JsonProperty("item_type_id")]
	public int? item_type_id { get; set; }

	[JsonProperty("quantity")]
	public int? quantity { get; set; }

	[JsonProperty("price_per_unit")]
	public long? price_per_unit { get; set; }

	[JsonProperty("total_price")]
	public long? total_price { get; set; }

	[JsonProperty("buyer_id")]
	public int? buyer_id { get; set; }

	[JsonProperty("buyer_username")]
	public string? buyer_username { get; set; }

	[JsonProperty("durability")]
	public float? durability { get; set; }

	[JsonProperty("max_durability")]
	public float? max_durability { get; set; }

	[JsonProperty("durability_loss")]
	public float? durability_loss { get; set; }

	[JsonProperty("order_id")]
	public int? order_id { get; set; }

	[JsonProperty("quantity_fulfilled")]
	public int? quantity_fulfilled { get; set; }

	[JsonProperty("order_status")]
	public string? order_status { get; set; }

	[JsonProperty("remaining_quantity")]
	public int? remaining_quantity { get; set; }

	[JsonProperty("seller_id")]
	public int? seller_id { get; set; }

	[JsonProperty("seller_name")]
	public string? seller_name { get; set; }

	[JsonProperty("revenue")]
	public long? revenue { get; set; }

	[JsonProperty("tax_paid")]
	public long? tax_paid { get; set; }

	[JsonProperty("request_id")]
	public string? request_id { get; set; }

	[JsonProperty("steam_id")]
	public string? steam_id { get; set; }

	[JsonProperty("ticket")]
	public string? ticket { get; set; }
}
