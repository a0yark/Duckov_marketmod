using System;
using Duckov;
using Duckov.UI;
using FleaMarket.UI;
using HarmonyLib;
using ItemStatsSystem;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Patches;

[HarmonyPatch]
public class ItemShortcutPatch
{
	private static bool IsItemInMarketDisplay(Item item)
	{
		try
		{
			InventoryDisplay marketInventoryDisplay = DuckMarketView_NoteClone.MarketInventoryDisplay;
			if (marketInventoryDisplay == null)
			{
				return false;
			}
			Inventory target = marketInventoryDisplay.Target;
			if (target == null)
			{
				return false;
			}
			return target.Content?.Contains(item) ?? false;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemShortcutPatch] ❌ IsItemInMarketDisplay失败: {0}", arg));
			return false;
		}
	}

	[HarmonyPatch(typeof(ItemShortcut), "IsItemValid")]
	[HarmonyPostfix]
	private static void IsItemValidPostfix(Item item, ref bool __result)
	{
		try
		{
			if (__result && IsItemInMarketDisplay(item))
			{
				__result = false;
				Logger.Verbose("[ItemShortcutPatch] ✅ 拦截快捷键(1-4)使用物品: " + item.DisplayName);
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemShortcutPatch] ❌ IsItemValidPostfix失败: {0}", arg));
		}
	}

	[HarmonyPatch(typeof(CharacterMainControl), "UseItem")]
	[HarmonyPrefix]
	private static bool UseItemPrefix(Item item)
	{
		try
		{
			if (IsItemInMarketDisplay(item))
			{
				Logger.Info("[ItemShortcutPatch] ✅ 拦截使用物品: " + item.DisplayName + "（物品在市场展示栏中）");
				return false;
			}
			return true;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemShortcutPatch] ❌ UseItemPrefix失败: {0}", arg));
			return true;
		}
	}
}


