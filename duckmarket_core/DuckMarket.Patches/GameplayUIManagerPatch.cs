using System;
using System.Collections.Generic;
using System.Reflection;
using DuckMarket.UI;
using Duckov.UI;
using FleaMarket.UI;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Patches;

[HarmonyPatch(typeof(GameplayUIManager))]
public static class GameplayUIManagerPatch
{
	private static readonly HashSet<int> _patchedInstances = new HashSet<int>();

	[HarmonyPostfix]
	[HarmonyPatch("Awake")]
	public static void Awake_Postfix(GameplayUIManager __instance)
	{
		int instanceID = ((Object)__instance).GetInstanceID();
		if (_patchedInstances.Contains(instanceID))
		{
			return;
		}
		try
		{
			Logger.Info("Patching GameplayUIManager to add DuckMarketView_NoteClone...");
			FieldInfo field = typeof(GameplayUIManager).GetField("views", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null)
			{
				Logger.Error("Failed to find 'views' field in GameplayUIManager");
				return;
			}
			if (!(field.GetValue(__instance) is List<View> list))
			{
				Logger.Error("Failed to get views list from GameplayUIManager");
				return;
			}
			GameObject val = new GameObject("ListingCreationView");
			val.transform.SetParent(__instance.transform, false);
			RectTransform obj = val.AddComponent<RectTransform>();
			obj.anchorMin = Vector2.zero;
			obj.anchorMax = Vector2.one;
			obj.sizeDelta = Vector2.zero;
			obj.anchoredPosition = Vector2.zero;
			ListingCreationView item = val.AddComponent<ListingCreationView>();
			list.Add((View)(object)item);
			GameObject val2 = new GameObject("DuckMarketView_NoteClone");
			val2.transform.SetParent(__instance.transform, false);
			RectTransform obj2 = val2.AddComponent<RectTransform>();
			obj2.anchorMin = Vector2.zero;
			obj2.anchorMax = Vector2.one;
			obj2.sizeDelta = Vector2.zero;
			obj2.anchoredPosition = Vector2.zero;
			DuckMarketView_NoteClone item2 = val2.AddComponent<DuckMarketView_NoteClone>();
			list.Add((View)(object)item2);
			Logger.Info("ListingCreationView and DuckMarketView_NoteClone successfully added to GameplayUIManager");
			GameObject val3 = new GameObject("HoverAveragePriceDisplay");
			val3.transform.SetParent(__instance.transform, false);
			val3.AddComponent<HoverAveragePriceDisplay>();
			_patchedInstances.Add(instanceID);
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("Error patching GameplayUIManager: {0}", arg));
		}
	}
}


