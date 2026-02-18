using System;
using System.Globalization;
using Newtonsoft.Json;

namespace DuckMarket.Models;

[Serializable]
public class PurchaseOrder
{
	[JsonProperty("order_id")]
	public int OrderId { get; set; }

	[JsonProperty("user_id")]
	public int UserId { get; set; }

	[JsonProperty("buyer_username")]
	public string BuyerName { get; set; } = "";

	[JsonProperty("item_type_id")]
	public int ItemTypeId { get; set; }

	[JsonProperty("item_name")]
	public string ItemName { get; set; } = "";

	[JsonProperty("quantity")]
	public int Quantity { get; set; }

	[JsonProperty("fulfilled_quantity")]
	public int FulfilledQuantity { get; set; }

	[JsonProperty("price_per_unit")]
	public long PricePerUnit { get; set; }

	[JsonProperty("min_durability")]
	public float? MinDurability { get; set; }

	[JsonProperty("frozen_amount")]
	public long FrozenAmount { get; set; }

	[JsonProperty("tax_paid")]
	public long TaxPaid { get; set; }

	[JsonProperty("status")]
	public string Status { get; set; } = "pending";

	[JsonProperty("created_at")]
	public string CreatedAt { get; set; } = "";

	[JsonProperty("expires_at")]
	public string ExpiresAt { get; set; } = "";

	[JsonProperty("save_slot")]
	public int SaveSlot { get; set; }

	public int RemainingQuantity => Math.Max(0, Quantity - FulfilledQuantity);

	public float FulfillmentPercent
	{
		get
		{
			if (Quantity <= 0)
			{
				return 0f;
			}
			return (float)FulfilledQuantity / (float)Quantity * 100f;
		}
	}

	public int RemainingSeconds
	{
		get
		{
			if (string.IsNullOrEmpty(ExpiresAt))
			{
				return 0;
			}
			try
			{
				if (DateTime.TryParse(ExpiresAt, null, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var result))
				{
					return Math.Max(0, (int)(result - DateTime.UtcNow).TotalSeconds);
				}
				if (DateTime.TryParse(ExpiresAt.TrimEnd('Z'), out result))
				{
					result = DateTime.SpecifyKind(result, DateTimeKind.Utc);
					return Math.Max(0, (int)(result - DateTime.UtcNow).TotalSeconds);
				}
			}
			catch (Exception ex)
			{
				Logger.Error("[PurchaseOrder] Failed to parse expires_at: " + ExpiresAt + ", Error: " + ex.Message);
			}
			return 0;
		}
	}

	public bool CanFulfill
	{
		get
		{
			if ((Status == "pending" || Status == "partial") && RemainingQuantity > 0)
			{
				return RemainingSeconds > 0;
			}
			return false;
		}
	}

	public string GetFormattedRemainingTime()
	{
		int remainingSeconds = RemainingSeconds;
		if (remainingSeconds <= 0)
		{
			return "已过期";
		}
		if (remainingSeconds < 60)
		{
			return string.Format("{0}秒", remainingSeconds);
		}
		if (remainingSeconds < 3600)
		{
			int minutes = remainingSeconds / 60;
			return string.Format("{0}分钟", minutes);
		}
		int totalHours = remainingSeconds / 3600;
		if (totalHours < 24)
		{
			int remainingMinutes = remainingSeconds % 3600 / 60;
			if (remainingMinutes <= 0)
			{
				return string.Format("{0}小时", totalHours);
			}
			return string.Format("{0}小时{1}分钟", totalHours, remainingMinutes);
		}
		int totalDays = totalHours / 24;
		int remainingHours = totalHours % 24;
		if (remainingHours <= 0)
		{
			return string.Format("{0}天", totalDays);
		}
		return string.Format("{0}天{1}小时", totalDays, remainingHours);
	}

	public string GetStatusDisplay()
	{
		string statusKey = Status?.ToLower();
		return statusKey switch
		{
			"pending" => "待供货",
			"partial" => string.Format("部分完成 ({0:F0}%)", FulfillmentPercent),
			"completed" => "已完成",
			"cancelled" => "已取消",
			"expired" => "已过期",
			_ => "未知",
		};
	}

	public bool IsMine(int currentUserId)
	{
		return UserId == currentUserId;
	}
}
