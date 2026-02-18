using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using Duckov.UI;
using HarmonyLib;

namespace DuckMarket.Patches;

[HarmonyPatch]
public class PlayerStoragePatch
{
	private static readonly ThreadLocal<bool> _isModCall = new ThreadLocal<bool>(() => false);

	private static FieldInfo _pendingTextsField;

	private static bool _reflectionInitialized;

	public static void BeginModPush()
	{
		_isModCall.Value = true;
		Logger.Verbose("[PlayerStoragePatch] 🏷️ MOD Push flag set");
	}

	public static void EndModPush()
	{
		_isModCall.Value = false;
		Logger.Verbose("[PlayerStoragePatch] 🏷️ MOD Push flag cleared");
	}

	[HarmonyTargetMethod]
	private static MethodBase TargetMethod()
	{
		try
		{
			Type type = Type.GetType("PlayerStorage, TeamSoda.Duckov.Core");
			if (type == null)
			{
				Logger.Error("[PlayerStoragePatch] ❌ PlayerStorage type not found");
				return null;
			}
			MethodInfo method = type.GetMethod("Push", BindingFlags.Static | BindingFlags.Public);
			if (method == null)
			{
				Logger.Error("[PlayerStoragePatch] ❌ PlayerStorage.Push method not found");
				return null;
			}
			Logger.Info("[PlayerStoragePatch] ✅ Found PlayerStorage.Push method");
			return method;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[PlayerStoragePatch] ❌ Error finding target method: {0}", arg));
			return null;
		}
	}

	private static void InitializeReflection()
	{
		if (_reflectionInitialized)
		{
			return;
		}
		try
		{
			_pendingTextsField = typeof(NotificationText).GetField("pendingTexts", BindingFlags.Static | BindingFlags.NonPublic);
			if (_pendingTextsField == null)
			{
				Logger.Error("[PlayerStoragePatch] ❌ Failed to find pendingTexts field");
				return;
			}
			_reflectionInitialized = true;
			Logger.Info("[PlayerStoragePatch] ✅ Reflection cache initialized");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[PlayerStoragePatch] ❌ Error initializing reflection: {0}", arg));
		}
	}

	[HarmonyPrefix]
	private static void PushPrefix()
	{
		InitializeReflection();
		if (!_isModCall.Value)
		{
			Logger.Verbose("[PlayerStoragePatch] ⚪ Game call detected, notification will be shown");
		}
		else
		{
			Logger.Info("[PlayerStoragePatch] 🟢 MOD call detected, will suppress game notification");
		}
	}

	[HarmonyPostfix]
	private static void PushPostfix()
	{
		if (!_isModCall.Value)
		{
			Logger.Verbose("[PlayerStoragePatch] ⚪ Game call, keeping notification");
			return;
		}
		try
		{
			if (_pendingTextsField?.GetValue(null) is Queue<string> { Count: not 0 } queue)
			{
				List<string> list = new List<string>(queue);
				string latestMessage = list[list.Count - 1];
				if (!latestMessage.Contains("已存入") && !latestMessage.Contains("已添加") && !latestMessage.Contains("added to") && !latestMessage.Contains("sent to"))
				{
					return;
				}
				list.RemoveAt(list.Count - 1);
				queue.Clear();
				foreach (string item in list)
				{
					queue.Enqueue(item);
				}
				Logger.Info("[PlayerStoragePatch] ✅ Suppressed game notification: " + latestMessage);
			}
			else
			{
				Logger.Warning("[PlayerStoragePatch] ⚠️ Queue is empty or null");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[PlayerStoragePatch] ❌ Error suppressing notification: {0}", arg));
		}
	}
}
