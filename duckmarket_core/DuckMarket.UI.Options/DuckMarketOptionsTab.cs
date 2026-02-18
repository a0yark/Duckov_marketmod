using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Cysharp.Threading.Tasks;
using DuckMarket.Core;
using Duckov.Options.UI;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.UI;

namespace DuckMarket.UI.Options;

public static class DuckMarketOptionsTab
{
	private static GameObject _tabButton;

	private static GameObject _tabContent;

	private static GameObject _dropdownTemplate;

	private static GameObject _sliderTemplate;

	private static bool _isInitialized;

	public static async UniTask InitializeAsync(OptionsPanel optionsPanelComponent)
	{
		if (_isInitialized)
		{
			Logger.Verbose("[DuckMarketOptionsTab] Already initialized, skipping");
			return;
		}
		try
		{
			Logger.Info("[DuckMarketOptionsTab] Initializing DuckMarket options tab...");
			if (optionsPanelComponent == null)
			{
				Logger.Warning("[DuckMarketOptionsTab] OptionsPanel component is null");
				return;
			}
			GameObject gameObject = optionsPanelComponent.gameObject;
			Logger.Info("[DuckMarketOptionsTab] Found OptionsPanel: " + gameObject.name);
			OptionsPanel_TabButton[] componentsInChildren = gameObject.GetComponentsInChildren<OptionsPanel_TabButton>(includeInactive: true);
			Logger.Info(string.Format("[DuckMarketOptionsTab] Found {0} tab buttons:", componentsInChildren.Length));
			OptionsPanel_TabButton[] array = componentsInChildren;
			foreach (OptionsPanel_TabButton optionsPanel_TabButton in array)
			{
				Logger.Info("[DuckMarketOptionsTab]   - " + optionsPanel_TabButton.name);
			}
			OptionsPanel_TabButton optionsPanel_TabButton2 = componentsInChildren.FirstOrDefault((OptionsPanel_TabButton b) => b.name == "Common");
			if (optionsPanel_TabButton2 == null)
			{
				Logger.Error("[DuckMarketOptionsTab] Template button not found");
				return;
			}
			Logger.Info("[DuckMarketOptionsTab] Using template: " + optionsPanel_TabButton2.name);
			_tabButton = UnityEngine.Object.Instantiate(optionsPanel_TabButton2.gameObject, optionsPanel_TabButton2.transform.parent);
			_tabButton.name = "DuckMarketTab";
			TextMeshProUGUI componentInChildren = _tabButton.GetComponentInChildren<TextMeshProUGUI>();
			if (componentInChildren != null)
			{
				MonoBehaviour[] components = componentInChildren.GetComponents<MonoBehaviour>();
				foreach (MonoBehaviour monoBehaviour in components)
				{
					if (monoBehaviour.GetType().Name == "TextLocalizor")
					{
						UnityEngine.Object.Destroy(monoBehaviour);
						Logger.Info("[DuckMarketOptionsTab] Destroyed original TextLocalizor");
					}
				}
				Type type = Type.GetType("SodaCraft.Localizations.TextLocalizor, Assembly-CSharp");
				if (type != null)
				{
					MonoBehaviour monoBehaviour2 = componentInChildren.gameObject.AddComponent(type) as MonoBehaviour;
					if (monoBehaviour2 != null)
					{
						FieldInfo field = type.GetField("key", BindingFlags.Instance | BindingFlags.NonPublic);
						if (field != null)
						{
							field.SetValue(monoBehaviour2, "options.tab.duckmarket");
							Logger.Info("[DuckMarketOptionsTab] Set new TextLocalizor key to 'options.tab.duckmarket'");
						}
						MethodInfo method = type.GetMethod("RefreshText", BindingFlags.Instance | BindingFlags.NonPublic);
						if (method != null)
						{
							method.Invoke(monoBehaviour2, null);
							Logger.Info("[DuckMarketOptionsTab] Refreshed tab button text");
						}
					}
				}
				else
				{
					componentInChildren.text = LocalizationManager.GetText("options.tab.duckmarket", "鸭鸭市场");
					Logger.Warning("[DuckMarketOptionsTab] Could not find TextLocalizor type, using manual text");
				}
			}
			OptionsPanel_TabButton component = _tabButton.GetComponent<OptionsPanel_TabButton>();
			FieldInfo field2 = typeof(OptionsPanel_TabButton).GetField("tab", BindingFlags.Instance | BindingFlags.NonPublic);
			FieldInfo field3 = typeof(OptionsPanel_TabButton).GetField("selectedIndicator", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field2 == null || field3 == null)
			{
				Logger.Error("[DuckMarketOptionsTab] Failed to get tab or selectedIndicator field");
				UnityEngine.Object.Destroy(_tabButton);
				return;
			}
			Logger.Info("[DuckMarketOptionsTab] tabField: " + ((field2 != null) ? "found" : "null"));
			Logger.Info("[DuckMarketOptionsTab] selectedIndicatorField: " + ((field3 != null) ? "found" : "null"));
			GameObject gameObject2 = field2.GetValue(optionsPanel_TabButton2) as GameObject;
			if (gameObject2 == null)
			{
				Logger.Error("[DuckMarketOptionsTab] Template tab is null");
				UnityEngine.Object.Destroy(_tabButton);
				return;
			}
			GameObject gameObject3 = UnityEngine.Object.Instantiate(gameObject2, gameObject2.transform.parent);
			gameObject3.name = "DuckMarketTabContent";
			gameObject3.SetActive(value: false);
			foreach (Transform item in gameObject3.transform)
			{
				UnityEngine.Object.Destroy(item.gameObject);
			}
			field2.SetValue(component, gameObject3);
			_tabContent = gameObject3;
			Logger.Info("[DuckMarketOptionsTab] New tab content created and cleared");
			await UniTask.Yield();
			await FindTemplatesAsync();
			await CreateSettingsUIAsync();
			RegisterToOptionsPanel(optionsPanelComponent);
			_isInitialized = true;
			Logger.Info("[DuckMarketOptionsTab] ✅ DuckMarket options tab initialized successfully");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[DuckMarketOptionsTab] Error initializing options tab: {0}", arg));
		}
	}

