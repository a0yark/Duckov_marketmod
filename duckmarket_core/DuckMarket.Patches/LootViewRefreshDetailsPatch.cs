using System;
using System.Reflection;
using DuckMarket.UI;
using Duckov.UI;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Patches;

[HarmonyPatch]
public class LootViewRefreshDetailsPatch
{
	[HarmonyTargetMethod]
	private static MethodBase TargetMethod()
	{
		MethodInfo method = typeof(LootView).GetMethod("RefreshDetails", BindingFlags.Instance | BindingFlags.NonPublic);
		if (method == null)
		{
			Logger.Error("[LootViewRefreshDetailsPatch] Cannot find LootView.RefreshDetails method");
			return null;
		}
		Logger.Info("[LootViewRefreshDetailsPatch] ✅ Target method found: LootView.RefreshDetails");
		return method;
	}

	[HarmonyPrefix]
	private static void Prefix()
	{
		try
		{
			if (ListingCreationPanel.IsInitializing)
			{
				Logger.Verbose("[LootViewRefreshDetailsPatch] ListingCreationPanel is initializing, skipping close");
				return;
			}
			if (PurchaseOrderCreationPanel.IsInitializing)
			{
				Logger.Verbose("[LootViewRefreshDetailsPatch] PurchaseOrderCreationPanel is initializing, skipping close");
				return;
			}
			if (ListingCreationPanel.Instance != null && ListingCreationPanel.Instance.open)
			{
				Logger.Info("[LootViewRefreshDetailsPatch] LootView.RefreshDetails called, closing ListingCreationPanel");
				ListingCreationPanel.Instance.Close();
			}
			if (PurchaseOrderCreationPanel.Instance != null && PurchaseOrderCreationPanel.Instance.open)
			{
				Logger.Info("[LootViewRefreshDetailsPatch] LootView.RefreshDetails called, closing PurchaseOrderCreationPanel");
				PurchaseOrderCreationPanel.Instance.Close();
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[LootViewRefreshDetailsPatch] Prefix failed: {0}", arg));
		}
	}
}


