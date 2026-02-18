using System;
using System.Collections.Generic;
using System.Reflection;
using Cysharp.Threading.Tasks;
using DuckMarket.Models;
using DuckMarket.Network;
using Duckov.UI;
using FleaMarket.UI;
using HarmonyLib;
using ItemStatsSystem;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DuckMarket.Patches;

[HarmonyPatch(typeof(ItemDisplay))]
public class ItemDisplayPatch
{
	private static readonly BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

	private static readonly Color GrayColor = new Color(0.5f, 0.5f, 0.5f, 1f);

	private static readonly Color GoldColor = new Color(1f, 0.84f, 0f, 1f);

	private static readonly Dictionary<int, int> _storageItemCountCache = new Dictionary<int, int>();

	private static DateTime _lastFilterTime = DateTime.MinValue;

	private static readonly TimeSpan FilterCooldown = TimeSpan.FromSeconds(1.0);

	[HarmonyPatch("Refresh")]
	[HarmonyPostfix]
	private static void RefreshPostfix(ItemDisplay __instance)
	{
		try
		{
			InventoryDisplay marketInventoryDisplay = DuckMarketView_NoteClone.MarketInventoryDisplay;
			if (marketInventoryDisplay == null)
			{
				return;
			}
			if (IsItemDisplayInMarketEntry(__instance))
			{
				ForceKeepEntryItemDisplayQuantity(__instance);
			}
			else if (IsItemDisplayInInventory(__instance, marketInventoryDisplay))
			{
				Item target = __instance.Target;
				if (!(target == null))
				{
					int value;
					int count = (_storageItemCountCache.TryGetValue(target.TypeID, out value) ? value : 0);
					UpdateItemCountDisplay(__instance, count);
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayPatch] ❌ RefreshPostfix失败: {0}", arg));
		}
	}

	private static void DisableItemInteraction(ItemDisplay itemDisplay)
	{
		try
		{
			itemDisplay.Movable = false;
			itemDisplay.CanDrop = false;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayPatch] ❌ DisableItemInteraction失败: {0}", arg));
		}
	}