	private static async UniTask FindTemplatesAsync()
	{
		await UniTask.Yield();
		Logger.Info("[DuckMarketOptionsTab] Finding templates...");
		_dropdownTemplate = UnityEngine.Object.FindObjectsOfType<OptionsUIEntry_Dropdown>(includeInactive: true).FirstOrDefault((OptionsUIEntry_Dropdown d) => d.name == "UI_Resolution")?.gameObject;
		if (_dropdownTemplate != null)
		{
			Logger.Info("[DuckMarketOptionsTab] Found Dropdown template: " + _dropdownTemplate.name);
		}
		else
		{
			Logger.Error("[DuckMarketOptionsTab] Dropdown template not found!");
		}
		_sliderTemplate = UnityEngine.Object.FindObjectsOfType<OptionsUIEntry_Slider>(includeInactive: true).FirstOrDefault((OptionsUIEntry_Slider s) => s.name == "UI_MouseSensitivity")?.gameObject;
		if (_sliderTemplate != null)
		{
			Logger.Info("[DuckMarketOptionsTab] Found Slider template: " + _sliderTemplate.name);
		}
		else
		{
			Logger.Error("[DuckMarketOptionsTab] Slider template not found!");
		}
	}

	private static async UniTask CreateSettingsUIAsync()
	{
		await UniTask.Yield();
		if (_dropdownTemplate == null || _sliderTemplate == null)
		{
			Logger.Error("[DuckMarketOptionsTab] Templates not found, cannot create settings UI");
			return;
		}
		Logger.Info("[DuckMarketOptionsTab] Creating settings UI...");
		CreateSteamIdDisplay();
		CreateToggleSetting("DuckMarket_EnableNotifications", "options.enable_notifications", "启用售出通知", DuckMarketSettings.EnableNotifications);
		CreateToggleSetting("DuckMarket_NotificationSound", "options.notification_sound", "通知声音", DuckMarketSettings.NotificationSound);
		CreateSliderSetting("DuckMarket_NotificationDuration", "options.notification_duration", "通知显示时长", DuckMarketSettings.NotificationDuration, 1f, 10f);
		CreateToggleSetting("DuckMarket_ShowRecommendedPrice", "options.show_recommended_price", "显示推荐价格", DuckMarketSettings.ShowRecommendedPrice);
		CreateToggleSetting("DuckMarket_EnableDebugLog", "options.enable_debug_log", "启用调试日志", DuckMarketSettings.EnableDebugLog);
		Logger.Info("[DuckMarketOptionsTab] Settings UI created successfully");
	}

