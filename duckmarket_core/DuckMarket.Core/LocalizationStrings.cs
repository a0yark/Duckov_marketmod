
using System.Text.RegularExpressions;

namespace DuckMarket.Core;

public static class LocalizationStrings
{
	private const string LegacyBrand = "鸭鸭市场";

	private const string CoexistBrand = "共存版鸭鸭市场";

	private const string LegacyBracketBrand = "[鸭鸭市场]";

	private const string CoexistBracketBrand = "[共存版鸭鸭市场]";

	public const string CoexistInteractionKey = "interaction.open_ducknewmarket";

	private static readonly Regex DuplicateCoexistBrandRegex = new Regex("(?:共存版){2,}鸭鸭市场", RegexOptions.Compiled);

	private static readonly Regex LegacyBrandRegex = new Regex("(?<!共存版)鸭鸭市场", RegexOptions.Compiled);

	private static string ApplyCoexistBrand(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		string text2 = text.Replace(LegacyBracketBrand, CoexistBracketBrand);
		text2 = DuplicateCoexistBrandRegex.Replace(text2, CoexistBrand);
		return LegacyBrandRegex.Replace(text2, CoexistBrand);
	}

	public static string GetSellerLabel()
	{
		return LocalizationManager.GetText("market.seller", "卖家");
	}

	public static string GetBuyerLabel()
	{
		return LocalizationManager.GetText("market.buyer", "买家");
	}

	public static string GetDemandLabel()
	{
		return LocalizationManager.GetText("market.demand", "需求");
	}

	public static string GetFulfilledLabel()
	{
		return LocalizationManager.GetText("market.fulfilled", "已满足");
	}

	public static string GetExpiredOrderLabel()
	{
		return LocalizationManager.GetText("market.expired", "已过期");
	}

	public static string GetSupplyButtonLabel()
	{
		return LocalizationManager.GetText("supply.button", "供货");
	}

	public static string GetNoStockButtonLabel()
	{
		return LocalizationManager.GetText("supply.no_stock", "无货");
	}

	public static string GetCancelOrderButtonLabel()
	{
		return LocalizationManager.GetText("supply.cancel", "取消");
	}

	public static string GetPerItemLabel()
	{
		return LocalizationManager.GetText("market.per_item", "每个物品");
	}

	public static string GetMarketTitle()
	{
		return ApplyCoexistBrand(LocalizationManager.GetText("market.title", CoexistBrand));
	}

	public static string GetRefreshButtonLabel()
	{
		return LocalizationManager.GetText("search.refresh", "Refresh");
	}

	public static string GetMyListingsButtonLabel()
	{
		return LocalizationManager.GetText("market.my_listings", "My Listings");
	}

	public static string GetMarketFilterLabel()
	{
		return LocalizationManager.GetText("filter.market", "市场");
	}

	public static string GetPurchaseFilterLabel()
	{
		return LocalizationManager.GetText("filter.purchase", "收购");
	}

	public static string GetPurchasePlaceholder()
	{
		return LocalizationManager.GetText("filter.purchase_placeholder", "收购功能将在稍后上线...");
	}

	public static string GetSearchButtonLabel()
	{
		return LocalizationManager.GetText("search.button", "搜索");
	}

	public static string GetSearchPlaceholder()
	{
		return LocalizationManager.GetText("search.placeholder", "搜索商品...");
	}

	public static string GetSearchItemNamePlaceholder()
	{
		return LocalizationManager.GetText("search.item_name_placeholder", "搜索商品名称...");
	}

	public static string GetAdvancedFilterPlaceholder()
	{
		return LocalizationManager.GetText("search.advanced_filter_placeholder", "高级筛选...");
	}

	public static string GetBuyButtonLabel()
	{
		return LocalizationManager.GetText("buy.button", "购买");
	}

	public static string GetBuyQuantityTitle()
	{
		return LocalizationManager.GetText("buy.title", "你想要购买多少？");
	}

	public static string GetConfirmBuyLabel()
	{
		return LocalizationManager.GetText("buy.confirm", "确认购买");
	}

	public static string GetPurchaseSuccessLabel()
	{
		return LocalizationManager.GetText("buy.success", "购买成功");
	}

