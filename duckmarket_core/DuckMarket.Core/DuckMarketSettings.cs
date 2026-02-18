using System;

namespace DuckMarket.Core;

public static class DuckMarketSettings
{
	private static DuckMarketConfig _config;

	private static bool _initialized;

	public static bool EnableNotifications
	{
		get
		{
			if (!_initialized)
			{
				Initialize();
			}
			return _config.EnableNotifications;
		}
		set
		{
			if (!_initialized)
			{
				Initialize();
			}
			_config.EnableNotifications = value;
			SaveConfig();
		}
	}

	public static bool NotificationSound
	{
		get
		{
			if (!_initialized)
			{
				Initialize();
			}
			return _config.NotificationSound;
		}
		set
		{
			if (!_initialized)
			{
				Initialize();
			}
			_config.NotificationSound = value;
			SaveConfig();
		}
	}

	public static float NotificationDuration
	{
		get
		{
			if (!_initialized)
			{
				Initialize();
			}
			return _config.NotificationDuration;
		}
		set
		{
			if (!_initialized)
			{
				Initialize();
			}
			_config.NotificationDuration = value;
			SaveConfig();
		}
	}

	public static bool ShowRecommendedPrice
	{
		get
		{
			if (!_initialized)
			{
				Initialize();
			}
			return _config.ShowRecommendedPrice;
		}
		set
		{
			if (!_initialized)
			{
				Initialize();
			}
			_config.ShowRecommendedPrice = value;
			SaveConfig();
		}
	}

	public static bool EnableDebugLog
	{
		get
		{
			if (!_initialized)
			{
				Initialize();
			}
			return _config.EnableDebugLog;
		}
		set
		{
			if (!_initialized)
			{
				Initialize();
			}
			_config.EnableDebugLog = value;
			SaveConfig();
		}
	}

	public static string ApiBaseUrl
	{
		get
		{
			if (!_initialized)
			{
				Initialize();
			}
			return string.IsNullOrWhiteSpace(_config.ApiBaseUrl) ? "https://api.example.com/api/v1" : _config.ApiBaseUrl;
		}
		set
		{
			if (!_initialized)
			{
				Initialize();
			}
			_config.ApiBaseUrl = value;
			SaveConfig();
		}
	}

	public static string WsBaseUrl
	{
		get
		{
			if (!_initialized)
			{
				Initialize();
			}
			return string.IsNullOrWhiteSpace(_config.WsBaseUrl) ? "wss://api.example.com/api/v1" : _config.WsBaseUrl;
		}
		set
		{
			if (!_initialized)
			{
				Initialize();
			}
			_config.WsBaseUrl = value;
			SaveConfig();
		}
	}

	public static string VersionsBaseUrl
	{
		get
		{
			if (!_initialized)
			{
				Initialize();
			}
			return string.IsNullOrWhiteSpace(_config.VersionsBaseUrl) ? "https://api.example.com/api/v1/versions" : _config.VersionsBaseUrl;
		}
		set
		{
			if (!_initialized)
			{
				Initialize();
			}
			_config.VersionsBaseUrl = value;
			SaveConfig();
		}
	}

	public static bool AllowInsecureTlsForLoader
	{
		get
		{
			if (!_initialized)
			{
				Initialize();
			}
			return _config.AllowInsecureTlsForLoader;
		}
		set
		{
			if (!_initialized)
			{
				Initialize();
			}
			_config.AllowInsecureTlsForLoader = value;
			SaveConfig();
		}
	}

	public static string SteamWebApiIdentity
	{
		get
		{
			if (!_initialized)
			{
				Initialize();
			}
			if (string.IsNullOrWhiteSpace(_config.SteamWebApiIdentity))
			{
				return "duckmarket";
			}
			return _config.SteamWebApiIdentity;
		}
		set
		{
			if (!_initialized)
			{
				Initialize();
			}
			_config.SteamWebApiIdentity = string.IsNullOrWhiteSpace(value) ? "duckmarket" : value.Trim();
			SaveConfig();
		}
	}

	public static void Initialize()
	{
		if (!_initialized)
		{
			_config = JsonConfigManager.LoadConfig();
			_initialized = true;
			Logger.Info("[DuckMarketSettings] ✅ 设置系统初始化完成");
			Logger.Info("[DuckMarketSettings] 配置文件路径: " + JsonConfigManager.GetConfigFilePath());
		}
	}

