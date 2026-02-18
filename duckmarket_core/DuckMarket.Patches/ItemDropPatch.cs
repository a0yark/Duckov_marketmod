using System;
using Duckov.UI;
using FleaMarket.UI;
using HarmonyLib;
using ItemStatsSystem;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Patches;

[HarmonyPatch(typeof(Item))]
public class ItemDropPatch
{
	[HarmonyPatch("get_CanDrop")]
	[HarmonyPostfix]
	private static void CanDropPostfix(Item __instance, ref bool __result)
	{
		try
		{
			InventoryDisplay marketInventoryDisplay = DuckMarketView_NoteClone.MarketInventoryDisplay;
			if (marketInventoryDisplay != null)
			{
				Inventory target = marketInventoryDisplay.Target;
				if (target != null && target.Content != null && target.Content.Contains(__instance))
				{
					__result = false;
					Logger.Info("[ItemDropPatch] 阻止丢弃市场物品");
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDropPatch] ❌ CanDropPostfix失败: {0}", arg));
		}
	}
}


