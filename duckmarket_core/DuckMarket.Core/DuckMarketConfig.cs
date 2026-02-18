using System;

namespace DuckMarket.Core;

public class DuckMarketConfig
{
	public bool EnableNotifications { get; set; } = true;

	public bool NotificationSound { get; set; } = true;

	public float NotificationDuration { get; set; } = 5f;

	public bool ShowRecommendedPrice { get; set; } = true;

	public bool EnableDebugLog { get; set; }

	public string RefreshToken { get; set; } = string.Empty;

	public DateTime TokenExpiresAt { get; set; } = DateTime.MinValue;

	public string LastSteamId { get; set; } = string.Empty;

	public int LastUserId { get; set; }

	public string ApiBaseUrl { get; set; } = "https://api.example.com/api/v1";

	public string WsBaseUrl { get; set; } = "wss://api.example.com/api/v1";

	public string VersionsBaseUrl { get; set; } = "https://api.example.com/api/v1/versions";

	public bool AllowInsecureTlsForLoader { get; set; } = false;

	public string SteamWebApiIdentity { get; set; } = "duckmarket";

	public void ResetToDefaults()
	{
		EnableNotifications = true;
		NotificationSound = true;
		NotificationDuration = 5f;
		ShowRecommendedPrice = true;
		EnableDebugLog = false;
		ApiBaseUrl = "https://api.example.com/api/v1";
		WsBaseUrl = "wss://api.example.com/api/v1";
		VersionsBaseUrl = "https://api.example.com/api/v1/versions";
		AllowInsecureTlsForLoader = false;
		SteamWebApiIdentity = "duckmarket";
	}
}