	public static string GetPurchaseFailedLabel()
	{
		return LocalizationManager.GetText("buy.failed", "购买失败");
	}

	public static string GetProcessingLabel()
	{
		return LocalizationManager.GetText("buy.processing", "正在处理");
	}

	public static string GetExpiredLabel()
	{
		return LocalizationManager.GetText("buy.expired", "已过期");
	}

	public static string GetItemSoldOutLabel()
	{
		return LocalizationManager.GetText("buy.sold_out", "商品已被购买");
	}

	public static string GetListButtonLabel()
	{
		return LocalizationManager.GetText("listing.button", "上架");
	}

	public static string GetDelistButtonLabel()
	{
		return LocalizationManager.GetText("delist.button", "下架");
	}

	public static string GetDelistSuccessLabel()
	{
		return LocalizationManager.GetText("delist.success_label", "下架成功");
	}

	public static string GetDelistSuccessNotification(string itemName, int quantity)
	{
		return LocalizationManager.GetTextFormatted("delist.success", "下架成功！{0} x{1} 已存入自提柜", itemName, quantity);
	}

	public static string GetDelistFailedNotification()
	{
		return LocalizationManager.GetText("delist.failed", "下架失败，请重试");
	}

	public static string GetItemSoldInBaseNotification(string itemName, int quantity, long totalPrice, string buyerUsername)
	{
		return LocalizationManager.GetTextFormatted("sold.base_notification", "{0} x{1} 被 {3} 以 {2} 金币购买", itemName, quantity, totalPrice, buyerUsername);
	}

	public static string GetItemSoldInRaidNotification(string itemName, int quantity, long totalPrice)
	{
		return LocalizationManager.GetTextFormatted("sold.raid_notification", "{0} x{1} 以 {2} 金币售出", itemName, quantity, totalPrice);
	}

	public static string GetPurchaseSuccessNotification(string itemName, int quantity)
	{
		return LocalizationManager.GetTextFormatted("purchase.success_notification", "购买成功！{0} x{1} 已发送到马蜂自提点", itemName, quantity);
	}

	public static string GetPurchaseFailedNotification()
	{
		return LocalizationManager.GetText("purchase.failed_notification", "购买失败，请重试");
	}

	public static string GetMultipleItemsSoldNotification(int count, long totalMoney)
	{
		return LocalizationManager.GetTextFormatted("sold.multiple_notification", "售出 {0} 个商品，共获得 {1} 金币", count, totalMoney);
	}

	public static string GetSingleItemSoldNotification(string itemName, int quantity, long totalPrice)
	{
		return LocalizationManager.GetTextFormatted("sold.single_notification", "{0} x{1} 以 {2} 金币售出", itemName, quantity, totalPrice);
	}

	public static string GetListingSuccessNotification(string itemName, int quantity)
	{
		return LocalizationManager.GetTextFormatted("listing.success_notification", "上架成功！{0} x{1}", itemName, quantity);
	}

	public static string GetPaginationText(int currentPage, int totalItems)
	{
		return LocalizationManager.GetTextFormatted("pagination.text", "第 {0} 页，共 {1} 项", currentPage, totalItems);
	}

	public static string GetItemsLoadedText(int count)
	{
		return LocalizationManager.GetTextFormatted("items.loaded", "已加载物品 {0} 个", count);
	}

	public static string GetServerStatusCheckText()
	{
		return LocalizationManager.GetText("status.checking_server", "正在检查服务器状态...");
	}

	public static string GetLoggingInText()
	{
		return ApplyCoexistBrand(LocalizationManager.GetText("status.logging_in", "[共存版鸭鸭市场] 正在登录，请稍候..."));
	}

	public static string GetServerOnlineText()
	{
		return ApplyCoexistBrand(LocalizationManager.GetText("status.server_online", "[共存版鸭鸭市场] 服务器在线"));
	}

	public static string GetServerOfflineText()
	{
		return ApplyCoexistBrand(LocalizationManager.GetText("status.server_offline", "[共存版鸭鸭市场] 服务器离线"));
	}

	public static string GetClickToLoginText()
	{
		return ApplyCoexistBrand(LocalizationManager.GetText("status.click_to_login", "[共存版鸭鸭市场] 请点击此处登录"));
	}

