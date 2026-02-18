using System;
using System.Collections.Generic;
using System.Reflection;
using DuckMarket.Interactables;
using Duckov.BlackMarkets;
using Duckov.Buildings;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Patches;

[HarmonyPatch(typeof(InteractableBase), "Awake")]
public class InteractableBaseAwakePatch
{
	private const string CoexistInteractableObjectName = "FleaMarketInteractable.DuckNewMarket";

	private static readonly HashSet<int> _processedBlackMarketFacilities = new HashSet<int>();

	[HarmonyPostfix]
	public static void Awake_Postfix(InteractableBase __instance)
	{
		try
		{
			if (__instance != null && IsBlackMarketInteraction(__instance))
			{
				Transform parentTransform = __instance.transform.parent;
				int parentInstanceId = 0;
				if (parentTransform != null)
				{
					parentInstanceId = parentTransform.GetInstanceID();
				}
				if (parentInstanceId != 0 && !_processedBlackMarketFacilities.Contains(parentInstanceId))
				{
					Logger.Info("[InteractableBaseAwakePatch] Black Market Facility detected (Interaction: " + __instance.InteractName + "), adding Flea Market option...");
					_processedBlackMarketFacilities.Add(parentInstanceId);
					AddFleaMarketToBlackMarket(__instance);
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[InteractableBaseAwakePatch] Error in Awake_Postfix: {0}", arg));
		}
	}

	private static bool IsBlackMarketInteraction(InteractableBase interactable)
	{
		try
		{
			Transform currentTransform = interactable.transform;
			int maxDepth = 10;
			int depth = 0;
			while (currentTransform != null && depth < maxDepth)
			{
				if (currentTransform.GetComponent<BlackMarket>() != null)
				{
					Logger.Verbose(string.Format("[InteractableBaseAwakePatch] ✅ Found BlackMarket component at depth {0}: {1}", depth, currentTransform.name));
					return true;
				}
				Building component = currentTransform.GetComponent<Building>();
				if (component != null && component.ID == "BlackMarket")
				{
					Logger.Verbose(string.Format("[InteractableBaseAwakePatch] ✅ Found Building component with ID=BlackMarket at depth {0}: {1}", depth, currentTransform.name));
					return true;
				}
				currentTransform = currentTransform.parent;
				depth++;
			}
			return false;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[InteractableBaseAwakePatch] Error in IsBlackMarketInteraction: {0}", arg));
			return false;
		}
	}

	private static void AddFleaMarketToBlackMarket(InteractableBase browseOrdersOption)
	{
		try
		{
			Transform parentTransform = browseOrdersOption.transform.parent;
			if (parentTransform == null)
			{
				return;
			}
			List<Transform> list = new List<Transform>();
			foreach (Transform item2 in parentTransform)
			{
				if (item2.name == CoexistInteractableObjectName)
				{
					list.Add(item2);
				}
			}
			foreach (Transform item3 in list)
			{
				Logger.Info("[InteractableBaseAwakePatch] Removing old FleaMarketInteractable instance");
				Object.Destroy(item3.gameObject);
			}
			GameObject val2 = new GameObject(CoexistInteractableObjectName);
			val2.transform.SetParent(parentTransform);
			val2.transform.localPosition = Vector3.zero;
			FleaMarketInteractable item = val2.AddComponent<FleaMarketInteractable>();
			Logger.Info("[InteractableBaseAwakePatch] Flea Market interactable created");
			FieldInfo field = typeof(InteractableBase).GetField("otherInterablesInGroup", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null || !(field.GetValue(browseOrdersOption) is List<InteractableBase> list2))
			{
				return;
			}
			List<InteractableBase> list3 = new List<InteractableBase>();
			foreach (InteractableBase item4 in list2)
			{
				if (item4 is FleaMarketInteractable && item4 != null && item4.gameObject != null && item4.gameObject.name == CoexistInteractableObjectName)
				{
					list3.Add(item4);
				}
			}
			foreach (InteractableBase item5 in list3)
			{
				list2.Remove(item5);
				Logger.Info("[InteractableBaseAwakePatch] Removed old FleaMarketInteractable from group");
			}
			list2.Add(item);
			Logger.Info("[InteractableBaseAwakePatch] Flea Market added to interactable group successfully");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[InteractableBaseAwakePatch] Error adding Flea Market: {0}", arg));
		}
	}
}


