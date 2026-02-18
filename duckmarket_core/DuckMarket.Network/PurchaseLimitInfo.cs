using System;
using Newtonsoft.Json;

namespace DuckMarket.Network;

[Serializable]
public class PurchaseLimitInfo
{
	[JsonProperty("limit_per_day")]
	public int limit_per_day { get; set; }

	[JsonProperty("limit_hours")]
	public int limit_hours { get; set; }

	[JsonProperty("current_purchases")]
	public int current_purchases { get; set; }

	[JsonProperty("remaining_purchases")]
	public int remaining_purchases { get; set; }

	[JsonProperty("time_until_reset")]
	public int? time_until_reset { get; set; }

	[JsonProperty("limit_short_term")]
	public int limit_short_term { get; set; }

	[JsonProperty("limit_short_term_minutes")]
	public int limit_short_term_minutes { get; set; }

	[JsonProperty("current_purchases_short")]
	public int current_purchases_short { get; set; }

	[JsonProperty("remaining_purchases_short")]
	public int remaining_purchases_short { get; set; }

	[JsonProperty("time_until_reset_short")]
	public int? time_until_reset_short { get; set; }
}
