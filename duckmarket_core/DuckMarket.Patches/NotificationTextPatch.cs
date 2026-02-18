using System;
using System.Collections.Generic;
using System.Reflection;
using DuckMarket.Services;
using Duckov.UI;
using HarmonyLib;

namespace DuckMarket.Patches;

[HarmonyPatch(typeof(NotificationText))]
public class NotificationTextPatch
{
	private static FieldInfo _pendingTextsField;

	private static FieldInfo _textField;

	private static bool _isCurrentNotificationMod;

	public const string SUCCESS_PREFIX = "[DM:SUCCESS]";

	public const string ERROR_PREFIX = "[DM:ERROR]";

	public const string INFO_PREFIX = "[DM:INFO]";

	public const string WARNING_PREFIX = "[DM:WARNING]";

	static NotificationTextPatch()
	{
		try
		{
			Type typeFromHandle = typeof(NotificationText);
			_pendingTextsField = typeFromHandle.GetField("pendingTexts", BindingFlags.Static | BindingFlags.NonPublic);
			_textField = typeFromHandle.GetField("text", BindingFlags.Instance | BindingFlags.NonPublic);
			if (_pendingTextsField == null || _textField == null)
			{
				Logger.Error("[NotificationTextPatch] Failed to find required fields via reflection");
			}
			else
			{
				Logger.Info("[NotificationTextPatch] ✅ Reflection cache initialized successfully");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationTextPatch] Error initializing reflection cache: {0}", arg));
		}
	}

	[HarmonyPatch("ShowNext")]
	[HarmonyPrefix]
	private static void ShowNextPrefix(NotificationText __instance)
	{
		try
		{
			Logger.Info("[NotificationTextPatch] 🔍 ShowNextPrefix called");
			if (!(_pendingTextsField?.GetValue(null) is Queue<string> queue))
			{
				Logger.Error("[NotificationTextPatch] ❌ Failed to get queue via reflection");
				return;
			}
			if (queue.Count == 0)
			{
				Logger.Info("[NotificationTextPatch] Queue is empty, skipping");
				return;
			}
			string nextMessage = queue.Peek();
			Logger.Info("[NotificationTextPatch] 📨 Next message in queue: " + nextMessage);
			if (nextMessage.StartsWith("[DM:SUCCESS]"))
			{
				Logger.Info("[NotificationTextPatch] 🟢 Detected MOD success message");
				NotificationStyleCustomizer.EnableCustomStyle(NotificationStyleCustomizer.NotificationType.Success);
				RemovePrefixFromQueue(queue, "[DM:SUCCESS]");
				_isCurrentNotificationMod = true;
			}
			else if (nextMessage.StartsWith("[DM:ERROR]"))
			{
				Logger.Info("[NotificationTextPatch] 🔴 Detected MOD error message");
				NotificationStyleCustomizer.EnableCustomStyle(NotificationStyleCustomizer.NotificationType.Error);
				RemovePrefixFromQueue(queue, "[DM:ERROR]");
				_isCurrentNotificationMod = true;
			}
			else if (nextMessage.StartsWith("[DM:INFO]"))
			{
				Logger.Info("[NotificationTextPatch] 🔵 Detected MOD info message");
				NotificationStyleCustomizer.EnableCustomStyle(NotificationStyleCustomizer.NotificationType.Info);
				RemovePrefixFromQueue(queue, "[DM:INFO]");
				_isCurrentNotificationMod = true;
			}
			else if (nextMessage.StartsWith("[DM:WARNING]"))
			{
				Logger.Info("[NotificationTextPatch] 🟡 Detected MOD warning message");
				NotificationStyleCustomizer.EnableCustomStyle(NotificationStyleCustomizer.NotificationType.Warning);
				RemovePrefixFromQueue(queue, "[DM:WARNING]");
				_isCurrentNotificationMod = true;
			}
			else
			{
				Logger.Info("[NotificationTextPatch] ⚪ Detected game message, using original style: " + nextMessage);
				NotificationStyleCustomizer.RestoreOriginalStyle();
				_isCurrentNotificationMod = false;
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationTextPatch] Error in ShowNextPrefix: {0}", arg));
		}
	}

	[HarmonyPatch("ShowNext")]
	[HarmonyPostfix]
	private static void ShowNextPostfix()
	{
		try
		{
			if (!_isCurrentNotificationMod)
			{
				Logger.Verbose("[NotificationTextPatch] Scheduling style restoration for game notification");
				NotificationStyleCustomizer.ScheduleStyleRestoration();
			}
			else
			{
				Logger.Verbose("[NotificationTextPatch] Skipping style restoration for MOD notification");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationTextPatch] Error in ShowNextPostfix: {0}", arg));
		}
	}

	private static void RemovePrefixFromQueue(Queue<string> queue, string prefix)
	{
		try
		{
			string item = queue.Dequeue().Replace(prefix, "");
			Queue<string> queue2 = new Queue<string>();
			queue2.Enqueue(item);
			while (queue.Count > 0)
			{
				queue2.Enqueue(queue.Dequeue());
			}
			while (queue2.Count > 0)
			{
				queue.Enqueue(queue2.Dequeue());
			}
			Logger.Verbose("[NotificationTextPatch] ✅ Removed prefix '" + prefix + "' from message");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationTextPatch] Error removing prefix from queue: {0}", arg));
		}
	}
}
