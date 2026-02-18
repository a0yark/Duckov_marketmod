using System;
using System.Reflection;
using Cysharp.Threading.Tasks;
using DuckMarket.Core;
using DuckMarket.Models;
using DuckMarket.Network;
using DuckMarket.Patches;
using Duckov.Economy;
using Duckov.UI;
using ItemStatsSystem;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Services;

public static class NotificationService
{
	private static bool _durationExtended;

	private static void ExtendNotificationDuration()
	{
		if (_durationExtended)
		{
			return;
		}
		try
		{
			NotificationText notificationText = UnityEngine.Object.FindObjectOfType<NotificationText>();
			if (notificationText != null)
			{
				Type typeFromHandle = typeof(NotificationText);
				FieldInfo field = typeFromHandle.GetField("duration", BindingFlags.Instance | BindingFlags.NonPublic);
				if (field != null)
				{
					field.SetValue(notificationText, 3f);
					Logger.Info("[NotificationService] Extended notification duration to 3.0s");
				}
				FieldInfo field2 = typeFromHandle.GetField("durationIfPending", BindingFlags.Instance | BindingFlags.NonPublic);
				if (field2 != null)
				{
					field2.SetValue(notificationText, 2f);
					Logger.Info("[NotificationService] Extended durationIfPending to 2.0s");
				}
				_durationExtended = true;
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationService] Failed to extend notification duration: {0}", arg));
		}
	}

	public static void ShowNotification(string message, bool playSound = true, NotificationStyleCustomizer.NotificationType type = NotificationStyleCustomizer.NotificationType.Success)
	{
		if (!DuckMarketSettings.EnableNotifications)
		{
			Logger.Verbose("[NotificationService] Notifications disabled in settings, skipping notification");
			return;
		}
		ExtendNotificationDuration();
		if (playSound && DuckMarketSettings.NotificationSound)
		{
			SoundManager.PlaySoldSound();
		}
		NotificationStyleCustomizer.ShowNotification(message, type);
	}

	[Obsolete("Use ShowNotification(string, bool, NotificationType) instead")]
	public static void ShowNotification(string message, bool playSound, bool isSuccess)
	{
		ShowNotification(message, playSound, (!isSuccess) ? NotificationStyleCustomizer.NotificationType.Error : NotificationStyleCustomizer.NotificationType.Success);
	}

	public static void HandleItemSoldNotification(WebSocketMessage message)
	{
		ItemSoldNotification itemSoldNotification = new ItemSoldNotification
		{
			NotificationId = message.notification_id.GetValueOrDefault(),
			PurchaseId = message.purchase_id.GetValueOrDefault(),
			ItemTypeId = message.item_type_id.GetValueOrDefault(),
			ItemName = (message.item_name ?? "Unknown Item"),
			Quantity = message.quantity.GetValueOrDefault(),
			PricePerUnit = message.price_per_unit.GetValueOrDefault(),
			TotalPrice = message.total_price.GetValueOrDefault(),
			BuyerUsername = (message.buyer_username ?? "Unknown Buyer")
		};
		string gameItemName = GetGameItemName(itemSoldNotification.ItemTypeId);
		if (!string.IsNullOrEmpty(gameItemName))
		{
			itemSoldNotification.ItemName = gameItemName;
		}
		Logger.Info(string.Format("[NotificationService] Received notification: ID={0}, {1} (TypeID:{2}) x{3} = {4} RUB", itemSoldNotification.NotificationId, itemSoldNotification.ItemName, itemSoldNotification.ItemTypeId, itemSoldNotification.Quantity, itemSoldNotification.TotalPrice));
		if (FleaMarketState.CurrentState == GameState.InBase)
		{
			ProcessImmediately(itemSoldNotification);
			return;
		}
		NotificationQueue.Enqueue(itemSoldNotification);
		ShowRaidNotification(itemSoldNotification);
	}

	private static string GetGameItemName(int itemTypeId)
	{
		try
		{
			if (itemTypeId <= 0)
			{
				return null;
			}
			ItemMetaData metaData = ItemAssetsCollection.GetMetaData(itemTypeId);
			if (!string.IsNullOrEmpty(metaData.DisplayName))
			{
				return metaData.DisplayName;
			}
			Logger.Warning(string.Format("[NotificationService] Item not found for TypeID: {0}", itemTypeId));
			return null;
		}
		catch (Exception ex)
		{
			Logger.Error(string.Format("[NotificationService] Error getting item name for TypeID {0}: {1}", itemTypeId, ex.Message));
			return null;
		}
	}