	[HarmonyPatch("OnPointerDown")]
	[HarmonyPrefix]
	private static bool OnPointerDownPrefix(ItemDisplay __instance, PointerEventData eventData)
	{
		try
		{
			InventoryDisplay marketInventoryDisplay = DuckMarketView_NoteClone.MarketInventoryDisplay;
			if (marketInventoryDisplay == null)
			{
				return true;
			}
			if (!IsItemDisplayInInventory(__instance, marketInventoryDisplay))
			{
				return true;
			}
			Item target = __instance.Target;
			if (target == null)
			{
				return true;
			}
			if (eventData.button == PointerEventData.InputButton.Left)
			{
				DateTime now = DateTime.Now;
				TimeSpan timeSpan = now - _lastFilterTime;
				if (timeSpan < FilterCooldown)
				{
					double totalSeconds = (FilterCooldown - timeSpan).TotalSeconds;
					Logger.Verbose(string.Format("[ItemDisplayPatch] ⏱️ 筛选冷却中，剩余 {0:F1} 秒", totalSeconds));
					eventData.Use();
					return false;
				}
				_lastFilterTime = now;
				Logger.Info(string.Format("[ItemDisplayPatch] 左键点击市场物品: {0} (TypeID={1})", target.DisplayName, target.TypeID));
				FilterMarketByItemType(target.TypeID, target.DisplayName).Forget();
				eventData.Use();
				return false;
			}
			return true;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayPatch] ❌ OnPointerDownPrefix失败: {0}", arg));
			return true;
		}
	}

	private static async UniTaskVoid FilterMarketByItemType(int itemTypeId, string itemName)
	{

		try
		{
			if (DuckMarketView_NoteClone.Instance == null)
			{
				FleaMarketUIManager.OpenFleaMarket();
				await UniTask.Delay(500);
			}
			if (DuckMarketView_NoteClone.Instance?.IsPurchaseOrderMode ?? false)
			{
				Logger.Info(string.Format("[ItemDisplayPatch] 正在筛选求购订单: {0} (TypeID={1})", itemName, itemTypeId));
				var (list, num) = await ApiClient.GetPurchaseOrdersAsync(null, itemTypeId);
				if (DuckMarketView_NoteClone.Instance != null)
				{
					DuckMarketView_NoteClone.Instance.UpdatePurchaseOrders(list, num, itemTypeId, itemName);
					Logger.Info(string.Format("[ItemDisplayPatch] ✅ 求购订单筛选成功，找到 {0} 个订单（显示第1页，共{1}个）", num, list?.Count ?? 0));
				}
				else
				{
					Logger.Warning("[ItemDisplayPatch] DuckMarketView_NoteClone.Instance is null");
				}
			}
			else
			{
				Logger.Info(string.Format("[ItemDisplayPatch] 正在筛选市场: {0} (TypeID={1})", itemName, itemTypeId));
				var (list2, num2) = await ApiClient.GetListingsAsync(null, itemTypeId, "price_asc");
				if (DuckMarketView_NoteClone.Instance != null)
				{
					DuckMarketView_NoteClone.Instance.UpdateListings(list2, num2, itemTypeId, "price_asc", itemName);
					Logger.Info(string.Format("[ItemDisplayPatch] ✅ 筛选成功，找到 {0} 个商品（显示第1页，共{1}个）", num2, list2.Count));
				}
				else
				{
					Logger.Warning("[ItemDisplayPatch] DuckMarketView_NoteClone.Instance is null");
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayPatch] ❌ FilterMarketByItemType失败: {0}", arg));
			if (DuckMarketView_NoteClone.Instance?.IsPurchaseOrderMode ?? false)
			{
				DuckMarketView_NoteClone.Instance?.UpdatePurchaseOrders(new List<PurchaseOrder>(), 0, itemTypeId, itemName);
			}
			else
			{
				DuckMarketView_NoteClone.Instance?.UpdateListings(new List<Listing>(), 0, itemTypeId, "price_asc", itemName);
			}
		}
	}

	public static void RefreshStorageCache()
	{
		_storageItemCountCache.Clear();
		try
		{
			Inventory inventory = PlayerStorage.Inventory;
			if (inventory == null || inventory.Content == null)
			{
				Logger.Warning("[ItemDisplayPatch] 玩家仓库未找到");
				return;
			}
			foreach (Item item in inventory.Content)
			{
				if (!(item == null))
				{
					int typeID = item.TypeID;
					int stackCount = item.StackCount;
					if (_storageItemCountCache.ContainsKey(typeID))
					{
						_storageItemCountCache[typeID] += stackCount;
					}
					else
					{
						_storageItemCountCache[typeID] = stackCount;
					}
				}
			}
			Logger.Info(string.Format("[ItemDisplayPatch] ✅ 仓库缓存已刷新，共 {0} 种物品", _storageItemCountCache.Count));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayPatch] ❌ 刷新仓库缓存失败: {0}", arg));
		}
	}

	public static void ClearCache()
	{
		_storageItemCountCache.Clear();
	}

	private static bool IsItemDisplayInMarketEntry(ItemDisplay itemDisplay)
	{
		try
		{
			Transform transform = itemDisplay.transform;
			while (transform != null)
			{
				if (transform.GetComponent<NoteIndexView_Entry>() != null)
				{
					return true;
				}
				transform = transform.parent;
			}
			return false;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayPatch] ❌ IsItemDisplayInMarketEntry检查失败: {0}", arg));
			return false;
		}
	}

	private static void ForceKeepEntryItemDisplayQuantity(ItemDisplay itemDisplay)
	{
		try
		{
			if (itemDisplay.Target == null)
			{
				return;
			}
			FieldInfo field = typeof(ItemDisplay).GetField("countGameObject", PrivateInstance);
			FieldInfo field2 = typeof(ItemDisplay).GetField("countText", PrivateInstance);
			if (field == null || field2 == null)
			{
				return;
			}
			GameObject gameObject = field.GetValue(itemDisplay) as GameObject;
			TextMeshProUGUI textMeshProUGUI = field2.GetValue(itemDisplay) as TextMeshProUGUI;
			if (gameObject == null || textMeshProUGUI == null)
			{
				return;
			}
			if (!gameObject.activeSelf)
			{
				gameObject.SetActive(value: true);
			}
			if (!string.IsNullOrEmpty(textMeshProUGUI.text) && !(textMeshProUGUI.text == "1"))
			{
				return;
			}
			NoteIndexView_Entry componentInParent = itemDisplay.GetComponentInParent<NoteIndexView_Entry>();
			if (componentInParent != null)
			{
				Listing listing = DuckMarketView_NoteClone.Instance?.GetListingForEntry(componentInParent);
				if (listing != null)
				{
					textMeshProUGUI.text = listing.quantity.ToString();
					Logger.Verbose(string.Format("[ItemDisplayPatch] ✅ 恢复Entry数量显示: {0} x{1}", listing.item_name, listing.quantity));
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayPatch] ❌ ForceKeepEntryItemDisplayQuantity失败: {0}", arg));
		}
	}

	private static bool IsItemDisplayInInventory(ItemDisplay itemDisplay, InventoryDisplay targetInventory)
	{
		try
		{
			Transform transform = itemDisplay.transform;
			while (transform != null)
			{
				if (transform.gameObject == targetInventory.gameObject)
				{
					return true;
				}
				transform = transform.parent;
			}
			return false;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayPatch] ❌ IsItemDisplayInInventory检查失败: {0}", arg));
			return false;
		}
	}

	private static void UpdateItemCountDisplay(ItemDisplay itemDisplay, int count)
	{
		try
		{
			FieldInfo field = typeof(ItemDisplay).GetField("countGameObject", PrivateInstance);
			FieldInfo field2 = typeof(ItemDisplay).GetField("countText", PrivateInstance);
			FieldInfo field3 = typeof(ItemDisplay).GetField("durabilityGameObject", PrivateInstance);
			if (field == null || field2 == null)
			{
				return;
			}
			GameObject gameObject = field.GetValue(itemDisplay) as GameObject;
			TextMeshProUGUI textMeshProUGUI = field2.GetValue(itemDisplay) as TextMeshProUGUI;
			if (gameObject == null || textMeshProUGUI == null)
			{
				return;
			}
			gameObject.SetActive(value: true);
			RectTransform component = gameObject.GetComponent<RectTransform>();
			if (component != null)
			{
				Vector2 sizeDelta = component.sizeDelta;
				component.sizeDelta = new Vector2(Mathf.Max(sizeDelta.x * 1.5f, 45f), Mathf.Max(sizeDelta.y * 1.5f, 30f));
			}
			if (count == 0)
			{
				textMeshProUGUI.text = "0";
				textMeshProUGUI.color = GrayColor;
			}
			else
			{
				textMeshProUGUI.text = count.ToString();
				textMeshProUGUI.color = GoldColor;
			}
			textMeshProUGUI.fontSize = 24f;
			textMeshProUGUI.fontStyle = FontStyles.Bold;
			textMeshProUGUI.enableAutoSizing = false;
			RectTransform component2 = textMeshProUGUI.GetComponent<RectTransform>();
			if (component2 != null)
			{
				Vector2 sizeDelta2 = component2.sizeDelta;
				component2.sizeDelta = new Vector2(Mathf.Max(sizeDelta2.x * 1.5f, 45f), Mathf.Max(sizeDelta2.y * 1.5f, 30f));
			}
			textMeshProUGUI.ForceMeshUpdate(ignoreActiveState: true, forceTextReparsing: true);
			if (field3 != null)
			{
				GameObject gameObject2 = field3.GetValue(itemDisplay) as GameObject;
				if (gameObject2 != null)
				{
					gameObject2.SetActive(value: false);
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayPatch] ❌ UpdateItemCountDisplay失败: {0}", arg));
		}
	}
}



