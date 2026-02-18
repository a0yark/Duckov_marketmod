using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DuckMarket.Core;
using DuckMarket.Network;
using Duckov.UI;
using Duckov.Utilities;
using ItemStatsSystem;
using Saves;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.UI;

public class HoverAveragePriceDisplay : MonoBehaviour
{
	private class CacheEntry
	{
		public decimal? Price { get; set; }

		public DateTime Timestamp { get; set; }
	}

	private const float FontSize = 20f;

	private static readonly Color TextColor = new Color(0.6f, 0.8f, 1f, 1f);

	private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10.0);

	private readonly Dictionary<int, CacheEntry> _priceCache = new Dictionary<int, CacheEntry>();

	private CancellationTokenSource _loadCts;

	private int? _activeItemTypeId;

	private TextMeshProUGUI _text;

	private TextMeshProUGUI Text
	{
		get
		{
			if (_text == null)
			{
				_text = UnityEngine.Object.Instantiate(GameplayDataSettings.UIStyle.TemplateTextUGUI);
				_text.fontSize = 20f;
				_text.color = TextColor;
				_text.alignment = TextAlignmentOptions.Left;
				_text.enableWordWrapping = false;
				_text.gameObject.SetActive(value: false);
			}
			return _text;
		}
	}

	private void Awake()
	{
		Logger.Info("[HoverAveragePriceDisplay] Initialized");
	}

	private void OnEnable()
	{
		ItemHoveringUI.onSetupItem += OnSetupItem;
		ItemHoveringUI.onSetupMeta += OnSetupMeta;
	}

	private void OnDisable()
	{
		ItemHoveringUI.onSetupItem -= OnSetupItem;
		ItemHoveringUI.onSetupMeta -= OnSetupMeta;
		CancelPendingRequest();
	}

	private void OnDestroy()
	{
		if (_text != null)
		{
			UnityEngine.Object.Destroy(_text.gameObject);
		}
	}

	private void OnSetupMeta(ItemHoveringUI ui, ItemMetaData data)
	{
		HideText();
		CancelPendingRequest();
	}

	private void OnSetupItem(ItemHoveringUI ui, Item item)
	{
		try
		{
			if (!DuckMarketSettings.ShowRecommendedPrice)
			{
				HideText();
				CancelPendingRequest();
				return;
			}
			if (!FleaMarketState.IsAuthenticated || item == null)
			{
				HideText();
				CancelPendingRequest();
				return;
			}
			_activeItemTypeId = item.TypeID;
			AttachText(ui);
			if (!TryUseCachedValue(item.TypeID))
			{
				CancelPendingRequest();
				_loadCts = new CancellationTokenSource();
				LoadAveragePriceAsync(item, _loadCts.Token).Forget();
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[HoverAveragePriceDisplay] Failed to handle hover setup: {0}", arg));
			HideText();
		}
	}

	private void AttachText(ItemHoveringUI ui)
	{
		TextMeshProUGUI priceText = Text;
		priceText.transform.SetParent(ui.LayoutParent, worldPositionStays: false);
		priceText.transform.localScale = Vector3.one;
		priceText.gameObject.SetActive(value: true);
		priceText.text = GetPricePrefix() + " …";
	}

	private bool TryUseCachedValue(int itemTypeId)
	{
		if (_priceCache.TryGetValue(itemTypeId, out CacheEntry value))
		{
			if (DateTime.UtcNow - value.Timestamp < CacheDuration)
			{
				DisplayPrice(value.Price);
				return true;
			}
			_priceCache.Remove(itemTypeId);
		}
		return false;
	}

	private async UniTaskVoid LoadAveragePriceAsync(Item item, CancellationToken token)
	{
		try
		{
			float durabilityPercent = GetDurabilityPercent(item);
			int currentSlot = SavesSystem.CurrentSlot;
			ItemStatistics itemStatistics = await ApiClient.GetItemStatisticsAsync(item.TypeID, durabilityPercent, currentSlot);
			if (!token.IsCancellationRequested && _activeItemTypeId == item.TypeID)
			{
				decimal? price = itemStatistics?.market_price ?? itemStatistics?.base_market_price;
				_priceCache[item.TypeID] = new CacheEntry
				{
					Price = price,
					Timestamp = DateTime.UtcNow
				};
				DisplayPrice(price);
			}
		}
		catch (Exception arg)
		{
			if (!token.IsCancellationRequested)
			{
				Logger.Error(string.Format("[HoverAveragePriceDisplay] Failed to load average price: {0}", arg));
				DisplayPrice(null);
			}
		}
	}

	private void DisplayPrice(decimal? price)
	{
		if (!(_text == null))
		{
			string pricePrefix = GetPricePrefix();
			string priceText = ((!price.HasValue) ? GetNoDataText() : ("$" + FormatPrice(price.Value)));
			_text.gameObject.SetActive(value: true);
			_text.text = pricePrefix + " " + priceText;
		}
	}

	private void HideText()
	{
		if (_text != null)
		{
			_text.gameObject.SetActive(value: false);
		}
	}

	private void CancelPendingRequest()
	{
		if (_loadCts != null)
		{
			_loadCts.Cancel();
			_loadCts.Dispose();
			_loadCts = null;
		}
	}

	private static float GetDurabilityPercent(Item item)
	{
		if (item == null || !item.UseDurability || item.MaxDurability <= 0f)
		{
			return 100f;
		}
		return Mathf.Clamp(item.Durability / item.MaxDurability * 100f, 0f, 100f);
	}

	private static string FormatPrice(decimal value)
	{
		return ((long)value).ToString("N0");
	}

	private static string GetPricePrefix()
	{
		string marketTitle = LocalizationManager.GetText("market.title", "鸭鸭市场");
		string recommendedPriceLabel = LocalizationManager.GetText("listing_panel.recommended_price", "推荐价格");
		return marketTitle + recommendedPriceLabel;
	}

	private static string GetNoDataText()
	{
		return LocalizationManager.GetText("listing_panel.no_data", "暂无数据");
	}
}




