using System;
using Cysharp.Threading.Tasks;
using DuckMarket.Core;
using Duckov.UI;
using FleaMarket.UI;
using HarmonyLib;
using ItemStatsSystem;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DuckMarket.Patches;

[HarmonyPatch(typeof(ItemDisplay))]
public class ItemDisplayClickPatch
{
	[HarmonyPatch("OnPointerClick")]
	[HarmonyPrefix]
	private static bool OnPointerClickPrefix(ItemDisplay __instance, PointerEventData eventData)
	{
		try
		{
			if (eventData.button != PointerEventData.InputButton.Right)
			{
				return true;
			}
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
			Logger.Info("[ItemDisplayClickPatch] 🎯 市场物品右键点击: " + target.DisplayName);
			if (FleaMarketState.CurrentState != GameState.InBase)
			{
				Logger.Info("[ItemDisplayClickPatch] ⚠️ 不在基地，无法进行操作");
				return false;
			}
			DuckMarketView_NoteClone instance = DuckMarketView_NoteClone.Instance;
			bool isPurchaseOrderMode = instance != null && instance.IsPurchaseOrderMode;
			UniTask.Void(async delegate
			{
				await UniTask.DelayFrame(1);
				if (isPurchaseOrderMode)
				{
					Logger.Info("[ItemDisplayClickPatch] 🔍 执行发布求购逻辑");
					ItemOperationMenuPatch.ExecutePurchaseOrderLogic(__instance);
				}
				else
				{
					Logger.Info("[ItemDisplayClickPatch] 📦 执行商品上架逻辑");
					ItemOperationMenuPatch.ExecuteListingLogic(__instance);
				}
			});
			return false;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayClickPatch] ❌ OnPointerClickPrefix失败: {0}", arg));
			return true;
		}
	}

	private static bool IsItemDisplayInInventory(ItemDisplay itemDisplay, InventoryDisplay inventory)
	{
		try
		{
			Transform transform = itemDisplay.transform;
			while (transform != null)
			{
				if (transform.gameObject == inventory.gameObject)
				{
					return true;
				}
				transform = transform.parent;
			}
			return false;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayClickPatch] ❌ IsItemDisplayInInventory检查失败: {0}", arg));
			return false;
		}
	}
}


