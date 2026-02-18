using System;
using System.Reflection;
using Cysharp.Threading.Tasks;
using DuckMarket.Core;
using DuckMarket.Network;
using Steamworks;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.UI;

namespace DuckMarket.UI;

public class MainMenuStatusPanel : MonoBehaviour
{
	private static MainMenuStatusPanel instance;

	private Color currentStatusColor = Color.white;

	private string currentStatusKey = "";

	private TextMeshProUGUI statusText;

	private GameObject textObject;

	private void Awake()
	{
		if (instance != null)
		{
			Object.Destroy(gameObject);
			return;
		}
		instance = this;
		Object.DontDestroyOnLoad(gameObject);
		MainMenu.OnMainMenuAwake += OnMainMenuShow;
		MainMenu.OnMainMenuDestroy += OnMainMenuHide;
		LocalizationManager.OnLanguageChanged += OnLanguageChanged;
		Logger.Info("[UI] MainMenuStatusPanel initialized with MainMenu events and language change listener");
	}

	private void OnDestroy()
	{
		MainMenu.OnMainMenuAwake -= OnMainMenuShow;
		MainMenu.OnMainMenuDestroy -= OnMainMenuHide;
		LocalizationManager.OnLanguageChanged -= OnLanguageChanged;
		if (instance == this)
		{
			instance = null;
		}
	}

	private void OnLanguageChanged(LocalizationManager.Language newLanguage)
	{
		try
		{
			if (statusText == null || string.IsNullOrEmpty(currentStatusKey))
			{
				return;
			}
			string localizedStatus = GetLocalizedStatusText(currentStatusKey, statusText.text);
			statusText.text = localizedStatus;
			Logger.Info("[UI] Status text updated to: " + localizedStatus);
		}
		catch (Exception ex)
		{
			Logger.Error("[UI] Error updating status text on language change: " + ex.Message);
		}
	}

	private static string GetLocalizedStatusText(string statusKey, string fallbackText)
	{
		return statusKey switch
		{
			"server_online" => LocalizationStrings.GetServerOnlineText(),
			"server_offline" => LocalizationStrings.GetServerOfflineText(),
			"steam_id_not_found" => LocalizationStrings.GetSteamIdNotFoundText(),
			"checking_server" => LocalizationStrings.GetServerStatusCheckText(),
			"logging_in" => LocalizationStrings.GetLoggingInText(),
			_ => fallbackText,
		};
	}

	private async void OnMainMenuShow()
	{
		Logger.Info("[UI] MainMenu shown, creating status panel...");
		SyncGameLanguage();
		CreateStatusText();
		await UniTask.Delay(TimeSpan.FromSeconds(0.5));
		await CheckServerStatus();
	}

	private void SyncGameLanguage()
	{
		try
		{
			Type type = Type.GetType("SodaCraft.Localizations.LocalizationManager, Assembly-CSharp");
			if (!(type != null))
			{
				return;
			}
			PropertyInfo property = type.GetProperty("CurrentLanguage", BindingFlags.Static | BindingFlags.Public);
			if (property != null)
			{
				object value = property.GetValue(null);
				if (value != null)
				{
					string gameLanguageName = value.ToString();
					Logger.Info("[UI] 检测到游戏语言: " + gameLanguageName);
					LocalizationManager.Language language = MapSodaLanguage(gameLanguageName);
					LocalizationManager.SetLanguage(language);
					Logger.Verbose(string.Format("[UI] ✅ LocalizationManager语言已同步: {0}", language));
				}
			}
		}
		catch (Exception ex)
		{
			Logger.Error("[UI] ❌ 同步游戏语言失败: " + ex.Message);
		}
	}

	private static LocalizationManager.Language MapSodaLanguage(string languageName)
	{
		return languageName switch
		{
			"ChineseSimplified" => LocalizationManager.Language.ChineseSimplified,
			"ChineseTraditional" => LocalizationManager.Language.ChineseTraditional,
			"Japanese" => LocalizationManager.Language.Japanese,
			"Korean" => LocalizationManager.Language.Korean,
			_ => LocalizationManager.Language.English,
		};
	}

