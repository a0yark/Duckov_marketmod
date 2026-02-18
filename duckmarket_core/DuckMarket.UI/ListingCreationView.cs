using System;
using Cysharp.Threading.Tasks;
using DuckMarket.Core;
using DuckMarket.Models;
using DuckMarket.Network;
using DuckMarket.Services;
using DuckMarket.Validators;
using Duckov.Economy;
using Duckov.UI;
using ItemStatsSystem;
using ItemStatsSystem.Items;
using Saves;
using UnityEngine;

namespace DuckMarket.UI;

public class ListingCreationView : View
{
	private const float ModalWidth = 800f;

	private const float ModalHeight = 850f;

	private string _errorMessage = string.Empty;

	private Texture2D _inputFieldBackgroundTex;

	private bool _isOpen;

	private bool _isSubmitting;

	private ItemStatistics? _itemStatistics;

	private ListingCreationData _listingData;

	private string _priceInputStr = "0";

	private string _quantityInputStr = "1";

	private Texture2D _sectionBackgroundTex;

	public static ListingCreationView Instance => View.GetViewInstance<ListingCreationView>();

	protected override void Awake()
	{
		base.Awake();
		Logger.Info("[ListingCreationView] Awake called - using pure IMGUI");
		_sectionBackgroundTex = MakeTex(2, 2, new Color(0.2f, 0.2f, 0.2f, 0.5f));
		_inputFieldBackgroundTex = MakeTex(2, 2, new Color(0.3f, 0.3f, 0.3f, 1f));
		Logger.Info("[ListingCreationView] Cached textures initialized");
	}

	private new void OnDestroy()
	{
		if (_sectionBackgroundTex != null)
		{
			UnityEngine.Object.Destroy(_sectionBackgroundTex);
		}
		if (_inputFieldBackgroundTex != null)
		{
			UnityEngine.Object.Destroy(_inputFieldBackgroundTex);
		}
		Logger.Info("[ListingCreationView] Cached textures destroyed");
	}

	private void OnGUI()
	{
		if (!_isOpen || _listingData == null)
		{
			return;
		}
		try
		{
			RenderIMGUI();
		}
		catch (Exception exception)
		{
			Logger.Error(string.Format("[ListingCreationView] Error in OnGUI: {0}", exception));
		}
	}

	private void RenderIMGUI()
	{
		ListingCreationData listingData = _listingData;
		if (listingData == null)
		{
			return;
		}
		float panelX = ((float)Screen.width - ModalWidth) / 2f;
		float panelY = ((float)Screen.height - ModalHeight) / 2f;
		Rect panelRect = new Rect(panelX, panelY, ModalWidth, ModalHeight);
		GUI.color = new Color(0f, 0f, 0f, 0.3f);
		GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
		GUI.color = new Color(0.15f, 0.15f, 0.15f, 0.95f);
		GUI.Box(panelRect, string.Empty);
		GUI.color = new Color(1f, 0.85f, 0.2f, 1f);
		GUI.Box(new Rect(panelRect.x - 2f, panelRect.y - 2f, panelRect.width + 4f, panelRect.height + 4f), string.Empty);
		GUI.color = Color.white;
		GUILayout.BeginArea(new Rect(panelRect.x + 30f, panelRect.y + 20f, panelRect.width - 60f, panelRect.height - 40f));
		GUILayout.Space(10f);
		GUIStyle titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 36, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
		titleStyle.normal.textColor = new Color(1f, 0.85f, 0.2f, 1f);
		GUILayout.Label("上架物品", titleStyle);
		GUILayout.Space(30f);
		GUILayout.BeginVertical(new GUIStyle(GUI.skin.box) { padding = new RectOffset(15, 15, 15, 15) });
		if (listingData.Item?.Icon != null)
		{
			GUILayout.BeginHorizontal();
			GUILayout.Box(listingData.Item.Icon.texture, GUILayout.Width(80f), GUILayout.Height(80f));
			GUILayout.Space(8f);
			GUILayout.BeginVertical();
		}
		GUIStyle itemNameStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
		itemNameStyle.normal.textColor = new Color(0.3f, 0.8f, 1f, 1f);
		GUILayout.Label("物品名称: " + listingData.ItemDisplayName, itemNameStyle);
		GUILayout.Label(string.Format("物品类型: {0}", listingData.ItemTypeId));
		if (listingData.Item?.Icon != null)
		{
			GUILayout.EndVertical();
			GUILayout.EndHorizontal();
		}
		if (listingData.Item?.UseDurability == true)
		{
			DrawDurabilityBar(listingData.Item.Durability, listingData.Item.MaxDurability, listingData.Item.DurabilityLoss);
		}
		GUILayout.EndVertical();
		GUILayout.Space(20f);
		DrawInputSection(listingData);
		DrawSummarySection(listingData);
		DrawActionButtons();
		GUILayout.EndArea();
	}

