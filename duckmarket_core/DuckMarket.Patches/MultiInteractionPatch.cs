using System;
using System.Collections.Generic;
using System.Reflection;
using DuckMarket.Core;
using DuckMarket.Interactables;
using Duckov.Buildings;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Patches;

[HarmonyPatch(typeof(MultiInteractionMenu), "SetupAndShow")]
public static class MultiInteractionPatch
{
	private static readonly HashSet<MultiInteraction> _processedInteractions = new HashSet<MultiInteraction>();

	private static void Postfix(MultiInteractionMenu __instance, MultiInteraction target)
	{
		try
		{
			Logger.Verbose(string.Format("[MultiInteractionPatch] ⚡ Postfix called! MultiInteraction has {0} options", target.Interactables.Count));
			Logger.Info("[MultiInteractionPatch] Target GameObject: " + target.gameObject.name);
			if (_processedInteractions.Contains(target))
			{
				Logger.Verbose("[MultiInteractionPatch] ⚠️ Already processed this interaction, skipping");
				return;
			}
			Logger.Verbose("[MultiInteractionPatch] ✅ New interaction, proceeding...");
			Building component = target.GetComponent<Building>();
			if (component == null)
			{
				Logger.Info("[MultiInteractionPatch] Skipping - not a building (no Building component)");
				return;
			}
			string iD = component.ID;
			Logger.Info("[MultiInteractionPatch] Building detected: ID='" + iD + "'");
			if (iD != "BlackMarket")
			{
				Logger.Info("[MultiInteractionPatch] Skipping - not a Black Market Facility (ID='" + iD + "')");
				return;
			}
			Logger.Verbose("[MultiInteractionPatch] ✅ Black Market Facility detected (Building ID=BlackMarket)! Adding Duck Market option...");
			_processedInteractions.Add(target);
			AddFleaMarketInteractable(target);
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[MultiInteractionPatch] Error in Setup_Postfix: {0}", arg));
		}
	}

	private static void AddFleaMarketInteractable(MultiInteraction multiInteraction)
	{
		try
		{
			FieldInfo field = typeof(MultiInteraction).GetField("interactables", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null)
			{
				Logger.Error("Could not find 'interactables' field in MultiInteraction");
				return;
			}
			if (!(field.GetValue(multiInteraction) is List<InteractableBase> list))
			{
				Logger.Error("Could not get interactables list from MultiInteraction");
				return;
			}
			foreach (InteractableBase item in list)
			{
				if (item is FleaMarketInteractable)
				{
					Logger.Info("Flea Market interactable already exists in Black Market Facility");
					return;
				}
			}
			FleaMarketInteractable fleaMarketInteractable = multiInteraction.gameObject.AddComponent<FleaMarketInteractable>();
			fleaMarketInteractable.overrideInteractName = true;
			fleaMarketInteractable._overrideInteractNameKey = LocalizationStrings.GetOpenDuckMarketInteractionKey();
			FieldInfo field2 = typeof(InteractableBase).GetField("interactTime", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field2 != null)
			{
				field2.SetValue(fleaMarketInteractable, 0f);
			}
			list.Add(fleaMarketInteractable);
			Logger.Info("Flea Market interactable added to Black Market Facility");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("Error adding Flea Market interactable: {0}", arg));
		}
	}
}


