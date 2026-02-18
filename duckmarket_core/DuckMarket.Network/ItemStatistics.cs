using System;
using Newtonsoft.Json;

namespace DuckMarket.Network;

[Serializable]
public class ItemStatistics
{
	[JsonProperty("item_type_id")]
	public int item_type_id { get; set; }

	[JsonProperty("active_listings")]
	public int active_listings { get; set; }

	[JsonProperty("min_price")]
	public decimal? min_price { get; set; }

	[JsonProperty("max_price")]
	public decimal? max_price { get; set; }

	[JsonProperty("avg_price")]
	public decimal? avg_price { get; set; }

	[JsonProperty("durability")]
	public float durability { get; set; }

	[JsonProperty("base_market_price")]
	public decimal? base_market_price { get; set; }

	[JsonProperty("market_price")]
	public decimal? market_price { get; set; }

	[JsonProperty("is_dynamic_pricing_active")]
	public bool is_dynamic_pricing_active { get; set; }

	public long? highest_price
	{
		get
		{
			if (!max_price.HasValue)
			{
				return null;
			}
			return (long)max_price.Value;
		}
	}

	public long? lowest_price
	{
		get
		{
			if (!min_price.HasValue)
			{
				return null;
			}
			return (long)min_price.Value;
		}
	}

	public long? average_price
	{
		get
		{
			if (!avg_price.HasValue)
			{
				return null;
			}
			return (long)avg_price.Value;
		}
	}

	public int listing_count => active_listings;
}