	private void OnMainMenuHide()
	{
		Logger.Info("[UI] MainMenu hidden, destroying status panel...");
		if (textObject != null)
		{
			Object.Destroy(textObject);
			textObject = null;
			statusText = null;
		}
	}

	private void CreateStatusText()
	{
		try
		{
			Canvas canvas = gameObject.AddComponent<Canvas>();
			canvas.renderMode = RenderMode.ScreenSpaceOverlay;
			canvas.sortingOrder = 1000;
			CanvasScaler canvasScaler = gameObject.AddComponent<CanvasScaler>();
			canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
			canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
			gameObject.AddComponent<GraphicRaycaster>();
			textObject = new GameObject("DuckMarketStatusText");
			textObject.transform.SetParent(transform, worldPositionStays: false);
			statusText = textObject.AddComponent<TextMeshProUGUI>();
			statusText.fontSize = 16f;
			statusText.alignment = TextAlignmentOptions.BottomRight;
			statusText.color = new Color(1f, 1f, 1f, 0.8f);
			statusText.text = LocalizationStrings.GetServerStatusCheckText();
			statusText.fontStyle = FontStyles.Normal;
			currentStatusKey = "checking_server";
			currentStatusColor = new Color(1f, 1f, 1f, 0.8f);
			RectTransform component = textObject.GetComponent<RectTransform>();
			component.anchorMin = new Vector2(1f, 0f);
			component.anchorMax = new Vector2(1f, 0f);
			component.pivot = new Vector2(1f, 0f);
			component.anchoredPosition = new Vector2(-20f, 80f);
			component.sizeDelta = new Vector2(400f, 70f);
			Logger.Info(string.Format("[UI] Status text created at position {0} (above game version)", component.anchoredPosition));
		}
		catch (Exception ex)
		{
			Logger.Error("[UI] Error creating status text: " + ex.Message + " " + ex.StackTrace);
		}
	}

	private async UniTask CheckServerStatus()
	{
		try
		{
			await UniTask.Delay(TimeSpan.FromSeconds(0.5));
			if (!string.IsNullOrEmpty(ApiClient.AuthToken))
			{
				UpdateStatusText("server_online", LocalizationStrings.GetServerOnlineText(), new Color(0.3f, 1f, 0.3f, 1f));
				Logger.Info("[UI] Already logged in, server online");
				return;
			}
			UpdateStatusText("logging_in", LocalizationStrings.GetLoggingInText(), new Color(1f, 1f, 0.3f, 1f));
			Logger.Info("[UI] Login in progress, waiting...");
			for (int i = 0; i < 10; i++)
			{
				await UniTask.Delay(TimeSpan.FromSeconds(0.5));
				if (!string.IsNullOrEmpty(ApiClient.AuthToken))
				{
					UpdateStatusText("server_online", LocalizationStrings.GetServerOnlineText(), new Color(0.3f, 1f, 0.3f, 1f));
					Logger.Info("[UI] Server online, login successful");
					return;
				}
			}
			UpdateStatusText("server_offline", LocalizationStrings.GetServerOfflineText(), new Color(1f, 0.3f, 0.3f, 1f));
			Logger.Warning("[UI] Server offline or login failed (timeout)");
		}
		catch (Exception ex)
		{
			UpdateStatusText("server_offline", LocalizationStrings.GetServerOfflineText(), new Color(1f, 0.3f, 0.3f, 1f));
			Logger.Error("[UI] Error checking server status: " + ex.Message);
		}
	}

	private void UpdateStatusText(string statusKey, string statusMessage, Color color)
	{
		if (statusText != null)
		{
			statusText.text = statusMessage;
			statusText.color = color;
			currentStatusKey = statusKey;
			currentStatusColor = color;
		}
	}

	private string GetSteamId()
	{
		try
		{
			return SteamUser.GetSteamID().ToString();
		}
		catch (Exception ex)
		{
			Logger.Error("[UI] Error getting Steam ID: " + ex.Message);
			return null;
		}
	}
}




