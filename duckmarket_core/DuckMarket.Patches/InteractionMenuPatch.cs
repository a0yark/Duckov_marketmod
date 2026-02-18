using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace DuckMarket.Patches;

public class InteractionMenuPatch
{
	private static readonly HashSet<int> _processedMenus = new HashSet<int>();

	public static MethodBase TargetMethod()
	{
		try
		{
			Type type = Type.GetType("InteractionMenu, Assembly-CSharp");
			if (type == null)
			{
				Logger.Info("[InteractionMenuPatch] InteractionMenu type not found, trying alternative names...");
				string[] array = new string[3]
				{
					"InteractMenu",
					"InteractionUIMenu",
					"InteractableMenu"
				};
				foreach (string candidateTypeName in array)
				{
					type = Type.GetType(candidateTypeName + ", Assembly-CSharp");
					if (type != null)
					{
						Logger.Info("[InteractionMenuPatch] Found type: " + candidateTypeName);
						break;
					}
				}
			}
			if (type == null)
			{
				Logger.Error("[InteractionMenuPatch] Could not find any interaction menu type");
				return null;
			}
			MethodInfo method = type.GetMethod("Show", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (method == null)
			{
				method = type.GetMethod("Display", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			}
			if (method == null)
			{
				Logger.Info("[InteractionMenuPatch] Available methods in " + type.Name + ":");
				MethodInfo[] methods = type.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				foreach (MethodInfo methodInfo in methods)
				{
					if (!methodInfo.Name.StartsWith("get_") && !methodInfo.Name.StartsWith("set_"))
					{
						Logger.Info("[InteractionMenuPatch]   - " + methodInfo.Name);
					}
				}
				return null;
			}
			Logger.Info("[InteractionMenuPatch] Found " + type.Name + "." + method.Name + " method");
			return method;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[InteractionMenuPatch] Error in TargetMethod: {0}", arg));
			return null;
		}
	}

	[HarmonyPostfix]
	public static void Menu_Display_Postfix(object __instance)
	{
		try
		{
			if (__instance == null)
			{
				return;
			}
			int hashCode = __instance.GetHashCode();
			if (!_processedMenus.Contains(hashCode))
			{
				Logger.Info("[InteractionMenuPatch] Menu displayed: " + __instance.GetType().Name);
				_processedMenus.Add(hashCode);
				FieldInfo field = __instance.GetType().GetField("items", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (field != null)
				{
					object value = field.GetValue(__instance);
					Logger.Info("[InteractionMenuPatch] Found items field: " + value?.GetType().Name);
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[InteractionMenuPatch] Error in Menu_Display_Postfix: {0}", arg));
		}
	}
}
