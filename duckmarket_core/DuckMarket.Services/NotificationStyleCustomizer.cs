using System;
using System.Collections;
using System.Reflection;
using Duckov.UI;
using Duckov.UI.Animations;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.UI;

namespace DuckMarket.Services;

public static class NotificationStyleCustomizer
{
	public enum NotificationType
	{
		Success,
		Error,
		Info,
		Warning
	}

	private static bool _initialized;

	private static Image _backgroundImage;

	private static TextMeshProUGUI _textComponent;

	private static Image _originalBackground;

	private static Coroutine? _activeRestorationCoroutine;

	private static NotificationText? _notificationTextInstance;

	private static readonly Color SuccessColor = new Color(0.2509804f, 43f / 51f, 0.40392157f, 0.7f);

	private static readonly Color ErrorColor = new Color(1f, 19f / 51f, 19f / 51f, 0.7f);

	private static readonly Color InfoColor = new Color(0.3019608f, 0.6509804f, 1f, 0.7f);

	private static readonly Color WarningColor = new Color(1f, 72f / 85f, 0.3019608f, 0.7f);

	private static readonly Color TextColor = Color.white;

	private static Color _originalBackgroundColor;

	private static Color _originalTextColor;

	public static void Initialize()
	{
		if (_initialized)
		{
			return;
		}
		try
		{
			Logger.Info("[NotificationStyleCustomizer] 🎨 Initializing notification style customization...");
			NotificationText notificationText = Object.FindObjectOfType<NotificationText>();
			if (notificationText == null)
			{
				Logger.Warning("[NotificationStyleCustomizer] NotificationText not found in scene");
				return;
			}
			_notificationTextInstance = notificationText;
			Type typeFromHandle = typeof(NotificationText);
			FieldInfo field = typeFromHandle.GetField("fadeGroup", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null)
			{
				Logger.Error("[NotificationStyleCustomizer] fadeGroup field not found");
				return;
			}
			FadeGroup fadeGroup = field.GetValue(notificationText) as FadeGroup;
			if (fadeGroup == null)
			{
				Logger.Error("[NotificationStyleCustomizer] fadeGroup is null");
				return;
			}
			FieldInfo field2 = typeFromHandle.GetField("text", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field2 == null)
			{
				Logger.Error("[NotificationStyleCustomizer] text field not found");
				return;
			}
			_textComponent = field2.GetValue(notificationText) as TextMeshProUGUI;
			if (_textComponent == null)
			{
				Logger.Error("[NotificationStyleCustomizer] text component is null");
				return;
			}
			_originalTextColor = _textComponent.color;
			Logger.Info(string.Format("[NotificationStyleCustomizer] 📝 Stored original text color: {0}", _originalTextColor));
			Image originalBackgroundImage = FindOriginalBackgroundImage(fadeGroup);
			if (originalBackgroundImage == null)
			{
				Logger.Error("[NotificationStyleCustomizer] Failed to find original background image");
				return;
			}
			Logger.Info("[NotificationStyleCustomizer] Found original background GameObject: " + originalBackgroundImage.gameObject.name);
			Component[] components = originalBackgroundImage.gameObject.GetComponents<Component>();
			Logger.Info(string.Format("[NotificationStyleCustomizer] Original background has {0} components:", components.Length));
			Component[] array = components;
			foreach (Component componentEntry in array)
			{
				Logger.Info("[NotificationStyleCustomizer]   - " + componentEntry.GetType().Name);
				if (componentEntry is Image imageComponent)
				{
					string format = "[NotificationStyleCustomizer]     Image: color={0}, sprite={1}, material={2}, type={3}";
					object[] obj = new object[4]
					{
						imageComponent.color,
						null,
						null,
						imageComponent.type
					};
					Sprite sprite = imageComponent.sprite;
					obj[1] = ((sprite != null) ? sprite.name : null);
					Material material = imageComponent.material;
					obj[2] = ((material != null) ? material.name : null);
					Logger.Info(string.Format(format, obj));
				}
			}
			CanvasGroup canvasGroup = fadeGroup.GetComponent<CanvasGroup>();
			if (canvasGroup != null)
			{
				Logger.Info(string.Format("[NotificationStyleCustomizer] FadeGroup has CanvasGroup: alpha={0}, interactable={1}, blocksRaycasts={2}", canvasGroup.alpha, canvasGroup.interactable, canvasGroup.blocksRaycasts));
			}
			_originalBackground = originalBackgroundImage;
			_originalBackgroundColor = originalBackgroundImage.color;
			_backgroundImage = originalBackgroundImage;
			Logger.Info("[NotificationStyleCustomizer] Will modify original background directly instead of cloning");
			_initialized = true;
			Logger.Info("[NotificationStyleCustomizer] ✅ Initialization complete (using original background)");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationStyleCustomizer] Initialization failed: {0}", arg));
		}
	}

	public static void EnableCustomStyle(NotificationType type)
	{
		Logger.Info(string.Format("[NotificationStyleCustomizer] 🎨 EnableCustomStyle called, type={0}", type));
		if (!_initialized)
		{
			Logger.Info("[NotificationStyleCustomizer] Not initialized, calling Initialize()...");
			Initialize();
		}
		if (_backgroundImage == null || _textComponent == null)
		{
			Logger.Warning("[NotificationStyleCustomizer] Components are null (scene changed?), re-initializing...");
			_initialized = false;
			Initialize();
		}
		if (_activeRestorationCoroutine != null && _notificationTextInstance != null)
		{
			_notificationTextInstance.StopCoroutine(_activeRestorationCoroutine);
			_activeRestorationCoroutine = null;
			Logger.Verbose("[NotificationStyleCustomizer] Cancelled pending restoration coroutine for MOD notification");
		}
		if (_backgroundImage != null)
		{
			Color val = type switch
			{
				NotificationType.Success => SuccessColor, 
				NotificationType.Error => ErrorColor, 
				NotificationType.Info => InfoColor, 
				NotificationType.Warning => WarningColor, 
				_ => SuccessColor, 
			};
			string typeIcon = type switch
			{
				NotificationType.Success => "🟢", 
				NotificationType.Error => "🔴", 
				NotificationType.Info => "🔵", 
				NotificationType.Warning => "🟡", 
				_ => "⚪", 
			};
			_backgroundImage.color = val;
			Logger.Info(string.Format("[NotificationStyleCustomizer] {0} Set background color: {1}", typeIcon, val));
			Logger.Info(string.Format("[NotificationStyleCustomizer] Background Image - enabled: {0}, sprite: {1}, color: {2}", _backgroundImage.enabled, (_backgroundImage.sprite != null) ? "✅" : "❌", _backgroundImage.color));
		}
		else
		{
			Logger.Warning("[NotificationStyleCustomizer] ⚠️ _backgroundImage is null!");
		}
		if (_textComponent != null)
		{
			_textComponent.color = TextColor;
			Logger.Info("[NotificationStyleCustomizer] ✅ Set text color to white");
		}
		else
		{
			Logger.Warning("[NotificationStyleCustomizer] ⚠️ _textComponent is null!");
		}
	}

	[Obsolete("Use EnableCustomStyle(NotificationType) instead")]
	public static void EnableCustomStyle(bool isSuccess)
	{
		EnableCustomStyle((!isSuccess) ? NotificationType.Error : NotificationType.Success);
	}

	public static void RestoreOriginalStyle()
	{
		if (_initialized)
		{
			if (_backgroundImage != null)
			{
				_backgroundImage.color = _originalBackgroundColor;
			}
			if (_textComponent != null)
			{
				_textComponent.color = _originalTextColor;
			}
			Logger.Verbose("[NotificationStyleCustomizer] ⚪ Restored original style");
		}
	}

	public static void ShowNotification(string message, NotificationType type = NotificationType.Success)
	{
		if (!_initialized)
		{
			Initialize();
		}
		string prefixedMessage = type switch
		{
			NotificationType.Success => "[DM:SUCCESS]", 
			NotificationType.Error => "[DM:ERROR]", 
			NotificationType.Info => "[DM:INFO]", 
			NotificationType.Warning => "[DM:WARNING]", 
			_ => "[DM:SUCCESS]", 
		} + message;
		Logger.Info(string.Format("[NotificationStyleCustomizer] 📤 Pushing {0} notification with prefix: {1}", type, prefixedMessage));
		NotificationText.Push(prefixedMessage);
		Logger.Info("[NotificationStyleCustomizer] ✅ Notification pushed to queue");
	}

	[Obsolete("Use ShowNotification(string, NotificationType) instead")]
	public static void ShowNotification(string message, bool isSuccess)
	{
		ShowNotification(message, (!isSuccess) ? NotificationType.Error : NotificationType.Success);
	}

	public static void ScheduleStyleRestoration()
	{
		if (_activeRestorationCoroutine != null && _notificationTextInstance != null)
		{
			_notificationTextInstance.StopCoroutine(_activeRestorationCoroutine);
			Logger.Verbose("[NotificationStyleCustomizer] Cancelled previous restoration coroutine");
		}
		NotificationText notificationText = _notificationTextInstance ?? Object.FindObjectOfType<NotificationText>();
		if (notificationText != null)
		{
			_activeRestorationCoroutine = notificationText.StartCoroutine(RestoreStyleAfterDelay());
		}
	}

	private static IEnumerator RestoreStyleAfterDelay()
	{
		yield return (object)new WaitForSeconds(3.5f);
		RestoreOriginalStyle();
		_activeRestorationCoroutine = null;
		Logger.Verbose("[NotificationStyleCustomizer] Style restoration completed");
	}

	private static Image FindOriginalBackgroundImage(FadeGroup fadeGroup)
	{
		try
		{
			Image[] images = fadeGroup.GetComponentsInChildren<Image>(true);
			Logger.Info(string.Format("[NotificationStyleCustomizer] Found {0} Image components in fadeGroup", images.Length));
			foreach (Image image in images)
			{
				if (image.color.r < 0.3f && image.color.g < 0.3f && image.color.b < 0.3f)
				{
					Logger.Info(string.Format("[NotificationStyleCustomizer] Found original background: {0}, color: {1}", image.gameObject.name, image.color));
					return image;
				}
			}
			Logger.Warning("[NotificationStyleCustomizer] ⚠️ Could not find original background");
			return null;
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[NotificationStyleCustomizer] Error finding original background: {0}", arg));
			return null;
		}
	}
}