	private void DrawInputSection(ListingCreationData listingData)
	{
		GUIStyle labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
		GUIStyle inputStyle = new GUIStyle(GUI.skin.textField) { fontSize = 18, padding = new RectOffset(10, 10, 8, 8) };
		inputStyle.normal.background = _inputFieldBackgroundTex;
		GUILayout.BeginHorizontal();
		GUILayout.Label("上架数量:", labelStyle, GUILayout.Width(120f));
		_quantityInputStr = GUILayout.TextField(_quantityInputStr, inputStyle, GUILayout.Width(250f), GUILayout.Height(35f));
		if (int.TryParse(_quantityInputStr, out int quantity))
		{
			listingData.Quantity = quantity;
		}
		else if (string.IsNullOrEmpty(_quantityInputStr))
		{
			listingData.Quantity = 0;
		}
		GUILayout.EndHorizontal();
		GUILayout.Space(10f);
		GUILayout.Label(BuildOriginalValueText(listingData), new GUIStyle(GUI.skin.label) { richText = true });
		if (_itemStatistics != null)
		{
			GUILayout.Label("市场最高价: " + FormatNullableValue(_itemStatistics.highest_price));
			GUILayout.Label("最低价: " + FormatNullableValue(_itemStatistics.lowest_price));
			GUILayout.Label("均价: " + FormatNullableValue(_itemStatistics.average_price));
			GUILayout.Label(string.Format("在售数量: {0}", _itemStatistics.listing_count));
		}
		else
		{
			GUILayout.Label("加载市场统计信息中...");
		}
		GUILayout.Space(10f);
		GUILayout.BeginHorizontal();
		GUILayout.Label("单价:", labelStyle, GUILayout.Width(120f));
		_priceInputStr = GUILayout.TextField(_priceInputStr, inputStyle, GUILayout.Width(250f), GUILayout.Height(35f));
		if (decimal.TryParse(_priceInputStr, out decimal price))
		{
			listingData.Price = price;
		}
		else if (string.IsNullOrEmpty(_priceInputStr))
		{
			listingData.Price = 0m;
		}
		GUILayout.EndHorizontal();
	}

	private void DrawSummarySection(ListingCreationData listingData)
	{
		GUILayout.Space(15f);
		GUILayout.Label(string.Format("总价: {0:N0} 金币", listingData.TotalPrice));
		GUILayout.Label(string.Format("税费: {0:N0} 金币", listingData.TaxFee));
		GUILayout.Label(listingData.Item.UseDurability ? "(上架时立即扣除，基于修正后原价计算)" : "(上架时立即扣除)");
		long currentMoney = EconomyManager.Money;
		long taxFeeAmount = (long)listingData.TaxFee;
		bool hasEnoughBalance = currentMoney >= taxFeeAmount;
		GUILayout.Label(string.Format("当前余额: {0:N0} 金币", currentMoney));
		if (!hasEnoughBalance)
		{
			GUILayout.Label(string.Format("(余额不足，还需 {0:N0} 金币)", taxFeeAmount - currentMoney));
		}
		if (!string.IsNullOrEmpty(_errorMessage))
		{
			GUILayout.Label(_errorMessage);
		}
	}

	private void DrawActionButtons()
	{
		GUILayout.FlexibleSpace();
		GUILayout.BeginHorizontal();
		GUILayout.FlexibleSpace();
		GUI.enabled = !_isSubmitting;
		if (GUILayout.Button(_isSubmitting ? "上架中..." : "确认上架", GUILayout.Width(180f), GUILayout.Height(50f)))
		{
			OnConfirmClicked();
		}
		GUI.enabled = true;
		GUILayout.Space(20f);
		if (GUILayout.Button("取消", GUILayout.Width(180f), GUILayout.Height(50f)))
		{
			Close();
		}
		GUILayout.FlexibleSpace();
		GUILayout.EndHorizontal();
	}

