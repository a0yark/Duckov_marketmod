using DuckMarket.Core;
using DuckMarket.Models;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Validators;

public class ListingCreationValidator
{
	public static ValidationResult Validate(ListingCreationData data)
	{
		if (data == null)
		{
			return ValidationResult.Error(LocalizationStrings.GetListingDataNullError());
		}
		ValidationResult validationResult = ValidateItem(data);
		if (!validationResult.IsValid)
		{
			return validationResult;
		}
		ValidationResult validationResult2 = ValidateQuantity(data);
		if (!validationResult2.IsValid)
		{
			return validationResult2;
		}
		ValidationResult validationResult3 = ValidatePrice(data);
		if (!validationResult3.IsValid)
		{
			return validationResult3;
		}
		ValidationResult validationResult4 = ValidateMarket(data);
		if (!validationResult4.IsValid)
		{
			return validationResult4;
		}
		return ValidationResult.Success();
	}

	private static ValidationResult ValidateItem(ListingCreationData data)
	{
		if (data.Item == null)
		{
			return ValidationResult.Error(LocalizationStrings.GetItemNullError());
		}
		if (data.ItemTypeId <= 0)
		{
			return ValidationResult.Error(LocalizationStrings.GetInvalidItemTypeIdError());
		}
		if (string.IsNullOrEmpty(data.ItemDisplayName))
		{
			return ValidationResult.Error(LocalizationStrings.GetItemNameEmptyError());
		}
		return ValidationResult.Success();
	}

	private static ValidationResult ValidateQuantity(ListingCreationData data)
	{
		if (data.Quantity <= 0)
		{
			return ValidationResult.Error(LocalizationStrings.GetQuantityMustBePositiveValidationError());
		}
		if (data.Quantity > 999)
		{
			return ValidationResult.Error(LocalizationStrings.GetQuantityExceedsAbsoluteMaxError(999));
		}
		if (data.Quantity > data.MaxQuantity)
		{
			return ValidationResult.Error(LocalizationStrings.GetQuantityExceedsStorageError(data.MaxQuantity));
		}
		return ValidationResult.Success();
	}

	private static ValidationResult ValidatePrice(ListingCreationData data)
	{
		if (data.Price <= 0m)
		{
			return ValidationResult.Error(LocalizationStrings.GetPriceMustBePositiveError());
		}
		if (data.Price > 10000000m)
		{
			return ValidationResult.Error(LocalizationStrings.GetPriceExceedsMaxError());
		}
		if (data.TotalPrice > 100000000m)
		{
			return ValidationResult.Error(LocalizationStrings.GetTotalPriceExceedsMaxError());
		}
		return ValidationResult.Success();
	}

	private static ValidationResult ValidateMarket(ListingCreationData data)
	{
		if (string.IsNullOrEmpty(data.MarketId))
		{
			return ValidationResult.Error(LocalizationStrings.GetMarketNotSelectedError());
		}
		return ValidationResult.Success();
	}

	public static ValidationResult ValidateDurability(ListingCreationData data)
	{
		if (data.DurabilityPercent < 0f || data.DurabilityPercent > 100f)
		{
			return ValidationResult.Error(LocalizationStrings.GetDurabilityOutOfRangeError());
		}
		return ValidationResult.Success();
	}

	public static ValidationResult ValidateCondition(ListingCreationData data)
	{
		if (data.Condition < ItemCondition.New || data.Condition > ItemCondition.Poor)
		{
			return ValidationResult.Error(LocalizationStrings.GetInvalidConditionError());
		}
		return ValidationResult.Success();
	}
}