	private static void CreateToggleSetting(string key, string localizationKey, string defaultText, bool defaultValue)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(_dropdownTemplate, _tabContent.transform);
		gameObject.name = key;
		gameObject.SetActive(value: true);
		OptionsUIEntry_Dropdown component = gameObject.GetComponent<OptionsUIEntry_Dropdown>();
		if (component == null)
		{
			Logger.Error("[DuckMarketOptionsTab] Failed to find OptionsUIEntry_Dropdown component on " + gameObject.name);
			return;
		}
		FieldInfo field = component.GetType().GetField("provider", BindingFlags.Instance | BindingFlags.NonPublic);
		if (field != null)
		{
			DuckMarketBoolProvider duckMarketBoolProvider = gameObject.AddComponent<DuckMarketBoolProvider>();
			duckMarketBoolProvider.Initialize(key, defaultValue);
			field.SetValue(component, duckMarketBoolProvider);
			Logger.Verbose("[DuckMarketOptionsTab] Set custom provider for " + key);
		}
		TextMeshProUGUI componentInChildren = gameObject.GetComponentInChildren<TextMeshProUGUI>();
		if (componentInChildren != null)
		{
			Type type = Type.GetType("SodaCraft.Localizations.TextLocalizor, Assembly-CSharp");
			if (type != null)
			{
				Component component2 = componentInChildren.GetComponent(type);
				if (component2 != null)
				{
					FieldInfo field2 = type.GetField("key", BindingFlags.Instance | BindingFlags.NonPublic);
					if (field2 != null)
					{
						field2.SetValue(component2, key);
						MethodInfo method = type.GetMethod("RefreshText", BindingFlags.Instance | BindingFlags.NonPublic);
						if (method != null)
						{
							method.Invoke(component2, null);
						}
						Logger.Verbose("[DuckMarketOptionsTab] Updated TextLocalizor key to '" + key + "' for setting");
					}
				}
				else
				{
					MonoBehaviour monoBehaviour = componentInChildren.gameObject.AddComponent(type) as MonoBehaviour;
					if (monoBehaviour != null)
					{
						FieldInfo field3 = type.GetField("key", BindingFlags.Instance | BindingFlags.NonPublic);
						if (field3 != null)
						{
							field3.SetValue(monoBehaviour, key);
							MethodInfo method2 = type.GetMethod("RefreshText", BindingFlags.Instance | BindingFlags.NonPublic);
							if (method2 != null)
							{
								method2.Invoke(monoBehaviour, null);
							}
						}
					}
				}
			}
			else
			{
				componentInChildren.text = defaultText;
				Logger.Warning("[DuckMarketOptionsTab] Could not find TextLocalizor type, using manual text: " + defaultText);
			}
		}
		Logger.Info("[DuckMarketOptionsTab] Created Toggle setting: " + key);
	}

	private static void CreateSliderSetting(string key, string localizationKey, string defaultText, float defaultValue, float minValue, float maxValue)
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(_sliderTemplate, _tabContent.transform);
		gameObject.name = key;
		gameObject.SetActive(value: true);
		OptionsUIEntry_Slider component = gameObject.GetComponent<OptionsUIEntry_Slider>();
		if (component == null)
		{
			Logger.Error("[DuckMarketOptionsTab] Failed to find OptionsUIEntry_Slider component on " + gameObject.name);
			return;
		}
		Type type = component.GetType();
		FieldInfo field = type.GetField("key", BindingFlags.Instance | BindingFlags.NonPublic);
		FieldInfo field2 = type.GetField("defaultValue", BindingFlags.Instance | BindingFlags.NonPublic);
		FieldInfo field3 = type.GetField("slider", BindingFlags.Instance | BindingFlags.NonPublic);
		if (field != null)
		{
			field.SetValue(component, key);
		}
		if (field2 != null)
		{
			field2.SetValue(component, defaultValue);
		}
		if (field3 != null)
		{
			Slider slider = field3.GetValue(component) as Slider;
			if (slider != null)
			{
				slider.minValue = minValue;
				slider.maxValue = maxValue;
				slider.value = DuckMarketSettings.GetFloatSetting(key, defaultValue);
			}
		}
		Logger.Info("[DuckMarketOptionsTab] Created Slider setting: " + key);
	}

	private static void CreateSteamIdDisplay()
	{
		GameObject gameObject = UnityEngine.Object.Instantiate(_dropdownTemplate, _tabContent.transform);
		gameObject.name = "DuckMarket_SteamIdDisplay";
		gameObject.SetActive(value: true);
		OptionsUIEntry_Dropdown component = gameObject.GetComponent<OptionsUIEntry_Dropdown>();
		if (component == null)
		{
			Logger.Error("[DuckMarketOptionsTab] Failed to find OptionsUIEntry_Dropdown component for SteamIdDisplay");
			return;
		}
		FieldInfo field = component.GetType().GetField("provider", BindingFlags.Instance | BindingFlags.NonPublic);
		if (field != null)
		{
			DuckMarketSteamIdProvider duckMarketSteamIdProvider = gameObject.AddComponent<DuckMarketSteamIdProvider>();
			duckMarketSteamIdProvider.Initialize();
			field.SetValue(component, duckMarketSteamIdProvider);
			Logger.Verbose("[DuckMarketOptionsTab] Set custom provider for SteamIdDisplay");
		}
		TMP_Dropdown componentInChildren = gameObject.GetComponentInChildren<TMP_Dropdown>(includeInactive: true);
		if (componentInChildren != null)
		{
			componentInChildren.interactable = false;
		}
		Logger.Info("[DuckMarketOptionsTab] Created Steam ID display");
	}

	private static void RegisterToOptionsPanel(OptionsPanel optionsPanel)
	{
		try
		{
			Type typeFromHandle = typeof(OptionsPanel);
			FieldInfo field = typeFromHandle.GetField("tabButtons", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null)
			{
				Logger.Error("[DuckMarketOptionsTab] Failed to get tabButtons field");
				return;
			}
			if (!(field.GetValue(optionsPanel) is IList list))
			{
				Logger.Error("[DuckMarketOptionsTab] tabButtons is null");
				return;
			}
			OptionsPanel_TabButton component = _tabButton.GetComponent<OptionsPanel_TabButton>();
			if (component != null)
			{
				list.Add(component);
				Logger.Info(string.Format("[DuckMarketOptionsTab] ✅ Registered to OptionsPanel, total tabs: {0}", list.Count));
				MethodInfo method = typeFromHandle.GetMethod("Setup", BindingFlags.Instance | BindingFlags.NonPublic);
				if (method != null)
				{
					method.Invoke(optionsPanel, null);
					Logger.Info("[DuckMarketOptionsTab] ✅ Called OptionsPanel.Setup() to register click events");
				}
				else
				{
					Logger.Error("[DuckMarketOptionsTab] Failed to find Setup method");
				}
			}
			else
			{
				Logger.Error("[DuckMarketOptionsTab] Failed to get OptionsPanel_TabButton component");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[DuckMarketOptionsTab] Error registering to OptionsPanel: {0}", arg));
		}
	}
}




