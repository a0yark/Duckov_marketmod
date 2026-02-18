using System;
using System.Globalization;
using DuckMarket.Core;
using Newtonsoft.Json;

namespace DuckMarket.Network;

[Serializable]
public class Listing
{
	[JsonProperty("listing_id")]
	public int id { get; set; }

	[JsonProperty("user_id")]
	public int user_id { get; set; }

	[JsonProperty("item_type_id")]
	public int item_type_id { get; set; }

	[JsonProperty("item_name")]
	public string? item_name { get; set; }

	[JsonProperty("quantity")]
	public int quantity { get; set; }

	[JsonProperty("price_per_unit")]
	public long price { get; set; }

	[JsonProperty("durability")]
	public float? durability { get; set; }

	[JsonProperty("durability_loss")]
	public float? durability_loss { get; set; }

	[JsonProperty("seller_username")]
	public string? seller_name { get; set; }

	[JsonProperty("seller_steam_id")]
	public string? seller_steam_id { get; set; }

	[JsonProperty("created_at")]
	public string? created_at { get; set; }

	[JsonProperty("expires_at")]
	public string? expires_at { get; set; }

	public int remaining_seconds
	{
		get
		{
			if (string.IsNullOrEmpty(expires_at))
			{
				return 0;
			}
			try
			{
				if (DateTime.TryParse(expires_at, null, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var result))
				{
					return Math.Max(0, (int)(result - DateTime.UtcNow).TotalSeconds);
				}
				if (DateTime.TryParse(expires_at.TrimEnd('Z'), out result))
				{
					result = DateTime.SpecifyKind(result, DateTimeKind.Utc);
					return Math.Max(0, (int)(result - DateTime.UtcNow).TotalSeconds);
				}
			}
			catch (Exception ex)
			{
				Logger.Error("[Listing] Failed to parse expires_at: " + expires_at + ", Error: " + ex.Message);
			}
			return 0;
		}
	}

	public string GetFormattedRemainingTime()
	{
		int remainingSeconds = remaining_seconds;
		if (remainingSeconds <= 0)
		{
			return LocalizationStrings.GetExpiredText();
		}
		if (remainingSeconds < 60)
		{
			return LocalizationStrings.GetSecondsText(remainingSeconds);
		}
		if (remainingSeconds < 3600)
		{
			return LocalizationStrings.GetMinutesText(remainingSeconds / 60);
		}
		int hours = remainingSeconds / 3600;
		int minutes = remainingSeconds % 3600 / 60;
		if (minutes > 0)
		{
			return LocalizationStrings.GetHoursAndMinutesText(hours, minutes);
		}
		return LocalizationStrings.GetHoursText(hours);
	}
}
