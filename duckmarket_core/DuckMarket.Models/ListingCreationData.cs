using System;
using DuckMarket.Core;
using DuckMarket.Network;
using ItemStatsSystem;

namespace DuckMarket.Models;

public class ListingCreationData
{
	public Item Item { get; set; }

	public int Quantity { get; set; }

	public int MaxQuantity { get; set; }

	public decimal Price { get; set; }

	public decimal TotalPrice => (decimal)Quantity * Price;

	public bool UseDynamicPricing { get; set; }

	public decimal? BaseMarketPrice { get; set; }

	public decimal? MarketPrice { get; set; }

	public decimal OriginalValue
	{
		get
		{
			if (UseDynamicPricing && BaseMarketPrice.HasValue && BaseMarketPrice.Value > 0m)
			{
				return BaseMarketPrice.Value;
			}
			return GameOriginalValue;
		}
	}

	public decimal GameOriginalValue { get; set; }

	public string OriginalValueLabel
	{
		get
		{
			if (!UseDynamicPricing)
			{
				return "物品原价";
			}
			return "市场参考价";
		}
	}

	public decimal DurabilityAdjustedOriginalValue
	{
		get
		{
			if (UseDynamicPricing && MarketPrice.HasValue && Item.UseDurability)
			{
				return MarketPrice.Value;
			}
			if (!Item.UseDurability)
			{
				return OriginalValue;
			}
			float durabilityRatio = DurabilityPercent / 100f;
			return OriginalValue * (decimal)durabilityRatio;
		}
	}

	public decimal DurabilityPenalty
	{
		get
		{
			if (!Item.UseDurability)
			{
				return 0m;
			}
			return OriginalValue - DurabilityAdjustedOriginalValue;
		}
	}

	public decimal TaxFee => CalculateTax();

	public string MarketId { get; set; }

	public ItemCondition Condition { get; set; }

	public float DurabilityPercent { get; set; }

	public bool IsStackable { get; set; }

	public int ItemTypeId { get; set; }

	public string ItemDisplayName { get; set; }

	public int SaveSlot { get; set; }

	public ListingCreationData()
	{
		Quantity = 1;
		MaxQuantity = 1;
		Price = 0m;
		MarketId = "default";
		Condition = ItemCondition.Good;
		DurabilityPercent = 100f;
		IsStackable = false;
		SaveSlot = 1;
	}

	private decimal CalculateTax()
	{
		if (Quantity <= 0 || Price <= 0m || OriginalValue <= 0m)
		{
			return 0m;
		}
		double adjustedOriginalTotalValue = (double)(DurabilityAdjustedOriginalValue * (decimal)Quantity);
		double listingTotalValue = (double)(Price * (decimal)Quantity);
		double minimumTax = listingTotalValue * 0.05;
		double calculatedTax;
		if (listingTotalValue < adjustedOriginalTotalValue)
		{
			double priceGapFactor = Math.Log10(adjustedOriginalTotalValue / listingTotalValue);
			priceGapFactor = Math.Pow(priceGapFactor, 1.08);
			calculatedTax = adjustedOriginalTotalValue * 0.2 * 4.0 * priceGapFactor * 1.0;
		}
		else
		{
			double premiumFactor = Math.Log10(listingTotalValue / adjustedOriginalTotalValue);
			if (listingTotalValue > adjustedOriginalTotalValue)
			{
				premiumFactor = Math.Pow(premiumFactor, 1.08);
			}
			calculatedTax = listingTotalValue * 0.2 * 4.0 * premiumFactor * 1.0;
		}
		if (calculatedTax < minimumTax)
		{
			calculatedTax = minimumTax;
		}
		if (calculatedTax < 0.0)
		{
			calculatedTax = 0.0;
		}
		return (decimal)Math.Round(calculatedTax, 0);
	}

	public static ListingCreationData FromItem(Item item)
	{
		if (item == null)
		{
			return null;
		}
		float durabilityPercent = 100f;
		if (item.UseDurability && item.MaxDurability > 0f)
		{
			durabilityPercent = item.Durability / item.MaxDurability * 100f;
		}
		int val = ((!item.Stackable) ? 1 : item.StackCount);
		return new ListingCreationData
		{
			Item = item,
			ItemTypeId = item.TypeID,
			ItemDisplayName = item.DisplayName,
			Quantity = Math.Min(val, 1),
			MaxQuantity = Math.Min(val, 999),
			IsStackable = item.Stackable,
			DurabilityPercent = durabilityPercent,
			GameOriginalValue = item.Value,
			UseDynamicPricing = false
		};
	}

	public void UpdateDynamicPricing(ItemStatistics statistics)
	{
		if (statistics == null)
		{
			UseDynamicPricing = false;
		}
		else if (statistics.is_dynamic_pricing_active && statistics.base_market_price.HasValue)
		{
			UseDynamicPricing = true;
			BaseMarketPrice = statistics.base_market_price;
			MarketPrice = statistics.market_price;
			Logger.Info("[ListingCreationData] Dynamic pricing enabled: " + string.Format("base={0}, adjusted={1}, durability={2}%", BaseMarketPrice, MarketPrice, statistics.durability));
		}
		else
		{
			UseDynamicPricing = false;
			BaseMarketPrice = null;
			MarketPrice = null;
			Logger.Info(string.Format("[ListingCreationData] Dynamic pricing not available, using game original value: {0}", GameOriginalValue));
		}
	}

	public ValidationResult Validate()
	{
		if (Item == null)
		{
			return ValidationResult.Error(LocalizationStrings.GetItemNullError());
		}
		if (Quantity <= 0 || Quantity > MaxQuantity)
		{
			return ValidationResult.Error(LocalizationStrings.GetQuantityOutOfRangeError(MaxQuantity));
		}
		if (Price <= 0m)
		{
			return ValidationResult.Error(LocalizationStrings.GetPriceMustBePositiveError());
		}
		if (Price > 1000000m)
		{
			return ValidationResult.Error(LocalizationStrings.GetPriceExceedsOneMillionError());
		}
		if (string.IsNullOrEmpty(MarketId))
		{
			return ValidationResult.Error(LocalizationStrings.GetMarketNotSelectedError());
		}
		return ValidationResult.Success();
	}
}


