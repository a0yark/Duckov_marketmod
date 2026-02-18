using System;
using System.Reflection;
using DuckMarket.UI;
using Duckov.UI;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Patches;

[HarmonyPatch]
public class LootViewPatch
{
	[HarmonyTargetMethod]
	private static MethodBase TargetMethod()
	{
		MethodInfo method = typeof(LootView).GetMethod("OnClose", BindingFlags.Instance | BindingFlags.NonPublic);
		if (method == null)
		{
			Logger.Error("[LootViewPatch] Cannot find LootView.OnClose method");
			return null;
		}
		Logger.Info("[LootViewPatch] ✅ Target method found: LootView.OnClose");
		return method;
	}

	[HarmonyPrefix]
	private static void Prefix()
	{
		try
		{
			if (ListingCreationPanel.Instance != null && ListingCreationPanel.Instance.open)
			{
				Logger.Info("[LootViewPatch] LootView closing, closing ListingCreationPanel");
				ListingCreationPanel.Instance.Close();
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[LootViewPatch] Prefix failed: {0}", arg));
		}
	}
}