	public static string GetWaitingBrowserLoginText()
	{
		return ApplyCoexistBrand(LocalizationManager.GetText("status.waiting_browser_login", "[共存版鸭鸭市场] 等待浏览器登录..."));
	}

	public static string GetSteamIdNotFoundText()
	{
		return ApplyCoexistBrand(LocalizationManager.GetText("status.steam_id_not_found", "[共存版鸭鸭市场] 无法获取 Steam ID"));
	}

	public static string GetOpenDuckMarketInteractionName()
	{
		return ApplyCoexistBrand(LocalizationManager.GetText(CoexistInteractionKey, CoexistBrand));
	}

	public static string GetOpenDuckMarketInteractionKey()
	{
		return CoexistInteractionKey;
	}

	public static string GetWebLoginDialogTitle()
	{
		return LocalizationManager.GetText("weblogin.dialog_title", "正在等待网页登录");
	}

	public static string GetWebLoginDialogMessage()
	{
		return LocalizationManager.GetText("weblogin.dialog_message", "如果网页没有自动打开请点击下方复制链接按钮自行访问登录");
	}

	public static string GetCopyLinkButtonText()
	{
		return LocalizationManager.GetText("weblogin.copy_link_button", "复制链接");
	}

	public static string GetCancelButtonText()
	{
		return LocalizationManager.GetText("weblogin.cancel_button", "取消");
	}

	public static string GetQQGroupText()
	{
		return LocalizationManager.GetText("community.qq_text", "加入QQ群");
	}

	public static string GetQQGroupUrl()
	{
		return LocalizationManager.GetText("community.qq_url", "https://qm.qq.com/q/LedLtf53Cq");
	}

	public static string GetDiscordText()
	{
		return LocalizationManager.GetText("community.discord_text", "Join Discord");
	}

	public static string GetDiscordUrl()
	{
		return LocalizationManager.GetText("community.discord_url", "https://discord.gg/JyeP9f7zcR");
	}

	public static string GetSupplyQuantityTitle()
	{
		return LocalizationManager.GetText("supply.title", "你想要供货多少？");
	}

	public static string GetConfirmSupplyLabel()
	{
		return LocalizationManager.GetText("supply.confirm", "供货");
	}

	public static string GetSupplyPaymentText(long totalPayment)
	{
		return LocalizationManager.GetTextFormatted("supply.payment", "你将获得 {0}", totalPayment);
	}

	public static string GetSupplySuccessNotification(string itemName, int quantity, long totalPayment)
	{
		return LocalizationManager.GetTextFormatted("supply.success_notification", "供货成功！{0} x{1}，获得 {2}", itemName, quantity, totalPayment);
	}

	public static string GetSupplyFailedNotification()
	{
		return LocalizationManager.GetText("supply.failed_notification", "供货失败，请重试");
	}

	public static string GetOrderCannotFulfillNotification()
	{
		return LocalizationManager.GetText("supply.cannot_fulfill", "此订单当前无法供货");
	}

	public static string GetInsufficientBalanceForTaxNotification(long requiredTax, long currentBalance)
	{
		return LocalizationManager.GetTextFormatted("supply.insufficient_balance_for_tax", "余额不足！需要支付税费{0}，当前余额{1}", requiredTax, currentBalance);
	}

	public static string GetInsufficientItemsNotification(int ownedCount, string itemName)
	{
		return LocalizationManager.GetTextFormatted("supply.insufficient_items", "物品不足！你只有{0}个{1}", ownedCount, itemName);
	}

	public static string GetExceedDemandQuantityNotification(int remainingQuantity)
	{
		return LocalizationManager.GetTextFormatted("supply.exceed_demand", "供货数量不能超过需求数量({0}个)", remainingQuantity);
	}

	public static string GetInsufficientBalanceNotification(long requiredAmount, long currentBalance)
	{
		return LocalizationManager.GetTextFormatted("purchase.insufficient_balance", "余额不足！需要 {0}，但只有 {1}", requiredAmount, currentBalance);
	}

