using System;
using System.Reflection;
using Duckov.UI;
using FleaMarket.UI;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Patches;

[HarmonyPatch]
public class InventoryEntryIsEditablePatch
{
	[HarmonyTargetMethod]
	private static MethodBase TargetMethod()
	{
		Type type = Type.GetType("Duckov.UI.InventoryEntry, TeamSoda.Duckov.Core");
		if (type == null)
		{
			Logger.Error("[InventoryEntryIsEditablePatch] ❌ 未找到 Duckov.UI.InventoryEntry");
			return null;
		}
		MethodInfo method = type.GetMethod("IsEditable", BindingFlags.Instance | BindingFlags.Public);
		if (method == null)
		{
			Logger.Error("[InventoryEntryIsEditablePatch] ❌ 未找到 IsEditable 方法");
			return null;
		}
		Logger.Verbose("[InventoryEntryIsEditablePatch] ✅ 找到目标方法: InventoryEntry.IsEditable");
		return method;
	}

	[HarmonyPostfix]
	private static void IsEditablePostfix(object __instance, ref bool __result)
	{
		try
		{
			if (!__result)
			{
				return;
			}
			PropertyInfo property = __instance.GetType().GetProperty("Master", BindingFlags.Instance | BindingFlags.Public);
			if (property == null)
			{
				return;
			}
			object value = property.GetValue(__instance);
			if (value != null)
			{
				InventoryDisplay marketInventoryDisplay = DuckMarketView_NoteClone.MarketInventoryDisplay;
				if (marketInventoryDisplay != null && ReferenceEquals(value, marketInventoryDisplay))
				{
					__result = false;
					Logger.Verbose("[InventoryEntryIsEditablePatch] ✅ 市场物品IsEditable()返回false，阻止拖动");
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[InventoryEntryIsEditablePatch] ❌ IsEditablePostfix失败: {0}", arg));
		}
	}
}