	private static void ProcessImmediately(ItemSoldNotification notification)
	{
		ProcessWithAckAsync(notification).Forget();
	}

	private static async UniTaskVoid ProcessWithAckAsync(ItemSoldNotification notification)
	{

		try
		{
			int currentSaveSlot = FleaMarketState.CurrentSaveSlot;
			if (currentSaveSlot <= 0)
			{
				Logger.Warning(string.Format("[NotificationService] Invalid save slot: {0}", currentSaveSlot));
				return;
			}
			Logger.Info(string.Format("[NotificationService] 🔄 ACKing notification {0} before delivery...", notification.NotificationId));
			if (!(await ApiClient.AckNotificationAsync(notification.NotificationId, currentSaveSlot)))
			{
				Logger.Error(string.Format("[NotificationService] ❌ ACK failed for notification {0}, skipping delivery to prevent duplication", notification.NotificationId));
				return;
			}
			Logger.Info("[NotificationService] ✅ ACK success, now delivering items...");
			await SendCashItemAsync(notification.TotalPrice, notification);
			ShowBaseNotification(notification);
			Logger.Info(string.Format("[NotificationService] ✅ Processed with ACK-first: {0} x{1} = {2} RUB", notification.ItemName, notification.Quantity, notification.TotalPrice));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationService] Error in ProcessWithAckAsync: {0}", arg));
		}
	}

	private static void ShowBaseNotification(ItemSoldNotification notification)
	{
		ShowNotification(LocalizationStrings.GetItemSoldInBaseNotification(notification.ItemName, notification.Quantity, notification.TotalPrice, notification.BuyerUsername));
		Logger.Info(string.Format("[NotificationService] 商品已售出：{0} x{1} = {2} 金币", notification.ItemName, notification.Quantity, notification.TotalPrice));
	}

	private static void ShowRaidNotification(ItemSoldNotification notification)
	{
		ShowNotification(LocalizationStrings.GetItemSoldInRaidNotification(notification.ItemName, notification.Quantity, notification.TotalPrice));
		Logger.Info(string.Format("[NotificationService] Queued for later: {0} x{1}", notification.ItemName, notification.Quantity));
		Logger.Info(string.Format("[NotificationService] Player will receive {0:N0} 金币 when returning to base", notification.TotalPrice));
	}

	private static async UniTask SendCashItemAsync(long amount, ItemSoldNotification notification)
	{
		try
		{
			Logger.Info(string.Format("[NotificationService] Creating cash items: 总计 {0} 金币 (TypeID: {1})...", amount, 451));
			int remainingAmount = (int)amount;
			int itemCount = 0;
			while (remainingAmount > 0)
			{
				Item item = await ItemAssetsCollection.InstantiateAsync(451);
				if (item == null)
				{
					Logger.Error(string.Format("[NotificationService] Failed to create cash item (TypeID: {0}), adding remaining money directly: {1}", 451, remainingAmount));
					EconomyManager.Add(remainingAmount);
					break;
				}
				item.Initialize();
				int b = ((!item.Stackable) ? 1 : item.MaxStackCount);
				int stackAmount = (item.StackCount = Mathf.Min(remainingAmount, b));
				remainingAmount -= stackAmount;
				itemCount++;
				PlayerStoragePatch.BeginModPush();
				PlayerStorage.Push(item, toBufferDirectly: true);
				PlayerStoragePatch.EndModPush();
				Logger.Info(string.Format("[NotificationService] 📦 Cash item #{0} sent: {1} 金币 (剩余: {2})", itemCount, stackAmount, remainingAmount));
			}
			Logger.Info(string.Format("[NotificationService] ✅ All cash items sent to pickup locker: 总计 {0} 金币 (分{1}个包裹)", amount, itemCount));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationService] Error creating cash item: {0}", arg));
			EconomyManager.Add(amount);
		}
	}

	public static void HandleListingExpiredNotification(WebSocketMessage message)
	{
		try
		{
			int valueOrDefault = message.notification_id.GetValueOrDefault();
			int valueOrDefault2 = message.item_type_id.GetValueOrDefault();
			string itemName = message.item_name ?? "Unknown Item";
			int valueOrDefault3 = message.quantity.GetValueOrDefault();
			float? durability = message.durability;
			float? durability_loss = message.durability_loss;
			Logger.Info(string.Format("[NotificationService] Listing expired: notification_id={0}, {1} x{2}", valueOrDefault, itemName, valueOrDefault3));
			ProcessExpiredWithAckAsync(valueOrDefault, valueOrDefault2, itemName, valueOrDefault3, durability, durability_loss).Forget();
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationService] Error handling listing expired notification: {0}", arg));
		}
	}

	private static async UniTaskVoid ProcessExpiredWithAckAsync(int notificationId, int itemTypeId, string itemName, int quantity, float? durability, float? durabilityLoss)
	{

		try
		{
			int currentSaveSlot = FleaMarketState.CurrentSaveSlot;
			if (currentSaveSlot <= 0)
			{
				Logger.Warning(string.Format("[NotificationService] Invalid save slot: {0}", currentSaveSlot));
				return;
			}
			Logger.Info(string.Format("[NotificationService] 🔄 ACKing expired notification {0} before returning item...", notificationId));
			if (!(await ApiClient.AckNotificationAsync(notificationId, currentSaveSlot)))
			{
				Logger.Error(string.Format("[NotificationService] ❌ ACK failed for expired notification {0}, skipping item return to prevent duplication", notificationId));
				return;
			}
			Logger.Info("[NotificationService] ✅ ACK success, now returning expired item...");
			await ReturnExpiredItemAsync(itemTypeId, itemName, quantity, durability, durabilityLoss);
			ShowNotification(LocalizationStrings.GetItemExpiredNotification(itemName, quantity), playSound: false, NotificationStyleCustomizer.NotificationType.Warning);
			Logger.Info(string.Format("[NotificationService] ✅ Processed expired with ACK-first: {0} x{1}", itemName, quantity));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationService] Error in ProcessExpiredWithAckAsync: {0}", arg));
		}
	}

	private static async UniTask ReturnExpiredItemAsync(int itemTypeId, string itemName, int quantity, float? durability, float? durabilityLoss)
	{
		try
		{
			Logger.Info(string.Format("[NotificationService] Returning expired item: {0} x{1} (TypeID: {2})...", itemName, quantity, itemTypeId));
			int remainingQuantity = quantity;
			int createdItemsCount = 0;
			while (remainingQuantity > 0)
			{
				Item item = await ItemAssetsCollection.InstantiateAsync(itemTypeId);
				if (item == null)
				{
					Logger.Error(string.Format("[NotificationService] Failed to create item (TypeID: {0})", itemTypeId));
					break;
				}
				item.Initialize();
				int stackAmount = (item.StackCount = Math.Min(remainingQuantity, item.MaxStackCount));
				Logger.Verbose(string.Format("[NotificationService] Created item: {0} x{1} (MaxStackCount: {2})", itemName, stackAmount, item.MaxStackCount));
				if (item.UseDurability)
				{
					if (durability.HasValue)
					{
						item.Durability = durability.Value;
						Logger.Info(string.Format("[NotificationService] Set item durability to {0}", durability.Value));
					}
					if (durabilityLoss.HasValue)
					{
						item.DurabilityLoss = durabilityLoss.Value;
						Logger.Info(string.Format("[NotificationService] Set item durability loss to {0}", durabilityLoss.Value));
					}
				}
				PlayerStoragePatch.BeginModPush();
				PlayerStorage.Push(item, toBufferDirectly: true);
				PlayerStoragePatch.EndModPush();
				remainingQuantity -= stackAmount;
				createdItemsCount++;
			}
			Logger.Info(string.Format("[NotificationService] ✅ Expired item returned to pickup locker: {0} x{1} ({2} stacks)", itemName, quantity, createdItemsCount));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationService] Error returning expired item: {0}", arg));
		}
	}

	public static void HandlePurchaseOrderFulfilledNotification(WebSocketMessage message)
	{
		try
		{
			int valueOrDefault = message.notification_id.GetValueOrDefault();
			int valueOrDefault2 = message.order_id.GetValueOrDefault();
			int valueOrDefault3 = message.item_type_id.GetValueOrDefault();
			string itemName = message.item_name ?? "Unknown Item";
			int valueOrDefault4 = message.quantity_fulfilled.GetValueOrDefault();
			string orderStatus = message.order_status ?? "unknown";
			int valueOrDefault5 = message.remaining_quantity.GetValueOrDefault();
			string sellerName = message.seller_name ?? "Unknown Seller";
			float? durability = message.durability;
			float? max_durability = message.max_durability;
			float? durability_loss = message.durability_loss;
			Logger.Info(string.Format("[NotificationService] Purchase order fulfilled: notification_id={0}, ", valueOrDefault) + string.Format("order_id={0}, {1} x{2}, status={3}, ", valueOrDefault2, itemName, valueOrDefault4, orderStatus) + string.Format("remaining={0}, seller={1}", valueOrDefault5, sellerName));
			ProcessPurchaseOrderFulfilledWithAckAsync(valueOrDefault, valueOrDefault3, itemName, valueOrDefault4, orderStatus, valueOrDefault5, sellerName, durability, max_durability, durability_loss).Forget();
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationService] Error handling purchase order fulfilled notification: {0}", arg));
		}
	}

	private static async UniTaskVoid ProcessPurchaseOrderFulfilledWithAckAsync(int notificationId, int itemTypeId, string itemName, int quantity, string orderStatus, int remainingQuantity, string sellerName, float? durability, float? maxDurability, float? durabilityLoss)
	{

		try
		{
			int currentSaveSlot = FleaMarketState.CurrentSaveSlot;
			if (currentSaveSlot <= 0)
			{
				Logger.Warning(string.Format("[NotificationService] Invalid save slot: {0}", currentSaveSlot));
				return;
			}
			Logger.Info(string.Format("[NotificationService] 🔄 ACKing purchase order fulfilled notification {0}...", notificationId));
			if (!(await ApiClient.AckNotificationAsync(notificationId, currentSaveSlot)))
			{
				Logger.Error(string.Format("[NotificationService] ❌ ACK failed for notification {0}, ", notificationId) + "skipping item delivery to prevent duplication");
				return;
			}
			Logger.Info("[NotificationService] ✅ ACK success, now delivering items to buyer...");
			await CreateAndSendItemsToBuyerAsync(itemTypeId, itemName, quantity, durability, maxDurability, durabilityLoss);
			string itemDisplayName = GetItemDisplayName(itemTypeId, itemName);
			string status = ((orderStatus == "completed") ? LocalizationStrings.GetCompletedStatusLabel() : LocalizationStrings.GetRemainingQuantityFormat(remainingQuantity));
			ShowNotification(LocalizationStrings.GetPurchaseOrderFulfilledNotification(itemDisplayName, quantity, sellerName, status));
			Logger.Info("[NotificationService] ✅ Processed purchase order fulfilled with ACK-first: " + string.Format("{0} x{1} from {2}", itemName, quantity, sellerName));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationService] Error in ProcessPurchaseOrderFulfilledWithAckAsync: {0}", arg));
		}
	}

	private static async UniTask CreateAndSendItemsToBuyerAsync(int itemTypeId, string itemName, int quantity, float? durability, float? maxDurability, float? durabilityLoss)
	{
		try
		{
			Logger.Info(string.Format("[NotificationService] Creating items for buyer: {0} (TypeID:{1}) x{2}...", itemName, itemTypeId, quantity));
			int remainingQuantity = quantity;
			int createdItemsCount = 0;
			while (remainingQuantity > 0)
			{
				Item item = await ItemAssetsCollection.InstantiateAsync(itemTypeId);
				if (item == null)
				{
					Logger.Error(string.Format("[NotificationService] Failed to create item (TypeID: {0})", itemTypeId));
					break;
				}
				item.Initialize();
				int b = ((!item.Stackable) ? 1 : item.MaxStackCount);
				int stackAmount = Mathf.Min(remainingQuantity, b);
				if (item.Stackable)
				{
					item.StackCount = stackAmount;
				}
				if (durability.HasValue || maxDurability.HasValue || durabilityLoss.HasValue)
				{
					if (maxDurability.HasValue && maxDurability.Value > 0f)
					{
						item.MaxDurability = maxDurability.Value;
						Logger.Verbose(string.Format("[NotificationService] 设置MaxDurability: {0}", maxDurability.Value));
					}
					if (durability.HasValue && durability.Value > 0f)
					{
						item.Durability = durability.Value;
						Logger.Verbose(string.Format("[NotificationService] 设置Durability: {0}", durability.Value));
					}
					else if (maxDurability.HasValue && maxDurability.Value > 0f)
					{
						item.Durability = maxDurability.Value;
						Logger.Verbose(string.Format("[NotificationService] 未提供耐久度，设置为满耐久: {0}", maxDurability.Value));
					}
					if (durabilityLoss.HasValue && durabilityLoss.Value > 0f)
					{
						item.DurabilityLoss = durabilityLoss.Value;
						Logger.Verbose(string.Format("[NotificationService] 设置DurabilityLoss: {0}", durabilityLoss.Value));
					}
					Logger.Info(string.Format("[NotificationService] 物品耐久度设置完成: {0} 耐久={1}/{2}", item.DisplayName, item.Durability, item.MaxDurability));
				}
				else
				{
					Logger.Verbose("[NotificationService] 未提供耐久度信息，使用物品默认耐久度: " + item.DisplayName);
				}
				PlayerStoragePatch.BeginModPush();
				PlayerStorage.Push(item, toBufferDirectly: true);
				PlayerStoragePatch.EndModPush();
				remainingQuantity -= stackAmount;
				createdItemsCount++;
				Logger.Info(string.Format("[NotificationService] 📦 Item #{0} sent: {1} ", createdItemsCount, stackAmount) + string.Format("(remaining: {0})", remainingQuantity));
			}
			Logger.Info("[NotificationService] ✅ All items sent to buyer's pickup locker: " + string.Format("{0} x{1} ({2} stacks)", itemName, quantity, createdItemsCount));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationService] Error creating and sending items to buyer: {0}", arg));
		}
	}

	private static string GetGameItemName(int itemTypeId, string fallbackName)
	{
		try
		{
			Type type = Type.GetType("ItemStatsSystem.ItemData, TeamSoda.Duckov.Core");
			if (type != null)
			{
				MethodInfo method = type.GetMethod("GetById", BindingFlags.Static | BindingFlags.Public);
				if (method != null)
				{
					object obj = method.Invoke(null, new object[1] { itemTypeId });
					if (obj != null)
					{
						PropertyInfo property = type.GetProperty("Name", BindingFlags.Instance | BindingFlags.Public);
						if (property != null)
						{
							string resolvedName = property.GetValue(obj) as string;
							if (!string.IsNullOrEmpty(resolvedName))
							{
								return resolvedName;
							}
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Logger.Warning(string.Format("[NotificationService] 获取游戏内物品名失败 (TypeID: {0}): {1}", itemTypeId, ex.Message));
		}
		return fallbackName ?? "未知物品";
	}

	private static string GetItemDisplayName(int itemTypeId, string fallbackName)
	{
		try
		{
			Type type = Type.GetType("ItemStatsSystem.ItemAssetsCollection, ItemStatsSystem");
			if (type != null)
			{
				MethodInfo method = type.GetMethod("GetMetaData", BindingFlags.Static | BindingFlags.Public);
				if (method != null)
				{
					object obj = method.Invoke(null, new object[1] { itemTypeId });
					if (obj != null)
					{
						PropertyInfo property = obj.GetType().GetProperty("DisplayName");
						if (property != null)
						{
							string displayName = property.GetValue(obj) as string;
							if (!string.IsNullOrEmpty(displayName))
							{
								Logger.Info("[NotificationService] 📦 使用游戏内物品名字: " + displayName);
								return displayName;
							}
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			Logger.Warning(string.Format("[NotificationService] ⚠️ 获取游戏内物品名字失败 (ID={0}): {1}", itemTypeId, ex.Message));
		}
		string fallbackDisplayName = fallbackName ?? "未知物品";
		Logger.Info("[NotificationService] 📦 使用接口物品名字: " + fallbackDisplayName);
		return fallbackDisplayName;
	}
}





