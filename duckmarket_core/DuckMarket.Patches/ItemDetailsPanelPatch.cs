using System;
using System.Reflection;
using DuckMarket.UI;
using Duckov.UI;
using HarmonyLib;
using ItemStatsSystem;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Patches;

[HarmonyPatch]
public class ItemDetailsPanelPatch
{
	[HarmonyTargetMethod]
	private static MethodBase TargetMethod()
	{
		Type type = typeof(ItemDetailsDisplay).Assembly.GetType("Duckov.UI.ItemDetailsPanel");
		if (type == null)
		{
			Logger.Error("[ItemDetailsPanelPatch] Cannot find ItemDetailsPanel type");
			return null;
		}
		MethodInfo method = type.GetMethod("Show", BindingFlags.Static | BindingFlags.Public, null, new Type[2]
		{
			typeof(Item),
			typeof(ManagedUIElement)
		}, null);
		if (method == null)
		{
			Logger.Error("[ItemDetailsPanelPatch] Cannot find ItemDetailsPanel.Show method");
			return null;
		}
		Logger.Info("[ItemDetailsPanelPatch] ✅ Target method found: ItemDetailsPanel.Show");
		return method;
	}

	[HarmonyPrefix]
	private static void Prefix()
	{
		try
		{
			if (ListingCreationPanel.Instance != null && ListingCreationPanel.Instance.open)
			{
				Logger.Info("[ItemDetailsPanelPatch] ItemDetailsPanel.Show called, closing ListingCreationPanel");
				ListingCreationPanel.Instance.Close();
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[ItemDetailsPanelPatch] Prefix failed: {0}", arg));
		}
	}
}


