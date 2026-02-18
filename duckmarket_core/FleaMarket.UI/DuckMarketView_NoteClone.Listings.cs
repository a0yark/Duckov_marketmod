using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using DuckMarket;
using DuckMarket.Core;
using DuckMarket.Models;
using DuckMarket.Network;
using DuckMarket.Patches;
using DuckMarket.Services;
using DuckMarket.UI;
using Duckov.BlackMarkets.UI;
using Duckov.Economy;
using Duckov.NoteIndexs;
using Duckov.UI;
using Duckov.UI.Animations;
using Duckov.UI.Inventories;
using Duckov.Utilities;
using ItemStatsSystem;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FleaMarket.UI;

public partial class DuckMarketView_NoteClone
{
	private async UniTaskVoid LoadListingsAsync()
	{
		try
		{
			int skip = _currentPage * 10;
			string searchQuery = string.IsNullOrWhiteSpace(_currentSearchText) ? null : _currentSearchText;
			DuckMarket.Logger.Verbose(string.Format("[DuckMarket] 📝 加载listings数据... (page: {0}, search: '{1}', myListingsOnly: {2}, filterTypeId: {3}, sortBy: {4})", _currentPage, searchQuery, _isMyListingsMode, _filterItemTypeId, _filterSortBy));
			var (list, totalCount) = await ApiClient.GetListingsAsync(searchQuery, _filterItemTypeId, _filterSortBy, _isMyListingsMode, skip);
			if (list != null)
			{
				_listings = list;
				_totalItems = totalCount;
				_totalPages = (int)Math.Ceiling((double)totalCount / 10.0);
				DuckMarket.Logger.Verbose(string.Format("[DuckMarket] ✅ 加载了 {0} 个商品 (总共: {1}, 页码: {2}/{3})", _listings.Count, totalCount, _currentPage + 1, _totalPages));
				UpdatePaginationButtons();
				RefreshEntries();
			}
			else
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 加载listings失败");
				_listings.Clear();
				_totalItems = 0;
				_totalPages = 0;
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 加载listings异常: {0}", arg));
			_listings.Clear();
			_totalItems = 0;
			_totalPages = 0;
		}
		finally
		{
		}
	}

	public Listing GetListingForEntry(NoteIndexView_Entry entry)
	{
		if (!_entryListings.TryGetValue(entry, out Listing value))
		{
			return null;
		}
		return value;
	}

	public void SetItemTypeFilter(int? itemTypeId, string itemName = null)
	{
		_filterItemTypeId = itemTypeId;
		_filterItemName = itemName;
		_currentPage = 0;
	}

	public void UpdateListings(List<Listing> newListings, int total, int? itemTypeId = null, string sortBy = "created_at", string itemName = null)
	{
		try
		{
			DuckMarket.Logger.Info(string.Format("[DuckMarket] UpdateListings: {0} listings (当前页), total={1}, itemTypeId={2}, sortBy={3}, itemName={4}", newListings.Count, total, itemTypeId, sortBy, itemName));
			_filterItemTypeId = itemTypeId;
			_filterItemName = itemName;
			_filterSortBy = sortBy;
			_listings.Clear();
			_listings.AddRange(newListings);
			_totalItems = total;
			_totalPages = (int)Math.Ceiling((double)total / 10.0);
			_currentPage = 0;
			UpdatePaginationButtons();
			RefreshEntries();
			DuckMarket.Logger.Info(string.Format("[DuckMarket] ✅ Listings已更新 (总共: {0}, 页码: {1}/{2})", total, _currentPage + 1, _totalPages));
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ UpdateListings失败: {0}", arg));
		}
	}