	public static string GetNoEntryForItemNotification(string itemName)
	{
		return LocalizationManager.GetTextFormatted("purchase_order.no_entry", "物品 {0} 暂无求购订单", itemName);
	}

	public static string GetNoFullDurabilityItemNotification(string itemName)
	{
		return LocalizationManager.GetTextFormatted("supply.no_full_durability", "你没有满耐久的 {0}，无法供货", itemName);
	}

	public static string GetOrderCancelledSuccessNotification(long refundedAmount)
	{
		return LocalizationManager.GetTextFormatted("purchase_order.cancelled_success", "求购订单已取消，已退还 {0} 金币到自提点", refundedAmount);
	}

	public static string GetOrderCancelledFailedNotification(string errorMessage)
	{
		return LocalizationManager.GetTextFormatted("purchase_order.cancelled_failed", "取消求购订单失败: {0}", errorMessage ?? "未知错误");
	}

	public static string GetOrderCancelledFailedGenericNotification()
	{
		return LocalizationManager.GetText("purchase_order.cancelled_failed_generic", "取消求购订单失败");
	}

	public static string GetSupplyQuantityLabel()
	{
		return LocalizationManager.GetText("supply.quantity_label", "供货数量");
	}

	public static string GetDemandLabelText()
	{
		return LocalizationManager.GetText("supply.demand_label", "需求:");
	}

	public static string GetCreatePurchaseOrderButtonLabel()
	{
		return LocalizationManager.GetText("purchase_order.create_button", "发布求购订单");
	}

	public static string GetPriceWithTaxFormat(long amount, long tax)
	{
		return LocalizationManager.GetTextFormatted("purchase_order.price_with_tax", "{0} (税费：{1})", amount, tax);
	}

	public static string GetNoDataLabel()
	{
		return LocalizationManager.GetText("common.no_data", "暂无数据");
	}

	public static string GetInsufficientFundsWithTaxNotification(long required)
	{
		return LocalizationManager.GetTextFormatted("purchase_order.insufficient_funds", "资金不足，需要 {0}（包含税费）", required);
	}

	public static string GetTaxCalculationErrorNotification()
	{
		return LocalizationManager.GetText("purchase_order.tax_calculation_error", "税费计算错误");
	}

	public static string GetYouHaveFullDurabilityFormat(int count)
	{
		return LocalizationManager.GetTextFormatted("supply.you_have_full_durability", "你拥有满耐久: {0}个", count);
	}

	public static string GetDemandAndBuyerFormat(int demand, string buyerName)
	{
		return LocalizationManager.GetTextFormatted("supply.demand_and_buyer", "需求: {0}个 | 买家: {1}", demand, buyerName);
	}

	public static string GetQuantityFormat(int count)
	{
		return LocalizationManager.GetTextFormatted("common.quantity_format", "{0}个", count);
	}

	public static string GetTaxLabelFormat(long tax)
	{
		return LocalizationManager.GetTextFormatted("supply.tax_label", "(税费: {0})", tax);
	}

	public static string GetInsufficientTaxLabelFormat(long tax)
	{
		return LocalizationManager.GetTextFormatted("supply.insufficient_tax_label", "(税费不足: {0})", tax);
	}

	public static string GetCompletedStatusLabel()
	{
		return LocalizationManager.GetText("notification.completed", "已完成");
	}

	public static string GetRemainingQuantityFormat(int remaining)
	{
		return LocalizationManager.GetTextFormatted("notification.remaining_quantity", "还需{0}个", remaining);
	}

	public static string GetPurchaseOrderFulfilledNotification(string itemName, int quantity, string sellerName, string status)
	{
		return LocalizationManager.GetTextFormatted("notification.purchase_order_fulfilled", "{0} x{1} 由 {2} 供货，{3}", itemName, quantity, sellerName, status);
	}

	public static string GetItemExpiredNotification(string itemName, int quantity)
	{
		return LocalizationManager.GetTextFormatted("notification.item_expired", "商品已过期：{0} x{1} 已返回自提柜", itemName, quantity);
	}

	public static string GetPurchaseQuantityInputLabel()
	{
		return LocalizationManager.GetText("purchase_order.quantity_input_label", "求购数量");
	}

