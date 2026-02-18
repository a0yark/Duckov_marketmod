using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cysharp.Threading.Tasks;
using DuckMarket.Models;
using DuckMarket.Network;
using DuckMarket.Patches;
using DuckMarket.Services;
using Duckov.Economy;
using ItemStatsSystem;
using Newtonsoft.Json;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Core;

public static class NotificationQueue
{
	private static Queue<ItemSoldNotification> _queue = new Queue<ItemSoldNotification>();

	private static readonly object _lock = new object();

	private static string SaveFilePath => Path.Combine(Application.persistentDataPath, "FleaMarket_OfflineQueue.json");

	public static int Count
	{
		get
		{
			lock (_lock)
			{
				return _queue.Count;
			}
		}
	}

	public static void Initialize()
	{
		LoadFromDisk();
		Logger.Info(string.Format("[NotificationQueue] Initialized with {0} pending notifications", Count));
	}

	public static void Enqueue(ItemSoldNotification notification)
	{
		lock (_lock)
		{
			_queue.Enqueue(notification);
			Logger.Info(string.Format("[NotificationQueue] Enqueued: {0} x{1} = {2} RUB", notification.ItemName, notification.Quantity, notification.TotalPrice));
		}
		SaveToDisk();
	}

	public static async UniTask ProcessAllAsync()
	{
		int count = Count;
		if (count == 0)
		{
			Logger.Info("[NotificationQueue] No pending notifications to process");
			return;
		}
		Logger.Info(string.Format("[NotificationQueue] Processing {0} pending notifications with ACK...", count));
		long totalMoney = 0L;
		List<ItemSoldNotification> processedNotifications = new List<ItemSoldNotification>();
		List<int> notificationIdsToAck = new List<int>();
		lock (_lock)
		{
			while (_queue.Count > 0)
			{
				ItemSoldNotification itemSoldNotification = _queue.Dequeue();
				processedNotifications.Add(itemSoldNotification);
				totalMoney += itemSoldNotification.TotalPrice;
				if (itemSoldNotification.NotificationId > 0)
				{
					notificationIdsToAck.Add(itemSoldNotification.NotificationId);
				}
			}
		}
		bool ackSuccess = true;
		if (notificationIdsToAck.Count > 0)
		{
			try
			{
				int currentSaveSlot = FleaMarketState.CurrentSaveSlot;
				if (currentSaveSlot <= 0)
				{
					Logger.Warning(string.Format("[NotificationQueue] Invalid save slot: {0}", currentSaveSlot));
					lock (_lock)
					{
						foreach (ItemSoldNotification item in processedNotifications)
						{
							_queue.Enqueue(item);
						}
					}
					SaveToDisk();
					return;
				}
				Logger.Verbose(string.Format("[NotificationQueue] 🔄 Bulk ACKing {0} notifications...", notificationIdsToAck.Count));
				ackSuccess = await ApiClient.BulkAckNotificationsAsync(notificationIdsToAck, currentSaveSlot);
				if (!ackSuccess)
				{
					Logger.Error("[NotificationQueue] ❌ Bulk ACK failed, re-queueing notifications to prevent duplication");
					lock (_lock)
					{
						foreach (ItemSoldNotification item2 in processedNotifications)
						{
							_queue.Enqueue(item2);
						}
					}
					SaveToDisk();
					return;
				}
				Logger.Verbose(string.Format("[NotificationQueue] ✅ Bulk ACK success for {0} notifications", notificationIdsToAck.Count));
			}
			catch (Exception arg)
			{
				Logger.Error(string.Format("[NotificationQueue] Error during bulk ACK: {0}", arg));
				lock (_lock)
				{
					foreach (ItemSoldNotification item3 in processedNotifications)
					{
						_queue.Enqueue(item3);
					}
				}
				SaveToDisk();
				return;
			}
		}
		if (ackSuccess && totalMoney > 0)
		{
			await SendCashItemAsync(totalMoney);
		}
		if (processedNotifications.Count > 0 && ackSuccess)
		{
			ShowSummaryNotification(processedNotifications, totalMoney);
		}
		SaveToDisk();
		await UniTask.Yield();
	}