	private static void SaveConfig()
	{
		if (!_initialized)
		{
			Logger.Warning("[DuckMarketSettings] 设置系统未初始化,无法保存配置");
		}
		else
		{
			JsonConfigManager.SaveConfig(_config);
		}
	}

	public static void ResetToDefaults()
	{
		if (!_initialized)
		{
			Initialize();
		}
		_config.ResetToDefaults();
		SaveConfig();
		Logger.Info("[DuckMarketSettings] ✅ 设置已重置为默认值");
	}

	public static bool GetBoolSetting(string key, bool defaultValue)
	{
		if (!_initialized)
		{
			Initialize();
		}
		if (!(key == "DuckMarket_EnableNotifications"))
		{
			if (!(key == "DuckMarket_NotificationSound"))
			{
				if (!(key == "DuckMarket_ShowRecommendedPrice"))
				{
					if (key == "DuckMarket_EnableDebugLog")
					{
						return _config.EnableDebugLog;
					}
					return defaultValue;
				}
				return _config.ShowRecommendedPrice;
			}
			return _config.NotificationSound;
		}
		return _config.EnableNotifications;
	}

	public static void SetBoolSetting(string key, bool value)
	{
		if (!_initialized)
		{
			Initialize();
		}
		if (!(key == "DuckMarket_EnableNotifications"))
		{
			if (!(key == "DuckMarket_NotificationSound"))
			{
				if (!(key == "DuckMarket_ShowRecommendedPrice"))
				{
					if (key == "DuckMarket_EnableDebugLog")
					{
						_config.EnableDebugLog = value;
					}
				}
				else
				{
					_config.ShowRecommendedPrice = value;
				}
			}
			else
			{
				_config.NotificationSound = value;
			}
		}
		else
		{
			_config.EnableNotifications = value;
		}
		SaveConfig();
	}

	public static float GetFloatSetting(string key, float defaultValue)
	{
		if (!_initialized)
		{
			Initialize();
		}
		if (key == "DuckMarket_NotificationDuration")
		{
			return _config.NotificationDuration;
		}
		return defaultValue;
	}

	public static void SetFloatSetting(string key, float value)
	{
		if (!_initialized)
		{
			Initialize();
		}
		if (key == "DuckMarket_NotificationDuration")
		{
			_config.NotificationDuration = value;
		}
		SaveConfig();
	}

	public static void SaveAuthToken(string refreshToken, DateTime expiresAt, string steamId, int userId = 0)
	{
		if (!_initialized)
		{
			Initialize();
		}
		_config.RefreshToken = refreshToken;
		_config.TokenExpiresAt = expiresAt;
		_config.LastSteamId = steamId;
		_config.LastUserId = userId;
		SaveConfig();
		Logger.Info(string.Format("[DuckMarketSettings] Auth token saved, expires at: {0:yyyy-MM-dd HH:mm:ss} UTC, user_id: {1}", expiresAt, userId));
	}

	public static string GetRefreshToken()
	{
		if (!_initialized)
		{
			Initialize();
		}
		return _config.RefreshToken;
	}

	public static DateTime GetTokenExpiresAt()
	{
		if (!_initialized)
		{
			Initialize();
		}
		return _config.TokenExpiresAt;
	}

	public static string GetLastSteamId()
	{
		if (!_initialized)
		{
			Initialize();
		}
		return _config.LastSteamId;
	}

	public static bool IsTokenValid()
	{
		if (!_initialized)
		{
			Initialize();
		}
		if (string.IsNullOrEmpty(_config.RefreshToken))
		{
			return false;
		}
		if (_config.TokenExpiresAt == DateTime.MinValue)
		{
			return false;
		}
		return DateTime.UtcNow < _config.TokenExpiresAt.AddDays(-1.0);
	}

	public static void ClearAuthToken()
	{
		if (!_initialized)
		{
			Initialize();
		}
		_config.RefreshToken = string.Empty;
		_config.TokenExpiresAt = DateTime.MinValue;
		_config.LastSteamId = string.Empty;
		SaveConfig();
		Logger.Info("[DuckMarketSettings] Auth token cleared");
	}
}