	public static string GetPurchasePriceInputLabel()
	{
		return LocalizationManager.GetText("purchase_order.price_input_label", "求购单价");
	}

	public static string GetQuantityMustBePositiveError()
	{
		return LocalizationManager.GetText("purchase_order.quantity_must_be_positive", "求购数量必须大于0");
	}

	public static string GetQuantityExceedsMaxError(int maxQuantity)
	{
		return LocalizationManager.GetTextFormatted("purchase_order.quantity_exceeds_max", "求购数量不能超过 {0}", maxQuantity);
	}

	public static string GetPriceCannotBeNegativeError()
	{
		return LocalizationManager.GetText("purchase_order.price_cannot_be_negative", "求购单价不能为负数");
	}

	public static string GetPriceBelowMinimumError(int minPrice)
	{
		return LocalizationManager.GetTextFormatted("purchase_order.price_below_minimum", "求购单价不能低于推荐价格的一半 ({0})", minPrice);
	}

	public static string GetPurchaseOrderPublishSuccessNotification(string itemName, int quantity, long frozenAmount)
	{
		return LocalizationManager.GetTextFormatted("purchase_order.publish_success", "求购订单发布成功: {0} x{1}，冻结资金 {2}", itemName, quantity, frozenAmount);
	}

	public static string GetPurchaseOrderPublishFailedNotification(string errorMessage)
	{
		return LocalizationManager.GetTextFormatted("purchase_order.publish_failed", "求购订单发布失败: {0}", errorMessage ?? "未知错误");
	}

	public static string GetPurchaseOrderPublishFailedGenericNotification()
	{
		return LocalizationManager.GetText("purchase_order.publish_failed_generic", "求购订单发布失败");
	}

	public static string GetInsufficientTaxBalanceNotification(long required, long current)
	{
		return LocalizationManager.GetTextFormatted("listing.insufficient_tax_balance", "余额不足！需要 {0} 金币支付税费，当前余额 {1} 金币", required, current);
	}

	public static string GetInsufficientStorageQuantityNotification(int required, int current)
	{
		return LocalizationManager.GetTextFormatted("listing.insufficient_storage", "仓库数量不足！需要 {0}，仓库只有 {1}", required, current);
	}

	public static string GetPurchaseOrderButtonLabel()
	{
		return LocalizationManager.GetText("menu.purchase_order", "求购");
	}

	public static string GetListingDataNullError()
	{
		return LocalizationManager.GetText("validation.listing_data_null", "上架数据不能为空");
	}

	public static string GetItemNullError()
	{
		return LocalizationManager.GetText("validation.item_null", "物品不能为空");
	}

	public static string GetInvalidItemTypeIdError()
	{
		return LocalizationManager.GetText("validation.invalid_item_type_id", "物品类型 ID 无效");
	}

	public static string GetItemNameEmptyError()
	{
		return LocalizationManager.GetText("validation.item_name_empty", "物品名称不能为空");
	}

	public static string GetQuantityMustBePositiveValidationError()
	{
		return LocalizationManager.GetText("validation.quantity_must_be_positive", "数量必须大于 0");
	}

	public static string GetQuantityExceedsAbsoluteMaxError(int maxQuantity)
	{
		return LocalizationManager.GetTextFormatted("validation.quantity_exceeds_absolute_max", "数量不能超过 {0}（系统限制）", maxQuantity);
	}

	public static string GetQuantityExceedsStorageError(int maxQuantity)
	{
		return LocalizationManager.GetTextFormatted("validation.quantity_exceeds_storage", "数量不能超过 {0}（仓库数量）", maxQuantity);
	}

	public static string GetQuantityOutOfRangeError(int maxQuantity)
	{
		return LocalizationManager.GetTextFormatted("validation.quantity_out_of_range", "数量必须在 1 到 {0} 之间", maxQuantity);
	}

	public static string GetPriceMustBePositiveError()
	{
		return LocalizationManager.GetText("validation.price_must_be_positive", "价格必须大于 0");
	}

	public static string GetPriceExceedsMaxError()
	{
		return LocalizationManager.GetText("validation.price_exceeds_max", "价格不能超过 10,000,000");
	}