	private void UpdateNoEntryIndicatorText(string itemName = null)
	{
		try
		{
			if (_noEntryIndicator != null)
			{
				TextMeshProUGUI componentInChildren = _noEntryIndicator.GetComponentInChildren<TextMeshProUGUI>(includeInactive: true);
				if (componentInChildren != null)
				{
					string noEntryText = GetNoEntryIndicatorMessage(itemName);
					componentInChildren.text = noEntryText;
					DuckMarket.Logger.Verbose("[DuckMarket] ✅ 更新空提示文本: " + noEntryText);
				}
				else
				{
					DuckMarket.Logger.Warning("[DuckMarket] ⚠️ NoEntryIndicator没有TextMeshProUGUI组件");
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ UpdateNoEntryIndicatorText失败: {0}", arg));
		}
	}

	private string GetNoEntryIndicatorMessage(string itemName)
	{
		if (_isPurchaseOrderMode)
		{
			if (_isMyListingsMode)
			{
				return LocalizationManager.GetText("market.no_my_purchase_orders", "No purchase orders");
			}
			if (string.IsNullOrEmpty(itemName))
			{
				return LocalizationManager.GetText("market.no_purchase_orders", "No purchase orders available");
			}
			return LocalizationManager.GetTextFormatted("market.purchase_order_not_found", "No purchase orders for {0}", itemName);
		}
		if (_isMyListingsMode)
		{
			return LocalizationManager.GetText("market.no_my_sell_listings", "No sell listings");
		}
		if (string.IsNullOrEmpty(itemName))
		{
			return LocalizationManager.GetText("market.no_listings", "No listings available");
		}
		return LocalizationManager.GetTextFormatted("market.item_not_found", "No listings found for {0}", itemName);
	}

	private void RefreshEntries()
	{
		try
		{
			ClearAllEntries();
			_modItemEntries.Clear();
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 已清空MOD商品标记");
			_filteredListings = new List<Listing>(_listings);
			if (_listings.Count == 0)
			{
				if (_noEntryIndicator != null)
				{
					_noEntryIndicator.SetActive(value: true);
					if (_filterItemTypeId.HasValue && !string.IsNullOrEmpty(_filterItemName))
					{
						UpdateNoEntryIndicatorText(_filterItemName);
					}
				}
			}
			else
			{
				if (_noEntryIndicator != null)
				{
					_noEntryIndicator.SetActive(value: false);
				}
				RefreshEntriesAsync().Forget();
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ RefreshEntries失败: {0}", arg));
		}
	}

	private async UniTaskVoid RefreshEntriesAsync()
	{
		try
		{
			for (int i = 0; i < _listings.Count; i++)
			{
				Listing listing = _listings[i];
				NoteIndexView_Entry noteIndexView_Entry = _entryPool.Get();
				SetupEntry(noteIndexView_Entry, listing, i + 1);
				_activeEntries.Add(noteIndexView_Entry);
				if ((i + 1) % 3 == 0)
				{
					await UniTask.Yield();
				}
			}
			DuckMarket.Logger.Verbose(string.Format("[DuckMarket] ✅ 创建了 {0} 个Entry", _activeEntries.Count));
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ RefreshEntriesAsync失败: {0}", arg));
		}
	}

	private void SetupEntry(NoteIndexView_Entry entry, Listing listing, int index)
	{
		try
		{
			_entryListings[entry] = listing;
			Type typeFromHandle = typeof(NoteIndexView_Entry);
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.NonPublic;
			string itemDisplayName = GetItemDisplayName(listing.item_type_id, listing.item_name);
			FieldInfo field = typeFromHandle.GetField("titleText", bindingAttr);
			if (field != null)
			{
				TextMeshProUGUI textMeshProUGUI = field.GetValue(entry) as TextMeshProUGUI;
				if (textMeshProUGUI != null)
				{
					textMeshProUGUI.text = itemDisplayName;
					int length = itemDisplayName.Length;
					if (length <= 10)
					{
						textMeshProUGUI.fontSize = 32f;
					}
					else if (length <= 15)
					{
						textMeshProUGUI.fontSize = 28f;
					}
					else if (length <= 20)
					{
						textMeshProUGUI.fontSize = 24f;
					}
					else
					{
						textMeshProUGUI.fontSize = 20f;
					}
					textMeshProUGUI.enableWordWrapping = false;
					textMeshProUGUI.overflowMode = TextOverflowModes.Ellipsis;
				}
			}
			FieldInfo field2 = typeFromHandle.GetField("indexText", bindingAttr);
			if (field2 != null)
			{
				TextMeshProUGUI textMeshProUGUI2 = field2.GetValue(entry) as TextMeshProUGUI;
				if (textMeshProUGUI2 != null)
				{
					textMeshProUGUI2.text = "";
					textMeshProUGUI2.enabled = false;
				}
			}
			FieldInfo field3 = typeFromHandle.GetField("highlightIndicator", bindingAttr);
			if (field3 != null)
			{
				GameObject gameObject = field3.GetValue(entry) as GameObject;
				if (gameObject != null)
				{
					gameObject.SetActive(value: false);
				}
			}
			FieldInfo field4 = typeFromHandle.GetField("notReadIndicator", bindingAttr);
			if (field4 != null)
			{
				GameObject gameObject2 = field4.GetValue(entry) as GameObject;
				if (gameObject2 != null)
				{
					gameObject2.SetActive(value: false);
				}
			}
			Note value = new Note
			{
				key = string.Format("listing_{0}", listing.id)
			};
			FieldInfo field5 = typeFromHandle.GetField("note", bindingAttr);
			if (field5 != null)
			{
				field5.SetValue(entry, value);
			}
			FieldInfo field6 = typeFromHandle.GetField("onClicked", bindingAttr);
			if (field6 != null)
			{
				field6.SetValue(entry, new Action<NoteIndexView_Entry>(OnEntryClicked));
			}
			if (entry.gameObject != null)
			{
				entry.gameObject.SetActive(value: true);
				Graphic[] componentsInChildren = entry.GetComponentsInChildren<Graphic>();
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].raycastTarget = true;
				}
			}
			AdjustEntryHeight(entry);
			RectTransform component = entry.GetComponent<RectTransform>();
			float offsetX = Mathf.Clamp(((component != null) ? component.rect.height : 160f) - 40f, 80f, 120f) + 32f;
			AdjustEntryTextPosition(entry, offsetX);
			AddItemDisplayToEntryAsync(entry, listing, index).Forget();
			AddMoneyDisplayToEntry(entry, listing);
			AddExpirationTimeToEntry(entry, listing);
			AddSellerNameToEntry(entry, listing);
			AddDealButtonToEntry(entry, listing);
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ SetupEntry失败: {0}", arg));
		}
	}

	private void AdjustEntryHeight(NoteIndexView_Entry entry)
	{
		try
		{
			RectTransform component = entry.GetComponent<RectTransform>();
			if (component == null)
			{
				return;
			}
			if (_entryOriginalHeights.ContainsKey(entry))
			{
				float y = _entryOriginalHeights[entry] * 2f;
				component.sizeDelta = new Vector2(component.sizeDelta.x, y);
				return;
			}
			float originalHeight = component.sizeDelta.y;
			if (originalHeight <= 0f)
			{
				originalHeight = 80f;
			}
			_entryOriginalHeights[entry] = originalHeight;
			float y2 = originalHeight * 2f;
			component.sizeDelta = new Vector2(component.sizeDelta.x, y2);
			LayoutElement component2 = entry.GetComponent<LayoutElement>();
			if (component2 != null && component2.preferredHeight > 0f)
			{
				float preferredHeight = component2.preferredHeight;
				component2.preferredHeight = preferredHeight * 2f;
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ AdjustEntryHeight失败: {0}", arg));
		}
	}

	private void AdjustEntryTextPosition(NoteIndexView_Entry entry, float offsetX)
	{
		try
		{
			Type typeFromHandle = typeof(NoteIndexView_Entry);
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.NonPublic;
			FieldInfo field = typeFromHandle.GetField("titleText", bindingAttr);
			if (field != null)
			{
				TextMeshProUGUI textMeshProUGUI = field.GetValue(entry) as TextMeshProUGUI;
				if (textMeshProUGUI != null)
				{
					RectTransform component = textMeshProUGUI.GetComponent<RectTransform>();
					if (component != null)
					{

						component.anchoredPosition = new Vector2(130f, 10f);
					}
				}
			}
			FieldInfo field2 = typeFromHandle.GetField("indexText", bindingAttr);
			if (!(field2 != null))
			{
				return;
			}
			TextMeshProUGUI textMeshProUGUI2 = field2.GetValue(entry) as TextMeshProUGUI;
			if (textMeshProUGUI2 != null)
			{
				RectTransform component2 = textMeshProUGUI2.GetComponent<RectTransform>();
				if (component2 != null)
				{
					component2.anchoredPosition = new Vector2(offsetX, component2.anchoredPosition.y);
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ AdjustEntryTextPosition失败: {0}", arg));
		}
	}

	private async UniTaskVoid AddItemDisplayToEntryAsync(NoteIndexView_Entry entry, Listing listing, int index)
	{

		try
		{
			if (_itemDisplayPool == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ ItemDisplay对象池未初始化，跳过物品格子显示");
				return;
			}
			ItemDisplay itemDisplay = _itemDisplayPool.Get(entry.transform);
			if (itemDisplay == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 无法从对象池获取ItemDisplay");
				return;
			}
			_entryItemDisplays[entry] = itemDisplay;
			RectTransform component = itemDisplay.GetComponent<RectTransform>();
			if (component != null)
			{
				component.anchorMin = new Vector2(0f, 0.5f);
				component.anchorMax = new Vector2(0f, 0.5f);
				component.pivot = new Vector2(0.5f, 0.5f);
				RectTransform component2 = entry.GetComponent<RectTransform>();
				float iconSize = Mathf.Clamp(((component2 != null) ? component2.rect.height : 160f) - 50f, 70f, 100f);
				component.anchoredPosition = new Vector2(iconSize / 2f + 16f, 0f);
				component.sizeDelta = new Vector2(iconSize, iconSize);
			}
			Item item = await CreateItemFromListingAsync(listing);
			if (item == null)
			{
				DuckMarket.Logger.Warning(string.Format("[DuckMarket] ⚠️ 无法创建Item (item_type_id={0}), 标记为MOD商品，使用占位图标 (ID:174)", listing.item_type_id));
				_modItemEntries.Add(entry);
				try
				{
					item = await ItemAssetsCollection.InstantiateAsync(174);
					if (item == null)
					{
						DuckMarket.Logger.Error("[DuckMarket] ❌ 无法创建占位物品 (ID:174)");
						return;
					}
					try
					{
						MethodInfo method = typeof(Item).GetMethod("SetInt", BindingFlags.Instance | BindingFlags.Public, null, new Type[3]
						{
							typeof(string),
							typeof(int),
							typeof(bool)
						}, null);
						if (method != null)
						{
							method.Invoke(item, new object[3]
							{
								"Count",
								listing.quantity,
								true
							});
							DuckMarket.Logger.Verbose(string.Format("[DuckMarket] ✅ 使用占位物品 (ID:174) 显示，通过反射设置数量: {0}", listing.quantity));
						}
						else
						{
							DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 未找到SetInt方法，无法设置占位物品数量");
						}
					}
					catch (Exception ex)
					{
						DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 设置占位物品数量失败: " + ex.Message);
					}
				}
				catch (Exception arg)
				{
					DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 创建占位物品失败: {0}", arg));
					return;
				}
			}
			PreDisableItemDisplayName(itemDisplay);
			itemDisplay.Setup(item);
			HideItemDisplayNameText(itemDisplay);
			ForceShowItemDisplayQuantity(itemDisplay, listing.quantity);
			itemDisplay.gameObject.SetActive(value: true);
		}
		catch (Exception arg2)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ AddItemDisplayToEntry失败: {0}", arg2));
		}
	}

	private void PreDisableItemDisplayName(ItemDisplay itemDisplay)
	{
		try
		{
			if (itemDisplay == null)
			{
				return;
			}
			Type typeFromHandle = typeof(ItemDisplay);
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.NonPublic;
			FieldInfo field = typeFromHandle.GetField("nameText", bindingAttr);
			if (field != null)
			{
				TextMeshProUGUI textMeshProUGUI = field.GetValue(itemDisplay) as TextMeshProUGUI;
				if (textMeshProUGUI != null)
				{
					textMeshProUGUI.enabled = false;
				}
			}
		}
		catch (Exception ex)
		{
			DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ PreDisableItemDisplayName失败: " + ex.Message);
		}
	}

	private void HideItemDisplayNameText(ItemDisplay itemDisplay)
	{
		try
		{
			if (itemDisplay == null)
			{
				return;
			}
			Type typeFromHandle = typeof(ItemDisplay);
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.NonPublic;
			FieldInfo field = typeFromHandle.GetField("nameContainer", bindingAttr);
			if (field != null)
			{
				GameObject gameObject = field.GetValue(itemDisplay) as GameObject;
				if (gameObject != null)
				{
					gameObject.SetActive(value: false);
				}
				return;
			}
			TextMeshProUGUI[] componentsInChildren = itemDisplay.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
			foreach (TextMeshProUGUI textMeshProUGUI in componentsInChildren)
			{
				if (textMeshProUGUI.gameObject.name.Contains("Name") || textMeshProUGUI.gameObject.name.Contains("name") || textMeshProUGUI.gameObject.name.Contains("Title") || textMeshProUGUI.gameObject.name.Contains("title"))
				{
					textMeshProUGUI.gameObject.SetActive(value: false);
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ HideItemDisplayNameText失败: {0}", arg));
		}
	}

	private void ForceShowItemDisplayQuantity(ItemDisplay itemDisplay, int quantity)
	{
		try
		{
			if (itemDisplay == null)
			{
				return;
			}
			Type typeFromHandle = typeof(ItemDisplay);
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.NonPublic;
			FieldInfo field = typeFromHandle.GetField("countGameObject", bindingAttr);
			GameObject gameObject = null;
			if (field != null)
			{
				gameObject = field.GetValue(itemDisplay) as GameObject;
				if (gameObject != null)
				{
					gameObject.SetActive(value: true);
					RectTransform component = gameObject.GetComponent<RectTransform>();
					if (component != null)
					{
						Vector2 sizeDelta = component.sizeDelta;
						component.sizeDelta = new Vector2(Mathf.Max(sizeDelta.x * 1.5f, 45f), Mathf.Max(sizeDelta.y * 1.5f, 30f));
					}
				}
			}
			FieldInfo field2 = typeFromHandle.GetField("countText", bindingAttr);
			if (field2 != null)
			{
				TextMeshProUGUI textMeshProUGUI = field2.GetValue(itemDisplay) as TextMeshProUGUI;
				if (textMeshProUGUI != null)
				{

					textMeshProUGUI.text = quantity.ToString();
					textMeshProUGUI.color = new Color(1f, 1f, 1f, 1f);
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
				}
				else
				{
					DuckMarket.Logger.Warning("[DuckMarket] ⚠️ countText为null");
				}
			}
			else
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 找不到countText字段");
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ ForceShowItemDisplayQuantity失败: {0}", arg));
		}
	}

	private string GetItemDisplayName(int itemTypeId, string fallbackName)
	{
		try
		{
			ItemMetaData metaData = ItemAssetsCollection.GetMetaData(itemTypeId);
			if (!string.IsNullOrEmpty(metaData.DisplayName))
			{
				DuckMarket.Logger.Verbose("[DuckMarket] 📦 使用游戏内物品名字: " + metaData.DisplayName);
				return metaData.DisplayName;
			}
		}
		catch (Exception ex)
		{
			DuckMarket.Logger.Warning(string.Format("[DuckMarket] ⚠️ 获取游戏内物品名字失败 (ID={0}): {1}", itemTypeId, ex.Message));
		}
		string fallbackDisplayName = fallbackName ?? "未知物品";
		DuckMarket.Logger.Verbose("[DuckMarket] 📦 使用接口物品名字: " + fallbackDisplayName);
		return fallbackDisplayName;
	}

	private async UniTask<Item> CreateItemFromListingAsync(Listing listing)
	{
		try
		{
			Item item = await ItemAssetsCollection.InstantiateAsync(listing.item_type_id);
			if (item == null)
			{
				DuckMarket.Logger.Warning(string.Format("[DuckMarket] ⚠️ Failed to create item for item_type_id={0}", listing.item_type_id));
				return null;
			}
			try
			{
				MethodInfo method = typeof(Item).GetMethod("SetInt", BindingFlags.Instance | BindingFlags.Public, null, new Type[3]
				{
					typeof(string),
					typeof(int),
					typeof(bool)
				}, null);
				if (method != null)
				{
					method.Invoke(item, new object[3]
					{
						"Count",
						listing.quantity,
						true
					});
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket] ✅ 使用SetInt绕过限制，设置数量为 {0}", listing.quantity));
				}
				else
				{
					item.StackCount = listing.quantity;
					DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 未找到SetInt方法，使用StackCount setter（可能被限制）");
				}
			}
			catch (Exception ex)
			{
				DuckMarket.Logger.Warning(string.Format("[DuckMarket] ⚠️ 无法设置物品数量为 {0}: {1}", listing.quantity, ex.Message));
			}
			if (listing.durability.HasValue)
			{
				item.Durability = listing.durability.Value;
			}
			if (item.UseDurability && listing.durability_loss.HasValue)
			{
				item.DurabilityLoss = listing.durability_loss.Value;
			}
			DuckMarket.Logger.Verbose(string.Format("[DuckMarket] ✅ 创建Item: {0} x{1}, durability={2}", item.DisplayName, item.StackCount, item.Durability));
			return item;
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ CreateItemFromListingAsync失败: {0}", arg));
			return null;
		}
	}

	private void OnEntryClicked(NoteIndexView_Entry entry)
	{
		try
		{
			string entryKey = typeof(NoteIndexView_Entry).GetProperty("key")?.GetValue(entry) as string;
			int listingId = -1;
			if (!string.IsNullOrEmpty(entryKey) && entryKey.StartsWith("listing_"))
			{
				int.TryParse(entryKey.Substring(8), out listingId);
			}
			Listing listing = _listings.FirstOrDefault((Listing l) => l.id == listingId);
			string listingSummary = (listing != null) ? string.Format("{0} x{1} @ {2:N0}", listing.item_name, listing.quantity, listing.price) : "未知";
			DuckMarket.Logger.Info(string.Format("[DuckMarket] 🖱️ Entry被点击: {0} (ID: {1})", listingSummary, listingId));
			UpdateAllEntriesHighlight(entry);
			if (listing != null)
			{
				DuckMarket.Logger.Verbose(string.Format("[DuckMarket] 📄 商品详情: {0} x{1}, 单价={2:N0}, 卖家={3}", listing.item_name, listing.quantity, listing.price, listing.seller_name ?? "未知"));
			}
		}
		catch (Exception arg2)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ OnEntryClicked失败: {0}", arg2));
		}
	}

	private void UpdateAllEntriesHighlight(NoteIndexView_Entry selectedEntry)
	{
		try
		{
			Type typeFromHandle = typeof(NoteIndexView_Entry);
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.NonPublic;
			FieldInfo field = typeFromHandle.GetField("highlightIndicator", bindingAttr);
			if (field == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 找不到highlightIndicator字段");
				return;
			}
			foreach (NoteIndexView_Entry activeEntry in _activeEntries)
			{
				GameObject gameObject = field.GetValue(activeEntry) as GameObject;
				if (!(gameObject != null))
				{
					continue;
				}
				bool isSelectedEntry = activeEntry == selectedEntry;
				gameObject.SetActive(isSelectedEntry);
				if (isSelectedEntry)
				{
					Image component = gameObject.GetComponent<Image>();
					if (component != null)
					{
						component.color = new Color(0.8f, 0.5f, 0.2f, 0.6f);
					}
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ UpdateAllEntriesHighlight失败: {0}", arg));
		}
	}

	private void AddMoneyDisplayToEntry(NoteIndexView_Entry entry, Listing listing)
	{
		try
		{
			if (_entryCostDisplays.TryGetValue(entry, out GameObject value))
			{
				if (value != null)
				{
					UnityEngine.Object.Destroy(value);
				}
				_entryCostDisplays.Remove(entry);
			}
			Type typeFromHandle = typeof(NoteIndexView_Entry);
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.NonPublic;
			FieldInfo field = typeFromHandle.GetField("titleText", bindingAttr);
			if (field == null)
			{
				return;
			}
			TextMeshProUGUI textMeshProUGUI = field.GetValue(entry) as TextMeshProUGUI;
			if (textMeshProUGUI == null)
			{
				return;
			}
			RectTransform component = textMeshProUGUI.GetComponent<RectTransform>();
			if (component == null)
			{
				return;
			}
			RectTransform rectTransform = component.parent as RectTransform;
			if (rectTransform == null)
			{
				return;
			}
			if (_costDisplayPrefab == null)
			{
				CostDisplay[] array = UnityEngine.Object.FindObjectsOfType<CostDisplay>(includeInactive: true);
				if (array == null || array.Length == 0)
				{
					DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 找不到CostDisplay，无法添加钱币显示");
					return;
				}
				_costDisplayPrefab = array[0].gameObject;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(_costDisplayPrefab, rectTransform, worldPositionStays: false);
			gameObject.name = "CostDisplay_Price";
			CostDisplay component2 = gameObject.GetComponent<CostDisplay>();
			if (component2 == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 克隆的CostDisplay没有CostDisplay组件");
				UnityEngine.Object.Destroy(gameObject);
				return;
			}
			RectTransform component3 = gameObject.GetComponent<RectTransform>();
			if (component3 != null)
			{
				component3.anchorMin = new Vector2(1f, 0.5f);
				component3.anchorMax = new Vector2(1f, 0.5f);
				component3.pivot = new Vector2(1f, 0.5f);
				component3.anchoredPosition = new Vector2(-420f, 0f);
				component3.sizeDelta = new Vector2(180f, 100f);
			}
			Cost cost = new Cost
			{
				money = listing.price,
				items = null
			};
			component2.Setup(cost);
			FieldInfo field2 = component2.GetType().GetField("money", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field2 != null)
			{
				TextMeshProUGUI textMeshProUGUI2 = field2.GetValue(component2) as TextMeshProUGUI;
				if (textMeshProUGUI2 != null)
				{
					textMeshProUGUI2.fontSize = 28f;
					textMeshProUGUI2.enableAutoSizing = false;
					textMeshProUGUI2.alignment = TextAlignmentOptions.BottomRight;
					textMeshProUGUI2.overflowMode = TextOverflowModes.Truncate;
				}
			}
			if (gameObject.transform.Find("PriceLabel") == null)
			{
				GameObject obj = new GameObject("PriceLabel");
				obj.transform.SetParent(gameObject.transform, worldPositionStays: false);
				TextMeshProUGUI textMeshProUGUI3 = obj.AddComponent<TextMeshProUGUI>();
				textMeshProUGUI3.text = LocalizationStrings.GetPerItemLabel();
				textMeshProUGUI3.fontSize = 12f;
				textMeshProUGUI3.alignment = TextAlignmentOptions.Center;
				textMeshProUGUI3.color = new Color(0.6f, 0.6f, 0.6f, 0.8f);
				RectTransform component4 = obj.GetComponent<RectTransform>();
				component4.anchorMin = new Vector2(0.5f, 0f);
				component4.anchorMax = new Vector2(0.5f, 0f);
				component4.pivot = new Vector2(0.5f, 1f);
				component4.anchoredPosition = new Vector2(0f, -25f);
				component4.sizeDelta = new Vector2(80f, 16f);
				LayoutElement layoutElement = obj.AddComponent<LayoutElement>();
				layoutElement.preferredHeight = 16f;
				layoutElement.preferredWidth = 80f;
				obj.SetActive(value: true);
			}
			_entryCostDisplays[entry] = gameObject;
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ AddMoneyDisplayToEntry失败: {0}", arg));
		}
	}

	private void AddExpirationTimeToEntry(NoteIndexView_Entry entry, Listing listing)
	{
		try
		{
			if (listing == null || string.IsNullOrEmpty(listing.expires_at))
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ Listing或expires_at为null，跳过剩余时间显示");
				return;
			}
			RectTransform component = entry.GetComponent<RectTransform>();
			if (component == null)
			{
				return;
			}
			GameObject gameObject = new GameObject("ExpirationTime");
			gameObject.transform.SetParent(component, worldPositionStays: false);
			RectTransform rectTransform = gameObject.AddComponent<RectTransform>();
			rectTransform.anchorMin = new Vector2(1f, 0.5f);
			rectTransform.anchorMax = new Vector2(1f, 0.5f);
			rectTransform.pivot = new Vector2(1f, 0.5f);
			rectTransform.anchoredPosition = new Vector2(-240f, 0f);
			rectTransform.sizeDelta = new Vector2(100f, 80f);
			TextMeshProUGUI textMeshProUGUI = gameObject.AddComponent<TextMeshProUGUI>();
			textMeshProUGUI.fontSize = 26f;
			textMeshProUGUI.alignment = TextAlignmentOptions.Center;
			int remainingSeconds = listing.remaining_seconds;
			if (remainingSeconds > 0)
			{
				textMeshProUGUI.color = new Color(1f, 0.8f, 0.2f, 1f);
				if (remainingSeconds >= 3600)
				{
					int hours = remainingSeconds / 3600;
					int minutes = remainingSeconds % 3600 / 60;
					textMeshProUGUI.text = string.Format("{0}h {1}m", hours, minutes);
				}
				else if (remainingSeconds >= 60)
				{
					int minutes = remainingSeconds / 60;
					int seconds = remainingSeconds % 60;
					textMeshProUGUI.text = string.Format("{0}m {1}s", minutes, seconds);
				}
				else
				{
					textMeshProUGUI.text = string.Format("{0}s", remainingSeconds);
				}
			}
			else
			{
				textMeshProUGUI.text = LocalizationStrings.GetExpiredLabel();
				textMeshProUGUI.color = new Color(1f, 0.2f, 0.2f, 1f);
			}
			_entryExpirationTimes[entry] = gameObject;
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ AddExpirationTimeToEntry失败: {0}", arg));
		}
	}

	private void AddSellerNameToEntry(NoteIndexView_Entry entry, Listing listing)
	{
		try
		{
			if (listing == null || string.IsNullOrEmpty(listing.seller_name))
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ Listing或seller_name为null，跳过卖家昵称显示");
				return;
			}
			Type typeFromHandle = typeof(NoteIndexView_Entry);
			BindingFlags bindingAttr = BindingFlags.Instance | BindingFlags.NonPublic;
			FieldInfo field = typeFromHandle.GetField("titleText", bindingAttr);
			if (field == null)
			{
				return;
			}
			TextMeshProUGUI textMeshProUGUI = field.GetValue(entry) as TextMeshProUGUI;
			if (!(textMeshProUGUI == null))
			{
				RectTransform component = textMeshProUGUI.GetComponent<RectTransform>();
				if (!(component == null))
				{
					GameObject gameObject = new GameObject("SellerName");
					gameObject.transform.SetParent(component.parent, worldPositionStays: false);
					RectTransform rectTransform = gameObject.AddComponent<RectTransform>();
					rectTransform.anchorMin = new Vector2(0f, 0.5f);
					rectTransform.anchorMax = new Vector2(0f, 0.5f);
					rectTransform.pivot = new Vector2(0f, 1f);
					rectTransform.anchoredPosition = new Vector2(172f, -10f);
					rectTransform.sizeDelta = new Vector2(300f, 20f);
					TextMeshProUGUI textMeshProUGUI2 = gameObject.AddComponent<TextMeshProUGUI>();
					string sellerLabel = LocalizationStrings.GetSellerLabel();
					textMeshProUGUI2.text = sellerLabel + ": " + listing.seller_name;
					textMeshProUGUI2.fontSize = 16f;
					textMeshProUGUI2.alignment = TextAlignmentOptions.TopLeft;
					textMeshProUGUI2.color = ((ApiClient.CurrentUserId.HasValue && listing.user_id == ApiClient.CurrentUserId.Value) ? new Color(0.3f, 0.6f, 1f, 1f) : new Color(0.7f, 0.7f, 0.7f, 1f));
					_entrySellerNames[entry] = gameObject;
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ AddSellerNameToEntry失败: {0}", arg));
		}
	}

	private void CleanupEntryComponents(NoteIndexView_Entry entry, int listingId)
	{
		if (entry == null)
		{
			return;
		}
		if (_entryDealButtons.ContainsKey(entry))
		{
			Button button = _entryDealButtons[entry];
			if (button != null)
			{
				UnityEngine.Object.Destroy(button.gameObject);
			}
			_entryDealButtons.Remove(entry);
		}
		_listingIdToButton.Remove(listingId);
		if (_entryCostDisplays.ContainsKey(entry))
		{
			GameObject gameObject = _entryCostDisplays[entry];
			if (gameObject != null)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			_entryCostDisplays.Remove(entry);
		}
		if (_entryExpirationTimes.ContainsKey(entry))
		{
			GameObject gameObject2 = _entryExpirationTimes[entry];
			if (gameObject2 != null)
			{
				UnityEngine.Object.Destroy(gameObject2);
			}
			_entryExpirationTimes.Remove(entry);
		}
		if (_entrySoldOutTexts.ContainsKey(entry))
		{
			GameObject gameObject3 = _entrySoldOutTexts[entry];
			if (gameObject3 != null)
			{
				UnityEngine.Object.Destroy(gameObject3);
			}
			_entrySoldOutTexts.Remove(entry);
		}
		DuckMarket.Logger.Verbose(string.Format("[DuckMarket] ✅ 已清理Entry {0} 的所有UI组件", listingId));
	}

	private void ClearAllEntries()
	{
		foreach (GameObject value in _entryCostDisplays.Values)
		{
			if (value != null)
			{
				UnityEngine.Object.Destroy(value);
			}
		}
		_entryCostDisplays.Clear();
		foreach (GameObject value2 in _entryExpirationTimes.Values)
		{
			if (value2 != null)
			{
				UnityEngine.Object.Destroy(value2);
			}
		}
		_entryExpirationTimes.Clear();
		foreach (GameObject value3 in _entrySellerNames.Values)
		{
			if (value3 != null)
			{
				UnityEngine.Object.Destroy(value3);
			}
		}
		_entrySellerNames.Clear();
		foreach (GameObject value4 in _entryDemandQuantities.Values)
		{
			if (value4 != null)
			{
				UnityEngine.Object.Destroy(value4);
			}
		}
		_entryDemandQuantities.Clear();
		if (_itemDisplayPool != null)
		{
			foreach (ItemDisplay value5 in _entryItemDisplays.Values)
			{
				if (value5 != null)
				{
					_itemDisplayPool.Release(value5);
				}
			}
		}
		_entryItemDisplays.Clear();
		_entryListings.Clear();
		foreach (Button value6 in _entryDealButtons.Values)
		{
			if (value6 != null)
			{
				UnityEngine.Object.Destroy(value6.gameObject);
			}
		}
		_entryDealButtons.Clear();
		_listingIdToButton.Clear();
		foreach (GameObject value7 in _entrySoldOutTexts.Values)
		{
			if (value7 != null)
			{
				UnityEngine.Object.Destroy(value7);
			}
		}
		_entrySoldOutTexts.Clear();
		if (_entryPool != null)
		{
			_entryPool.ReleaseAll();
		}
		_activeEntries.Clear();
	}
}


