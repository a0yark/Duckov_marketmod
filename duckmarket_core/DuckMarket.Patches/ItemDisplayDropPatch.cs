using System;
using Duckov.UI;
using FleaMarket.UI;
using HarmonyLib;
using ItemStatsSystem;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.EventSystems;

namespace DuckMarket.Patches;

[HarmonyPatch(typeof(ItemDisplay))]
public class ItemDisplayDropPatch
{
	[HarmonyPatch("OnDrop")]
	[HarmonyPrefix]
	private static bool OnDropPrefix(ItemDisplay __instance, PointerEventData eventData)
	{
		try
		{
			InventoryDisplay marketInventoryDisplay = DuckMarketView_NoteClone.MarketInventoryDisplay;
			if (marketInventoryDisplay == null)
			{
				return true;
			}
			if (!IsItemDisplayInMarketInventory(__instance, marketInventoryDisplay))
			{
				return true;
			}
			string blockedDropLogPrefix = "[ItemDisplayDropPatch] 🚫 阻止拖放到市场展示物品栏: ";
			Item target = __instance.Target;
			Logger.Verbose(blockedDropLogPrefix + (((target != null) ? target.DisplayName : null) ?? "空格子"));
			eventData.Use();
			return false;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayDropPatch] ❌ OnDropPrefix失败: {0}", arg));
			return true;
		}
	}

	private static bool IsItemDisplayInMarketInventory(ItemDisplay itemDisplay, InventoryDisplay marketInventoryDisplay)
	{
		try
		{
			Transform currentTransform = itemDisplay.transform;
			while (currentTransform != null)
			{
				if (currentTransform.gameObject == marketInventoryDisplay.gameObject)
				{
					return true;
				}
				currentTransform = currentTransform.parent;
			}
			return false;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDisplayDropPatch] ❌ IsItemDisplayInMarketInventory检查失败: {0}", arg));
			return false;
		}
	}
}


