using System;
using System.Collections.Generic;
using System.Reflection;
using DuckMarket.Interactables;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Patches;

public class BuildingPatch
{
	private static readonly HashSet<int> _processedBuildings = new HashSet<int>();

	public static MethodBase TargetMethod()
	{
		try
		{
			Type type = Type.GetType("Building, Assembly-CSharp");
			if (type == null)
			{
				Logger.Error("[BuildingPatch] Could not find Building type");
				return null;
			}
			MethodInfo method = type.GetMethod("Awake", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (method == null)
			{
				Logger.Error("[BuildingPatch] Could not find Building.Awake method");
				return null;
			}
			Logger.Info("[BuildingPatch] Building.Awake method found successfully");
			return method;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[BuildingPatch] Error in TargetMethod: {0}", arg));
			return null;
		}
	}

	[HarmonyPostfix]
	public static void Building_Awake_Postfix(object __instance)
	{
		try
		{
			if (__instance == null)
			{
				return;
			}
			if (!(__instance is MonoBehaviour monoBehaviour))
			{
				return;
			}
			GameObject val = monoBehaviour.gameObject;
			int instanceID = ((Object)val).GetInstanceID();
			if (_processedBuildings.Contains(instanceID))
			{
				return;
			}
			string name = ((Object)val).name;
			if (name.Contains("BlackMarket"))
			{
				Logger.Info("[BuildingPatch] Black Market Building detected: " + name);
				_processedBuildings.Add(instanceID);
				Transform val2 = val.transform.Find("Interact");
				if (val2 != null)
				{
					Logger.Info("[BuildingPatch] Found Interact container");
					AddFleaMarketOption(val2);
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[BuildingPatch] Error in Building_Awake_Postfix: {0}", arg));
		}
	}

	private static void AddFleaMarketOption(Transform interactContainer)
	{
		try
		{
			foreach (Transform item in interactContainer)
			{
				if (((Object)item).name == "FleaMarketInteractable")
				{
					Logger.Info("[BuildingPatch] Flea Market option already exists");
					return;
				}
			}
			GameObject val = new GameObject("FleaMarketInteractable");
			val.transform.SetParent(interactContainer);
			val.transform.localPosition = Vector3.zero;
			val.AddComponent<FleaMarketInteractable>();
			Logger.Info("[BuildingPatch] Flea Market interactable added successfully");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[BuildingPatch] Error adding Flea Market interactable: {0}", arg));
		}
	}
}