	public static void Clear()
	{
		lock (_lock)
		{
			_queue.Clear();
		}
		SaveToDisk();
		Logger.Info("[NotificationQueue] Cleared all notifications");
	}

	private static void SaveToDisk()
	{
		try
		{
			lock (_lock)
			{
				string contents = JsonConvert.SerializeObject(_queue.ToList(), Formatting.Indented);
				File.WriteAllText(SaveFilePath, contents);
			}
		}
		catch (Exception ex)
		{
			Logger.Error("[NotificationQueue] Failed to save to disk: " + ex.Message);
		}
	}

	private static void LoadFromDisk()
	{
		try
		{
			if (!File.Exists(SaveFilePath))
			{
				return;
			}
			List<ItemSoldNotification> list = JsonConvert.DeserializeObject<List<ItemSoldNotification>>(File.ReadAllText(SaveFilePath));
			if (list != null)
			{
				lock (_lock)
				{
					_queue = new Queue<ItemSoldNotification>(list);
				}
				Logger.Info(string.Format("[NotificationQueue] Loaded {0} notifications from disk", list.Count));
			}
		}
		catch (Exception ex)
		{
			Logger.Error("[NotificationQueue] Failed to load from disk: " + ex.Message);
			lock (_lock)
			{
				_queue.Clear();
			}
		}
	}

	private static void ShowSummaryNotification(List<ItemSoldNotification> notifications, long totalMoney)
	{
		if (notifications.Count == 1)
		{
			ItemSoldNotification itemSoldNotification = notifications[0];
			NotificationStyleCustomizer.ShowNotification(LocalizationStrings.GetSingleItemSoldNotification(itemSoldNotification.ItemName, itemSoldNotification.Quantity, itemSoldNotification.TotalPrice));
			return;
		}
		NotificationStyleCustomizer.ShowNotification(LocalizationStrings.GetMultipleItemsSoldNotification(notifications.Count, totalMoney));
		foreach (ItemSoldNotification notification in notifications)
		{
			Logger.Verbose(string.Format("  - {0} x{1} = {2:N0}  (买家: {3})", notification.ItemName, notification.Quantity, notification.TotalPrice, notification.BuyerUsername));
		}
	}

	private static async UniTask SendCashItemAsync(long amount)
	{
		try
		{
			Logger.Info(string.Format("[NotificationQueue] Creating cash items: 总计 {0} 金币 (TypeID: {1})...", amount, 451));
			int remainingAmount = (int)amount;
			int itemCount = 0;
			while (remainingAmount > 0)
			{
				Item item = await ItemAssetsCollection.InstantiateAsync(451);
				if (item == null)
				{
					Logger.Error(string.Format("[NotificationQueue] Failed to create cash item (TypeID: {0}), adding remaining money directly: {1}", 451, remainingAmount));
					EconomyManager.Add(remainingAmount);
					break;
				}
				item.Initialize();
				int stackLimit = ((!item.Stackable) ? 1 : item.MaxStackCount);
				int stackCountToSend = (item.StackCount = Mathf.Min(remainingAmount, stackLimit));
				remainingAmount -= stackCountToSend;
				itemCount++;
				PlayerStoragePatch.BeginModPush();
				PlayerStorage.Push(item, toBufferDirectly: true);
				PlayerStoragePatch.EndModPush();
				Logger.Info(string.Format("[NotificationQueue] 📦 Cash item #{0} sent: {1} 金币 (剩余: {2})", itemCount, stackCountToSend, remainingAmount));
			}
			Logger.Info(string.Format("[NotificationQueue] ✅ All cash items sent to mail system: 总计 {0} 金币 (分{1}个包裹)", amount, itemCount));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationQueue] Error creating cash items: {0}", arg));
			EconomyManager.Add(amount);
		}
	}
}