	public static string GetPriceExceedsOneMillionError()
	{
		return LocalizationManager.GetText("validation.price_exceeds_one_million", "价格不能超过 1,000,000");
	}

	public static string GetTotalPriceExceedsMaxError()
	{
		return LocalizationManager.GetText("validation.total_price_exceeds_max", "总价不能超过 100,000,000");
	}

	public static string GetMarketNotSelectedError()
	{
		return LocalizationManager.GetText("validation.market_not_selected", "必须选择市场");
	}

	public static string GetDurabilityOutOfRangeError()
	{
		return LocalizationManager.GetText("validation.durability_out_of_range", "耐久度必须在 0 到 100 之间");
	}

	public static string GetInvalidConditionError()
	{
		return LocalizationManager.GetText("validation.invalid_condition", "物品状态无效");
	}

	public static string GetUnknownError()
	{
		return LocalizationManager.GetText("error.unknown", "未知错误");
	}

	public static string GetOrderLimitExceededError(int maxCount)
	{
		return LocalizationManager.GetTextFormatted("error.order_limit_exceeded", "订单数量已达上限（最多{0}个），请先取消部分订单", maxCount);
	}

	public static string GetOrderLimitExceededErrorGeneric()
	{
		return LocalizationManager.GetText("error.order_limit_exceeded_generic", "订单数量已达上限，请先取消部分订单");
	}

	public static string GetOrderCancelledError()
	{
		return LocalizationManager.GetText("error.order_cancelled", "该订单已被取消，无法供货");
	}

	public static string GetOrderCompletedError()
	{
		return LocalizationManager.GetText("error.order_completed", "该订单已完成，无法重复供货");
	}

	public static string GetOrderExpiredError()
	{
		return LocalizationManager.GetText("error.order_expired", "该订单已过期，无法供货");
	}

	public static string GetOrderInvalidStateError()
	{
		return LocalizationManager.GetText("error.order_invalid_state", "订单状态异常，无法供货（可能已取消或完成）");
	}

	public static string GetDuplicatePurchaseOrderError()
	{
		return LocalizationManager.GetText("error.duplicate_purchase_order", "检测到相同的求购订单，请稍等几秒后再试");
	}

	public static string GetDuplicateOrderError()
	{
		return LocalizationManager.GetText("error.duplicate_order", "检测到重复订单，请稍等几秒后重试");
	}

	public static string GetInsufficientBalanceForPurchaseOrderError()
	{
		return LocalizationManager.GetText("error.insufficient_balance_purchase_order", "余额不足，无法创建求购订单");
	}

	public static string GetInvalidPriceError()
	{
		return LocalizationManager.GetText("error.invalid_price", "价格无效，请检查价格设置");
	}

	public static string GetInvalidQuantityError()
	{
		return LocalizationManager.GetText("error.invalid_quantity", "数量无效，请检查数量设置");
	}

	public static string GetNotAuthenticatedError()
	{
		return LocalizationManager.GetText("error.not_authenticated", "未登录或登录已过期，请重新登录");
	}

	public static string GetItemNotFoundError()
	{
		return LocalizationManager.GetText("error.item_not_found", "物品不存在或已被移除");
	}

	public static string GetOrderNotFoundError()
	{
		return LocalizationManager.GetText("error.order_not_found", "订单不存在或已被删除");
	}

	public static string GetOperationFailedError()
	{
		return LocalizationManager.GetText("error.operation_failed", "操作失败，请重试");
	}

	public static string GetExpiredText()
	{
		return LocalizationManager.GetText("time.expired", "已过期");
	}

	public static string GetSecondsText(int seconds)
	{
		return LocalizationManager.GetTextFormatted("time.seconds", "{0}秒", seconds);
	}

	public static string GetMinutesText(int minutes)
	{
		return LocalizationManager.GetTextFormatted("time.minutes", "{0}分钟", minutes);
	}

	public static string GetHoursText(int hours)
	{
		return LocalizationManager.GetTextFormatted("time.hours", "{0}小时", hours);
	}

	public static string GetHoursAndMinutesText(int hours, int minutes)
	{
		return LocalizationManager.GetTextFormatted("time.hours_minutes", "{0}小时{1}分", hours, minutes);
	}
}
