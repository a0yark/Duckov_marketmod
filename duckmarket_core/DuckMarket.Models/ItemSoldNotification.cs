using System;

namespace DuckMarket.Models;

[Serializable]
public class ItemSoldNotification
{
	public int NotificationId { get; set; }

	public int PurchaseId { get; set; }

	public int ItemTypeId { get; set; }

	public string ItemName { get; set; } = "";

	public int Quantity { get; set; }

	public long PricePerUnit { get; set; }

	public long TotalPrice { get; set; }

	public string BuyerUsername { get; set; } = "";

	public DateTime Timestamp { get; set; } = DateTime.Now;

	public bool IsProcessed { get; set; }

	public bool IsAcknowledged { get; set; }
}
