using System;
using System.Collections.Generic;
using System.Reflection;
using Cysharp.Threading.Tasks;
using DuckMarket.Core;
using DuckMarket.Network;
using DuckMarket.Services;
using DuckMarket.UI;
using Duckov.UI;
using FleaMarket.UI;
using HarmonyLib;
using ItemStatsSystem;
using ItemStatsSystem.Items;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.UI;

namespace DuckMarket.Patches;

[HarmonyPatch(typeof(ItemOperationMenu))]
public class ItemOperationMenuPatch
{
	private static Button _listForSaleButton;

	private static Button _purchaseOrderButton;

	private static Button _filterButton;

	private static ItemOperationMenu _currentMenuInstance;

	private static ItemDisplay _currentItemDisplay;

	[HarmonyPatch("Initialize")]
	[HarmonyPostfix]
	private static void InitializePostfix(ItemOperationMenu __instance, Button ___btn_Use)
	{
		try
		{
			if (!(_listForSaleButton != null) || !_listForSaleButton || !(_purchaseOrderButton != null) || !_purchaseOrderButton)
			{
				_listForSaleButton = UnityEngine.Object.Instantiate(___btn_Use, ___btn_Use.transform.parent);
				_listForSaleButton.name = "btn_ListForSale";
				SetButtonText(_listForSaleButton, LocalizationStrings.GetListButtonLabel());
				_listForSaleButton.onClick.RemoveAllListeners();
				_listForSaleButton.onClick.AddListener(OnListForSaleClicked);
				_purchaseOrderButton = UnityEngine.Object.Instantiate(___btn_Use, ___btn_Use.transform.parent);
				_purchaseOrderButton.name = "btn_PurchaseOrder";
				SetButtonText(_purchaseOrderButton, LocalizationStrings.GetPurchaseOrderButtonLabel());
				_purchaseOrderButton.onClick.RemoveAllListeners();
				_purchaseOrderButton.onClick.AddListener(OnPurchaseOrderClicked);
				_filterButton = UnityEngine.Object.Instantiate(___btn_Use, ___btn_Use.transform.parent);
				_filterButton.name = "btn_Filter";
				SetButtonText(_filterButton, LocalizationManager.GetText("menu.filter", "筛选"));
				_filterButton.onClick.RemoveAllListeners();
				_filterButton.onClick.AddListener(OnFilterClicked);
				UniTask.Void(async delegate
				{
					await UniTask.DelayFrame(1);
					SetButtonText(_listForSaleButton, LocalizationStrings.GetListButtonLabel());
					SetButtonText(_purchaseOrderButton, LocalizationStrings.GetPurchaseOrderButtonLabel());
					SetButtonText(_filterButton, LocalizationManager.GetText("menu.filter", "筛选"));
				});
				Logger.Info("[ItemOperationMenuPatch] ✅ 上架、求购和筛选按钮已创建");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ InitializePostfix失败: {0}", arg));
		}
	}

	[HarmonyPatch("Setup")]
	[HarmonyPrefix]
	private static void SetupPrefix(ItemOperationMenu __instance, ItemDisplay ___TargetDisplay, Button ___btn_Use, Button ___btn_Split, Button ___btn_Dump, Button ___btn_Equip, Button ___btn_Modify, Button ___btn_Unload, Button ___btn_Wishlist)
	{
		try
		{
			if (!(___TargetDisplay == null) && !IsMarketInventoryItem(___TargetDisplay))
			{
				if (___btn_Use != null)
				{
					___btn_Use.gameObject.SetActive(value: true);
				}
				if (___btn_Split != null)
				{
					___btn_Split.gameObject.SetActive(value: true);
				}
				if (___btn_Dump != null)
				{
					___btn_Dump.gameObject.SetActive(value: true);
				}
				if (___btn_Equip != null)
				{
					___btn_Equip.gameObject.SetActive(value: true);
				}
				if (___btn_Modify != null)
				{
					___btn_Modify.gameObject.SetActive(value: true);
				}
				if (___btn_Unload != null)
				{
					___btn_Unload.gameObject.SetActive(value: true);
				}
				if (___btn_Wishlist != null)
				{
					___btn_Wishlist.gameObject.SetActive(value: true);
				}
				Logger.Verbose("[ItemOperationMenuPatch] ✅ Prefix: 已恢复原生按钮，让Setup重新控制");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ SetupPrefix失败: {0}", arg));
		}
	}

	[HarmonyPatch("Setup")]
	[HarmonyPostfix]
	private static void SetupPostfix(ItemOperationMenu __instance, ItemDisplay ___TargetDisplay, Button ___btn_Use, Button ___btn_Split, Button ___btn_Dump, Button ___btn_Equip, Button ___btn_Modify, Button ___btn_Unload, Button ___btn_Wishlist)
	{
		try
		{
			_currentMenuInstance = __instance;
			_currentItemDisplay = ___TargetDisplay;
			if (!(_listForSaleButton == null) && (bool)_listForSaleButton && !(_purchaseOrderButton == null) && (bool)_purchaseOrderButton && !(___TargetDisplay == null))
			{
				bool isMarketItem = IsMarketInventoryItem(___TargetDisplay);
				bool isInBase = FleaMarketState.CurrentState == GameState.InBase;
				bool isFromAllowedInventory = IsFromAllowedInventory(___TargetDisplay);
				Logger.Info(string.Format("[ItemOperationMenuPatch] SetupPostfix: isMarketItem={0}, isInBase={1}, isFromAllowedInventory={2}, CurrentState={3}", isMarketItem, isInBase, isFromAllowedInventory, FleaMarketState.CurrentState));
				if (isMarketItem)
				{
					Logger.Warning("[ItemOperationMenuPatch] ⚠️ 市场物品触发了 Setup（不应该发生）");
					__instance.gameObject.SetActive(value: false);
					return;
				}
				bool canShowDuckMarketActions = isInBase && isFromAllowedInventory;
				_listForSaleButton.gameObject.SetActive(canShowDuckMarketActions);
				_purchaseOrderButton.gameObject.SetActive(canShowDuckMarketActions);
				_filterButton.gameObject.SetActive(value: false);
				Logger.Verbose("[ItemOperationMenuPatch] ✅ 玩家物品：" + (canShowDuckMarketActions ? "显示上架和求购按钮 + " : "") + "原生菜单");
				SetButtonText(_listForSaleButton, LocalizationStrings.GetListButtonLabel());
				SetButtonText(_purchaseOrderButton, LocalizationStrings.GetPurchaseOrderButtonLabel());
				SetButtonText(_filterButton, LocalizationManager.GetText("menu.filter", "筛选"));
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ SetupPostfix失败: {0}", arg));
		}
	}

	[HarmonyPatch("OnOpen")]
	[HarmonyPostfix]
	private static void OnOpenPostfix(ItemOperationMenu __instance)
	{
		try
		{
			if (_listForSaleButton == null || !_listForSaleButton)
			{
				return;
			}
			if (_listForSaleButton.gameObject.activeSelf)
			{
				SetButtonText(_listForSaleButton, LocalizationStrings.GetListButtonLabel());
			}
			if (_purchaseOrderButton != null && _purchaseOrderButton.gameObject.activeSelf)
			{
				SetButtonText(_purchaseOrderButton, LocalizationStrings.GetPurchaseOrderButtonLabel());
			}
			if (_filterButton != null && _filterButton.gameObject.activeSelf)
			{
				SetButtonText(_filterButton, LocalizationManager.GetText("menu.filter", "筛选"));
			}
			UniTask.Void(async delegate
			{
				await UniTask.DelayFrame(1);
				if (_listForSaleButton != null && _listForSaleButton.gameObject.activeSelf)
				{
					SetButtonText(_listForSaleButton, LocalizationStrings.GetListButtonLabel());
				}
				if (_purchaseOrderButton != null && _purchaseOrderButton.gameObject.activeSelf)
				{
					SetButtonText(_purchaseOrderButton, LocalizationStrings.GetPurchaseOrderButtonLabel());
				}
				if (_filterButton != null && _filterButton.gameObject.activeSelf)
				{
					SetButtonText(_filterButton, LocalizationManager.GetText("menu.filter", "筛选"));
				}
			});
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ OnOpenPostfix失败: {0}", arg));
		}
	}

	public static void ExecuteListingLogic(ItemDisplay itemDisplay)
	{
		try
		{
			if (itemDisplay == null)
			{
				Logger.Error("[ItemOperationMenuPatch] itemDisplay is null");
				return;
			}
			Item target = itemDisplay.Target;
			if (target == null)
			{
				Logger.Error("[ItemOperationMenuPatch] Target item is null");
			}
			else
			{
				ExecuteListingLogicInternal(target, itemDisplay);
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ ExecuteListingLogic失败: {0}", arg));
		}
	}

	public static void ExecutePurchaseOrderLogic(ItemDisplay itemDisplay)
	{
		try
		{
			if (itemDisplay == null)
			{
				Logger.Error("[ItemOperationMenuPatch] itemDisplay is null");
				return;
			}
			Item target = itemDisplay.Target;
			if (target == null)
			{
				Logger.Error("[ItemOperationMenuPatch] Target item is null");
			}
			else
			{
				ExecutePurchaseOrderLogicInternal(target, itemDisplay);
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ ExecutePurchaseOrderLogic失败: {0}", arg));
		}
	}

	private static void OnListForSaleClicked()
	{
		try
		{
			if (_currentMenuInstance == null)
			{
				Logger.Error("[ItemOperationMenuPatch] _currentMenuInstance is null");
				return;
			}
			PropertyInfo property = typeof(ItemOperationMenu).GetProperty("TargetItem", BindingFlags.Instance | BindingFlags.NonPublic);
			if (property == null)
			{
				Logger.Error("[ItemOperationMenuPatch] Cannot find TargetItem property");
				return;
			}
			Item item = property.GetValue(_currentMenuInstance) as Item;
			if (item == null)
			{
				Logger.Error("[ItemOperationMenuPatch] TargetItem is null");
			}
			else
			{
				ExecuteListingLogicInternal(item, _currentItemDisplay);
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ OnListForSaleClicked失败: {0}", arg));
		}
	}

	private static void ExecuteListingLogicInternal(Item targetItem, ItemDisplay itemDisplay)
	{
		try
		{
			if (!HasBlackMarketBuilding())
			{
				Logger.Info("[ItemOperationMenuPatch] 玩家未建立黑市建筑，显示提示");
				NotificationService.ShowNotification(LocalizationManager.GetText("listing.need_black_market", "需要建立黑市建筑才能上架物品"), playSound: false, NotificationStyleCustomizer.NotificationType.Warning);
				return;
			}
			bool isMarketInventoryItem = IsMarketInventoryItem(itemDisplay);
			Item item = targetItem;
			if (isMarketInventoryItem)
			{
				Logger.Verbose(string.Format("[ItemOperationMenuPatch] 从主仓库查找真实物品 (TypeID={0})", targetItem.TypeID));
				item = FindFirstItemInStorage(targetItem.TypeID);
				if (item == null)
				{
					Logger.Warning(string.Format("[ItemOperationMenuPatch] 主仓库中未找到物品 (TypeID={0})", targetItem.TypeID));
					NotificationService.ShowNotification(LocalizationManager.GetText("item.not_found_in_storage", "主仓库中未找到该物品"), playSound: false, NotificationStyleCustomizer.NotificationType.Warning);
					return;
				}
				Logger.Verbose("[ItemOperationMenuPatch] 找到真实物品: " + item.DisplayName);
			}
			if (!ValidateItemForListing(item))
			{
				return;
			}
			if (_currentMenuInstance != null)
			{
				_currentMenuInstance.Close();
			}
			DuckMarketView_NoteClone instance = DuckMarketView_NoteClone.Instance;
			bool wasOpenedFromMarket = instance != null && instance.open;
			if (wasOpenedFromMarket)
			{
				Logger.Info("[ItemOperationMenuPatch] 从市场界面打开上架，先关闭市场");
				instance.Close();
			}
			if (PurchaseOrderCreationPanel.Instance != null && PurchaseOrderCreationPanel.Instance.open)
			{
				Logger.Info("[ItemOperationMenuPatch] 打开上架前，先关闭求购界面");
				PurchaseOrderCreationPanel.Instance.Close();
			}
			ManagedUIElement source = null;
			try
			{
				LootView instance2 = LootView.Instance;
				if (instance2 != null)
				{
					source = instance2;
					Logger.Info("[ItemOperationMenuPatch] 找到LootView作为sourceElement");
				}
			}
			catch (Exception ex)
			{
				Logger.Warning("[ItemOperationMenuPatch] 无法获取LootView: " + ex.Message);
			}
			Logger.Verbose(string.Format("[ItemOperationMenuPatch] 打开上架面板: {0} (从市场打开: {1})", item.DisplayName, wasOpenedFromMarket));
			ListingCreationPanel.Show(item, source, wasOpenedFromMarket);
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ ExecuteListingLogicInternal失败: {0}", arg));
		}
	}

	private static bool ValidateItemForListing(Item item)
	{
		try
		{
			if (item.TypeID == 451)
			{
				NotificationService.ShowNotification(LocalizationManager.GetText("listing.error_cash", "无法上架现金物品"), playSound: false);
				Logger.Info("[ItemOperationMenuPatch] 拒绝上架：现金物品");
				return false;
			}
			if (item.Inventory != null && !item.Inventory.IsEmpty())
			{
				NotificationService.ShowNotification(LocalizationManager.GetText("listing.error_container", "请先清空容器内的物品再上架"), playSound: false, NotificationStyleCustomizer.NotificationType.Warning);
				Logger.Info("[ItemOperationMenuPatch] 拒绝上架：容器不为空");
				return false;
			}
			if (item.Slots != null && item.Slots.list != null)
			{
				bool hasAttachments = false;
				foreach (Slot item2 in item.Slots.list)
				{
					if (item2 != null && item2.Content != null)
					{
						hasAttachments = true;
						break;
					}
				}
				if (hasAttachments)
				{
					NotificationService.ShowNotification(LocalizationManager.GetText("listing.error_attachments", "请先卸下配件再上架"), playSound: false, NotificationStyleCustomizer.NotificationType.Warning);
					Logger.Info("[ItemOperationMenuPatch] 拒绝上架：物品有配件");
					return false;
				}
			}
			return true;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] 验证物品失败: {0}", arg));
			return false;
		}
	}

	private static void OnFilterClicked()
	{
		try
		{
			if (_currentMenuInstance == null)
			{
				Logger.Error("[ItemOperationMenuPatch] _currentMenuInstance is null");
				return;
			}
			Item currentItem = GetCurrentItem();
			if (currentItem == null)
			{
				Logger.Warning("[ItemOperationMenuPatch] No item selected for filtering");
				NotificationService.ShowNotification(LocalizationManager.GetText("menu.no_item_selected", "未选中物品"), playSound: false);
				_currentMenuInstance.Close();
			}
			else
			{
				int typeID = currentItem.TypeID;
				string displayName = currentItem.DisplayName;
				Logger.Info(string.Format("[ItemOperationMenuPatch] 筛选按钮已点击: TypeID={0}, Name={1}", typeID, displayName));
				_currentMenuInstance.Close();
				FilterMarketByItemType(typeID, displayName).Forget();
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ OnFilterClicked失败: {0}", arg));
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
			Logger.Info(string.Format("[ItemOperationMenuPatch] 正在筛选市场: TypeID={0}", itemTypeId));
			var (list, num) = await ApiClient.GetListingsAsync(null, itemTypeId, "price_asc");
			if (list != null)
			{
				DuckMarketView_NoteClone.Instance?.UpdateListings(list, num, itemTypeId, "price_asc", itemName);
				Logger.Info(string.Format("[ItemOperationMenuPatch] ✅ 筛选成功: 找到 {0} 个商品（显示第1页，共{1}个）", num, list.Count));
			}
			else
			{
				DuckMarketView_NoteClone.Instance?.UpdateListings(new List<Listing>(), 0, itemTypeId, "price_asc", itemName);
				Logger.Info("[ItemOperationMenuPatch] 筛选结果为空");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ FilterMarketByItemType失败: {0}", arg));
			DuckMarketView_NoteClone.Instance?.UpdateListings(new List<Listing>(), 0, itemTypeId, "price_asc", itemName);
		}
	}

	private static Item? GetCurrentItem()
	{
		try
		{
			if (_currentMenuInstance == null)
			{
				Logger.Warning("[ItemOperationMenuPatch] _currentMenuInstance is null");
				return null;
			}
			PropertyInfo property = typeof(ItemOperationMenu).GetProperty("TargetItem", BindingFlags.Instance | BindingFlags.NonPublic);
			if (property == null)
			{
				Logger.Error("[ItemOperationMenuPatch] Cannot find TargetItem property");
				return null;
			}
			return property.GetValue(_currentMenuInstance) as Item;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] GetCurrentItem失败: {0}", arg));
			return null;
		}
	}

	private static bool IsMarketInventoryItem(ItemDisplay itemDisplay)
	{
		try
		{
			if (itemDisplay == null)
			{
				return false;
			}
			InventoryDisplay marketInventoryDisplay = DuckMarketView_NoteClone.MarketInventoryDisplay;
			if (marketInventoryDisplay == null)
			{
				return false;
			}
			Transform transform = itemDisplay.transform;
			InventoryEntry inventoryEntry = null;
			for (int i = 0; i < 5; i++)
			{
				if (!(transform != null))
				{
					break;
				}
				inventoryEntry = transform.GetComponent<InventoryEntry>();
				if (inventoryEntry != null)
				{
					break;
				}
				transform = transform.parent;
			}
			if (inventoryEntry == null)
			{
				return false;
			}
			PropertyInfo property = typeof(InventoryEntry).GetProperty("Master", BindingFlags.Instance | BindingFlags.Public);
			if (property == null)
			{
				return false;
			}
			return ReferenceEquals(property.GetValue(inventoryEntry), marketInventoryDisplay);
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ IsMarketInventoryItem失败: {0}", arg));
			return false;
		}
	}

	private static bool IsFromAllowedInventory(ItemDisplay itemDisplay)
	{
		try
		{
			if (itemDisplay == null)
			{
				return false;
			}
			Transform transform = itemDisplay.transform;
			InventoryDisplay inventoryDisplay = null;
			for (int i = 0; i < 10; i++)
			{
				if (!(transform != null))
				{
					break;
				}
				inventoryDisplay = transform.GetComponent<InventoryDisplay>();
				if (inventoryDisplay != null)
				{
					break;
				}
				transform = transform.parent;
			}
			if (inventoryDisplay == null)
			{
				Logger.Verbose("[ItemOperationMenuPatch] 未找到InventoryDisplay组件");
				return false;
			}
			string gameObjectPath = GetGameObjectPath(inventoryDisplay.gameObject);
			Logger.Verbose("[ItemOperationMenuPatch] InventoryDisplay路径: " + gameObjectPath);
			bool isPlayerInventory = gameObjectPath.Contains("EquipmentAndInventory") && gameObjectPath.Contains("Content/Scroll View/Viewport/Content") && gameObjectPath.EndsWith("InventoryDisplay");
			bool isLootInventory = gameObjectPath.Contains("LootTarget") && gameObjectPath.Contains("Content/Scroll View/Viewport") && gameObjectPath.EndsWith("InventoryDisplay");
			bool isAllowedInventory = isPlayerInventory || isLootInventory;
			Logger.Verbose(string.Format("[ItemOperationMenuPatch] 上架权限检查: isPlayerInventory={0}, isLootInventory={1}, isAllowed={2}", isPlayerInventory, isLootInventory, isAllowedInventory));
			return isAllowedInventory;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ IsFromAllowedInventory失败: {0}", arg));
			return false;
		}
	}

	private static string GetGameObjectPath(GameObject obj)
	{
		if (obj == null)
		{
			return "";
		}
		string path = obj.name;
		Transform parent = obj.transform.parent;
		while (parent != null)
		{
			path = parent.name + "/" + path;
			parent = parent.parent;
		}
		return path;
	}

	private static bool IsItemValidForListing(Item item)
	{
		if (item == null)
		{
			return false;
		}
		if (item.Inventory != null && !item.Inventory.IsEmpty())
		{
			return false;
		}
		if (item.Slots != null && item.Slots.list != null)
		{
			foreach (Slot item2 in item.Slots.list)
			{
				if (item2 != null && item2.Content != null)
				{
					return false;
				}
			}
		}
		return true;
	}

	private static Item FindFirstItemInStorage(int typeId)
	{
		try
		{
			List<Item> list = new List<Item>();
			int skippedInvalidCount = 0;
			Type type = Type.GetType("PlayerStorage, TeamSoda.Duckov.Core");
			if (type != null)
			{
				PropertyInfo property = type.GetProperty("Inventory", BindingFlags.Static | BindingFlags.Public);
				if (property != null)
				{
					Inventory inventory = property.GetValue(null) as Inventory;
					if (inventory != null)
					{
						PropertyInfo property2 = typeof(Inventory).GetProperty("Content", BindingFlags.Instance | BindingFlags.Public);
						if (property2 != null && property2.GetValue(inventory) is List<Item> list2)
						{
							foreach (Item item2 in list2)
							{
								if (item2 != null && item2.TypeID == typeId)
								{
									if (IsItemValidForListing(item2))
									{
										list.Add(item2);
									}
									else
									{
										skippedInvalidCount++;
									}
								}
							}
						}
					}
				}
			}
			if (skippedInvalidCount > 0)
			{
				Logger.Verbose(string.Format("[ItemOperationMenuPatch] 跳过 {0} 个物品（容器不为空或有配件）", skippedInvalidCount));
			}
			if (list.Count == 0)
			{
				Logger.Warning(string.Format("[ItemOperationMenuPatch] ⚠️ 未在主仓库中找到可上架物品 (TypeID={0})", typeId));
				return null;
			}
			foreach (Item item3 in list)
			{
				if (item3.MaxDurability > 0f && Math.Abs(item3.Durability - item3.MaxDurability) < 0.01f)
				{
					Logger.Verbose("[ItemOperationMenuPatch] 优先选择满耐久物品: " + item3.DisplayName);
					return item3;
				}
			}
			Item item = list[0];
			Logger.Verbose("[ItemOperationMenuPatch] 返回主仓库物品: " + item.DisplayName);
			return item;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ FindFirstItemInStorage失败: {0}", arg));
			return null;
		}
	}

	private static bool HasBlackMarketBuilding()
	{
		try
		{
			Type type = Type.GetType("Duckov.Buildings.BuildingManager, TeamSoda.Duckov.Core");
			if (type == null)
			{
				Logger.Warning("[ItemOperationMenuPatch] ⚠️ 无法找到BuildingManager类型");
				return false;
			}
			MethodInfo method = type.GetMethod("Any", BindingFlags.Static | BindingFlags.Public, null, new Type[2]
			{
				typeof(string),
				typeof(bool)
			}, null);
			if (method == null)
			{
				Logger.Warning("[ItemOperationMenuPatch] ⚠️ 无法找到BuildingManager.Any方法");
				return false;
			}
			object obj = method.Invoke(null, new object[2]
			{
				"BlackMarket",
				false
			});
			bool hasBlackMarketBuilding = obj != null && (bool)obj;
			Logger.Verbose(string.Format("[ItemOperationMenuPatch] 黑市建筑检查结果: {0}", hasBlackMarketBuilding));
			return hasBlackMarketBuilding;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ HasBlackMarketBuilding失败: {0}", arg));
			return false;
		}
	}

	private static void SetButtonText(Button button, string labelText)
	{
		try
		{
			bool hasTextComponent = false;
			TextMeshProUGUI[] componentsInChildren = button.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
			foreach (TextMeshProUGUI textMeshProUGUI in componentsInChildren)
			{
				if (textMeshProUGUI != null)
				{
					textMeshProUGUI.text = labelText;
					hasTextComponent = true;
					Logger.Verbose("[ItemOperationMenuPatch] ✅ 设置TextMeshPro文本: " + labelText);
				}
			}
			Text[] componentsInChildren2 = button.GetComponentsInChildren<Text>(includeInactive: true);
			foreach (Text text2 in componentsInChildren2)
			{
				if (text2 != null)
				{
					text2.text = labelText;
					hasTextComponent = true;
					Logger.Verbose("[ItemOperationMenuPatch] ✅ 设置Unity Text文本: " + labelText);
				}
			}
			if (!hasTextComponent)
			{
				Logger.Warning("[ItemOperationMenuPatch] ⚠️ 未找到文本组件，无法设置文本: " + labelText);
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ SetButtonText失败: {0}", arg));
		}
	}

	private static void ExecutePurchaseOrderLogicInternal(Item targetItem, ItemDisplay itemDisplay)
	{
		try
		{
			Logger.Info("[ItemOperationMenuPatch] 🔍 开始发布求购逻辑: " + targetItem.DisplayName);
			if (!ValidateItemForPurchaseOrder(targetItem))
			{
				return;
			}
			if (_currentMenuInstance != null)
			{
				_currentMenuInstance.Close();
			}
			DuckMarketView_NoteClone instance = DuckMarketView_NoteClone.Instance;
			bool wasOpenedFromMarket = instance != null && instance.open;
			if (wasOpenedFromMarket)
			{
				Logger.Info("[ItemOperationMenuPatch] 从市场界面打开求购发布，先关闭市场");
				instance.Close();
			}
			ManagedUIElement sourceElement = null;
			try
			{
				LootView instance2 = LootView.Instance;
				if (instance2 != null)
				{
					sourceElement = instance2;
					Logger.Info("[ItemOperationMenuPatch] 找到LootView作为sourceElement");
				}
			}
			catch (Exception ex)
			{
				Logger.Warning("[ItemOperationMenuPatch] 无法获取LootView: " + ex.Message);
			}
			Logger.Info(string.Format("[ItemOperationMenuPatch] 打开求购发布面板: {0} (从市场打开: {1})", targetItem.DisplayName, wasOpenedFromMarket));
			PurchaseOrderCreationPanel.Show(targetItem, sourceElement, wasOpenedFromMarket);
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] ❌ ExecutePurchaseOrderLogicInternal失败: {0}", arg));
		}
	}

	private static bool ValidateItemForPurchaseOrder(Item item)
	{
		try
		{
			if (item.TypeID == 451)
			{
				NotificationService.ShowNotification(LocalizationManager.GetText("purchase_order.error_cash", "无法求购现金物品"), playSound: false);
				Logger.Info("[ItemOperationMenuPatch] 拒绝求购：现金物品");
				return false;
			}
			return true;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] 验证求购物品失败: {0}", arg));
			return false;
		}
	}

	private static void OnPurchaseOrderClicked()
	{
		try
		{
			Logger.Info("[ItemOperationMenuPatch] 求购按钮被点击");
			if (_currentMenuInstance == null)
			{
				Logger.Error("[ItemOperationMenuPatch] _currentMenuInstance is null");
				return;
			}
			PropertyInfo property = typeof(ItemOperationMenu).GetProperty("TargetItem", BindingFlags.Instance | BindingFlags.NonPublic);
			if (property == null)
			{
				Logger.Error("[ItemOperationMenuPatch] TargetItem property not found");
				return;
			}
			Item item = property.GetValue(_currentMenuInstance) as Item;
			if (item == null)
			{
				Logger.Error("[ItemOperationMenuPatch] targetItem is null");
				return;
			}
			Logger.Info(string.Format("[ItemOperationMenuPatch] 尝试发布求购订单: {0} (TypeID: {1})", item.DisplayName, item.TypeID));
			if (!ValidateItemForPurchaseOrder(item))
			{
				return;
			}
			if (_currentMenuInstance != null)
			{
				_currentMenuInstance.Close();
			}
			DuckMarketView_NoteClone instance = DuckMarketView_NoteClone.Instance;
			bool wasOpenedFromMarket = instance != null && instance.open;
			if (wasOpenedFromMarket)
			{
				Logger.Info("[ItemOperationMenuPatch] 从市场界面打开求购，先关闭市场");
				instance.Close();
			}
			if (ListingCreationPanel.Instance != null && ListingCreationPanel.Instance.open)
			{
				Logger.Info("[ItemOperationMenuPatch] 打开求购前，先关闭上架界面");
				ListingCreationPanel.Instance.Close();
			}
			ManagedUIElement sourceElement = null;
			try
			{
				LootView instance2 = LootView.Instance;
				if (instance2 != null)
				{
					sourceElement = instance2;
					Logger.Verbose("[ItemOperationMenuPatch] 找到LootView作为sourceElement");
				}
			}
			catch (Exception ex)
			{
				Logger.Warning("[ItemOperationMenuPatch] 无法获取LootView: " + ex.Message);
			}
			PurchaseOrderCreationPanel.Show(item, sourceElement, wasOpenedFromMarket);
			Logger.Info("[ItemOperationMenuPatch] ✅ 求购发布面板已打开: " + item.DisplayName);
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemOperationMenuPatch] 求购按钮点击处理失败: {0}", arg));
			NotificationService.ShowNotification("求购功能出错", playSound: false, NotificationStyleCustomizer.NotificationType.Error);
		}
	}
}





