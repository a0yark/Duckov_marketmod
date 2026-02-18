using System;
using System.Collections.Generic;
using DuckMarket.Interactables;
using Duckov.BlackMarkets;
using Duckov.Buildings;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Patches;

[HarmonyPatch(typeof(InteractableBase), "OnInteractStart")]
public class InteractableBasePatch
{
	private static readonly HashSet<string> _processedBlackMarketContainers = new HashSet<string>();

	[HarmonyPostfix]
	public static void OnInteractStart_Postfix(InteractableBase __instance)
	{
		try
		{
			if (!IsBlackMarketInteraction(__instance))
			{
				return;
			}
			Logger.Info("[InteractableBasePatch] Black Market interaction detected: " + __instance.InteractName);
			Transform parentTransform = __instance.transform.parent;
			if (parentTransform != null)
			{
				string containerId = parentTransform.GetInstanceID().ToString();
				if (!_processedBlackMarketContainers.Contains(containerId))
				{
					Logger.Info("[InteractableBasePatch] Adding Flea Market option to Black Market container");
					AddFleaMarketOption(parentTransform);
					_processedBlackMarketContainers.Add(containerId);
				}
				else
				{
					Logger.Info("[InteractableBasePatch] Flea Market option already added to this container");
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[InteractableBasePatch] Error in OnInteractStart_Postfix: {0}", arg));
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
					Logger.Verbose(string.Format("[InteractableBasePatch] ✅ Found BlackMarket component at depth {0}: {1}", depth, currentTransform.name));
					return true;
				}
				Building component = currentTransform.GetComponent<Building>();
				if (component != null && component.ID == "BlackMarket")
				{
					Logger.Verbose(string.Format("[InteractableBasePatch] ✅ Found Building component with ID=BlackMarket at depth {0}: {1}", depth, currentTransform.name));
					return true;
				}
				currentTransform = currentTransform.parent;
				depth++;
			}
			return false;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[InteractableBasePatch] Error in IsBlackMarketInteraction: {0}", arg));
			return false;
		}
	}

	private static void AddFleaMarketOption(Transform parentTransform)
	{
		try
		{
			foreach (Transform item in parentTransform)
			{
				if (item.name == "FleaMarketInteractable")
				{
					Logger.Info("[InteractableBasePatch] Flea Market option already exists");
					return;
				}
			}
			GameObject val = new GameObject("FleaMarketInteractable");
			val.transform.SetParent(parentTransform);
			val.transform.localPosition = Vector3.zero;
			val.AddComponent<FleaMarketInteractable>();
			Logger.Info("[InteractableBasePatch] Flea Market interactable added successfully");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[InteractableBasePatch] Error adding Flea Market interactable: {0}", arg));
		}
	}
}