	private static void DrawDurabilityBar(float durability, float maxDurability, float durabilityLoss)
	{
		float durabilityRatio = maxDurability > 0f ? durability / maxDurability : 0f;
		float durabilityLossRatio = Mathf.Clamp01(durabilityLoss);
		GUILayout.Space(5f);
		Rect lastRect = GUILayoutUtility.GetLastRect();
		Rect barRect = new Rect(lastRect.x + 10f, lastRect.y + lastRect.height + 5f, 80f, 8f);
		GUI.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
		GUI.DrawTexture(barRect, Texture2D.whiteTexture);
		GUI.color = GetDurabilityColor(durabilityRatio);
		GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width * durabilityRatio, barRect.height), Texture2D.whiteTexture);
		if (durabilityLossRatio > 0f)
		{
			GUI.color = new Color(0.6f, 0.1f, 0.1f, 1f);
			GUI.DrawTexture(new Rect(barRect.x + barRect.width * (1f - durabilityLossRatio), barRect.y, barRect.width * durabilityLossRatio, barRect.height), Texture2D.whiteTexture);
		}
		GUI.color = Color.white;
	}

	private static Color GetDurabilityColor(float durabilityRatio)
	{
		if (durabilityRatio > 0.6f)
		{
			return new Color(0.2f, 0.8f, 0.2f, 1f);
		}
		if (durabilityRatio > 0.3f)
		{
			return new Color(0.9f, 0.7f, 0.2f, 1f);
		}
		return new Color(0.9f, 0.2f, 0.2f, 1f);
	}

	private static string BuildOriginalValueText(ListingCreationData listingData)
	{
		string valueColor = listingData.UseDynamicPricing ? "#90EE90" : "#CCCCCC";
		string deltaText = BuildDynamicPriceDeltaText(listingData);
		if (listingData.Item.UseDurability && listingData.DurabilityPenalty > 0m)
		{
			return string.Format("<color={0}>{1}: {2:N0} 金币</color>{3} <color=#FF8040>(耐久修正: -{4:N0})</color>", valueColor, listingData.OriginalValueLabel, listingData.DurabilityAdjustedOriginalValue, deltaText, listingData.DurabilityPenalty);
		}
		return string.Format("<color={0}>{1}: {2:N0} 金币</color>{3}", valueColor, listingData.OriginalValueLabel, listingData.OriginalValue, deltaText);
	}

	private static string BuildDynamicPriceDeltaText(ListingCreationData listingData)
	{
		if (!listingData.UseDynamicPricing || !listingData.BaseMarketPrice.HasValue || listingData.GameOriginalValue <= 0m)
		{
			return string.Empty;
		}
		decimal priceDeltaPercent = (listingData.BaseMarketPrice.Value - listingData.GameOriginalValue) / listingData.GameOriginalValue * 100m;
		if (priceDeltaPercent > 0.5m)
		{
			return string.Format(" <color=#FF6B6B>↑ +{0:F1}%</color>", priceDeltaPercent);
		}
		if (priceDeltaPercent < -0.5m)
		{
			return string.Format(" <color=#51CF66>↓ {0:F1}%</color>", priceDeltaPercent);
		}
		return string.Empty;
	}

	private static string FormatNullableValue(decimal? value)
	{
		return value.HasValue ? string.Format("{0:N0}", value.Value) : "-";
	}

	private Texture2D MakeTex(int width, int height, Color color)
	{
		Color[] pixels = new Color[width * height];
		for (int index = 0; index < pixels.Length; index++)
		{
			pixels[index] = color;
		}
		Texture2D texture = new Texture2D(width, height);
		texture.SetPixels(pixels);
		texture.Apply();
		return texture;
	}

	protected override void OnOpen()
	{
		base.OnOpen();
		_isOpen = true;
		Logger.Info("[ListingCreationView] OnOpen called - pure IMGUI mode");
	}

	protected override void OnClose()
	{
		base.OnClose();
		_isOpen = false;
		_isSubmitting = false;
		_errorMessage = string.Empty;
		Logger.Info("[ListingCreationView] OnClose called - pure IMGUI mode");
	}

	public void ShowForItem(Item item)
	{
		try
		{
			if (item == null)
			{
				Logger.Error("[ListingCreationView] ShowForItem failed: item is null");
				return;
			}
			Logger.Info("[ListingCreationView] ShowForItem called for: " + item.DisplayName);
			if (item.TypeID == 451)
			{
				Logger.Warning("[ListingCreationView] Cannot list cash items for sale");
				NotificationText.Push("无法上架现金物品");
				return;
			}
			if (item.Inventory != null && !item.Inventory.IsEmpty())
			{
				Logger.Warning("[ListingCreationView] Cannot list items with non-empty containers");
				NotificationText.Push("请先清空容器内的物品再上架");
				return;
			}
			if (item.Slots != null && item.Slots.Count > 0)
			{
				foreach (Slot slot in item.Slots)
				{
					if (slot?.Content != null)
					{
						Logger.Warning("[ListingCreationView] Cannot list items with attachments");
						NotificationText.Push("请先清空容器内的物品再上架");
						return;
					}
				}
			}
			_listingData = ListingCreationData.FromItem(item);
			if (_listingData == null)
			{
				Logger.Error("[ListingCreationView] Failed to create listing data from item");
				return;
			}
			_quantityInputStr = _listingData.Quantity.ToString();
			_priceInputStr = _listingData.Price.ToString();
			LoadMarketStatisticsAsync(item.TypeID).Forget();
			UpdateUI();
			Open();
		}
		catch (Exception exception)
		{
			Logger.Error(string.Format("[ListingCreationView] Error showing view: {0}", exception));
		}
	}

	private async UniTaskVoid LoadMarketStatisticsAsync(int itemTypeId)
	{
		try
		{
			int currentSlot = SavesSystem.CurrentSlot;
			_itemStatistics = await ApiClient.GetItemStatisticsAsync(itemTypeId, _listingData.DurabilityPercent, currentSlot);
			if (_itemStatistics != null)
			{
				_listingData.UpdateDynamicPricing(_itemStatistics);
			}
			else
			{
				Logger.Warning("[ListingCreationView] Failed to load market statistics");
			}
		}
		catch (Exception exception)
		{
			Logger.Error(string.Format("[ListingCreationView] Error loading market statistics: {0}", exception));
			_itemStatistics = null;
		}
	}

	private void UpdateUI()
	{
	}

	private async void OnConfirmClicked()
	{
		if (_isSubmitting)
		{
			Logger.Warning("[ListingCreationView] Already submitting, ignoring click");
			return;
		}
		ListingCreationData listingData = _listingData;
		if (listingData == null)
		{
			_errorMessage = LocalizationManager.GetText("listing.failed_generic");
			return;
		}
		try
		{
			_isSubmitting = true;
			ValidationResult validationResult = ListingCreationValidator.Validate(listingData);
			if (!validationResult.IsValid)
			{
				_errorMessage = validationResult.Message;
				return;
			}
			_errorMessage = string.Empty;
			decimal originalValue = listingData.DurabilityAdjustedOriginalValue;
			if (originalValue < 10m)
			{
				originalValue = listingData.Price;
			}
			int currentSaveSlot = SavesSystem.CurrentSlot;
			float? durability = null;
			float? maxDurability = null;
			float? durabilityLoss = null;
			if (listingData.Item.UseDurability)
			{
				durability = listingData.Item.Durability;
				maxDurability = listingData.Item.MaxDurability;
				durabilityLoss = listingData.Item.DurabilityLoss;
			}
			decimal taxFee = listingData.TaxFee;
			long currentMoney = EconomyManager.Money;
			long taxFeeAmount = (long)taxFee;
			if (currentMoney < taxFeeAmount)
			{
				_errorMessage = string.Format("余额不足！需要 {0:N0} 金币支付税费，当前余额 {1:N0} 金币", taxFeeAmount, currentMoney);
				return;
			}
			(bool isCreated, string errorMessage) = await ApiClient.CreateListingAsync(listingData.ItemTypeId, listingData.ItemDisplayName, listingData.Quantity, listingData.Price, originalValue, currentSaveSlot, taxFee, durability, maxDurability, durabilityLoss);
			if (isCreated)
			{
				EconomyManager.Add(-taxFeeAmount);
				RemoveItemFromInventory();
				string successMessage = LocalizationStrings.GetListingSuccessNotification(listingData.ItemDisplayName, listingData.Quantity);
				NotificationService.ShowNotification(successMessage, playSound: false, NotificationStyleCustomizer.NotificationType.Info);
				Close();
			}
			else
			{
				_errorMessage = errorMessage ?? LocalizationManager.GetText("listing.failed_generic");
			}
		}
		catch (Exception exception)
		{
			Logger.Error(string.Format("[ListingCreationView] Error confirming: {0}", exception));
			_errorMessage = LocalizationManager.GetText("error.generic");
		}
		finally
		{
			_isSubmitting = false;
		}
	}

	private void RemoveItemFromInventory()
	{
		try
		{
			if (_listingData?.Item == null)
			{
				Logger.Error("[ListingCreationView] Cannot remove item: item is null");
				return;
			}
			Item item = _listingData.Item;
			int quantityToRemove = _listingData.Quantity;
			if (item.Stackable && item.StackCount > quantityToRemove)
			{
				item.StackCount -= quantityToRemove;
				return;
			}
			if (item.Stackable)
			{
				item.StackCount = 0;
				return;
			}
			item.Detach();
			UnityEngine.Object.Destroy(item.gameObject);
		}
		catch (Exception exception)
		{
			Logger.Error(string.Format("[ListingCreationView] Error removing item: {0}", exception));
		}
	}

	private void OnCancelClicked()
	{
		Close();
	}
}
