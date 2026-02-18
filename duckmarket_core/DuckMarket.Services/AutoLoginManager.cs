using System;
using Cysharp.Threading.Tasks;
using DuckMarket.Core;
using DuckMarket.Network;
using Steamworks;

namespace DuckMarket.Services;

public static class AutoLoginManager
{
	private static bool _hasAttemptedLogin;

	private static bool _isLoginInProgress;

	private static DateTime _lastAttemptAtUtc = DateTime.MinValue;

	private static readonly TimeSpan RetryCooldown = TimeSpan.FromSeconds(3.0);

	public static bool IsLoginInProgress => _isLoginInProgress;

	public static async UniTask<bool> TryAutoLoginAsync(bool forceRelogin = false)
	{
		if (_isLoginInProgress && !forceRelogin)
		{
			Logger.Info("[AutoLogin] Login already in progress, waiting...");
			for (int i = 0; i < 300; i++)
			{
				if (!_isLoginInProgress)
				{
					Logger.Info("[AutoLogin] Login completed, returning result");
					return !string.IsNullOrEmpty(ApiClient.AuthToken);
				}
				await UniTask.Delay(TimeSpan.FromMilliseconds(100.0));
			}
			Logger.Warning("[AutoLogin] Login timeout after 30 seconds");
			return false;
		}
		if (_hasAttemptedLogin && !forceRelogin)
		{
			if (!string.IsNullOrEmpty(ApiClient.AuthToken))
			{
				Logger.Info("[AutoLogin] Already attempted login and token exists, skipping");
				return true;
			}
			TimeSpan timeSpan = DateTime.UtcNow - _lastAttemptAtUtc;
			if (timeSpan < RetryCooldown)
			{
				Logger.Info(string.Format("[AutoLogin] Previous attempt failed recently ({0:F1}s ago), cooldown active", timeSpan.TotalSeconds));
				return false;
			}
			Logger.Info("[AutoLogin] Previous attempt failed, retrying auto-login");
		}
		_hasAttemptedLogin = true;
		_lastAttemptAtUtc = DateTime.UtcNow;
		_isLoginInProgress = true;
		try
		{
			string steamIdStr = SteamUser.GetSteamID().ToString();
			string steamUsername = null;
			try
			{
				steamUsername = SteamFriends.GetPersonaName();
				if (!string.IsNullOrEmpty(steamUsername))
				{
					Logger.Info("[AutoLogin] Retrieved Steam username: " + steamUsername);
				}
				else
				{
					Logger.Warning("[AutoLogin] Steam username is empty, will use default");
				}
			}
			catch (Exception ex)
			{
				Logger.Warning("[AutoLogin] Failed to get Steam username: " + ex.Message);
			}
			Logger.Info("[AutoLogin] Checking login status for Steam ID: " + steamIdStr);
			bool success = false;
			string refreshToken = DuckMarketSettings.GetRefreshToken();
			if (!string.IsNullOrEmpty(refreshToken) && DuckMarketSettings.IsTokenValid())
			{
				Logger.Info("[AutoLogin] Found cached refresh token, attempting to refresh...");
				success = await ApiClient.RefreshTokenAsync(refreshToken);
				if (success)
				{
					Logger.Info("[AutoLogin] ✅ Token refreshed successfully");
				}
				else
				{
					Logger.Warning("[AutoLogin] Token refresh failed, clearing cache...");
					DuckMarketSettings.ClearAuthToken();
				}
			}
			if (!success)
			{
				Logger.Info("[AutoLogin] No valid token found, attempting Steam ticket authentication...");
				try
				{
					success = await ApiClient.LoginWithSteamTicketAsync(steamIdStr, steamUsername);
					if (success)
					{
						Logger.Info("[AutoLogin] ✅ Steam ticket authentication successful!");
					}
					else
					{
						Logger.Warning("[AutoLogin] Steam ticket authentication failed");
					}
				}
				catch (Exception ex2)
				{
					Logger.Error("[AutoLogin] Steam ticket authentication error: " + ex2.Message);
				}
			}
			if (!success)
			{
				Logger.Info("[AutoLogin] Steam ticket authentication unavailable, fallback to P2P...");
				try
				{
					success = await ApiClient.LoginWithP2PTicketAsync(steamIdStr, steamUsername);
					if (success)
					{
						Logger.Info("[AutoLogin] ✅ P2P ticket authentication successful!");
					}
					else
					{
						Logger.Warning("[AutoLogin] P2P ticket authentication failed");
					}
				}
				catch (Exception ex3)
				{
					Logger.Error("[AutoLogin] P2P authentication error: " + ex3.Message);
				}
			}
			if (!success)
			{
				Logger.Info("[AutoLogin] P2P authentication not available or failed");
				Logger.Info("[AutoLogin] Please click the status text in main menu to login via web");
			}
			if (success)
			{
				Logger.Info("[AutoLogin] ✅ Login successful: " + steamIdStr);
				Logger.Info("[AutoLogin] WebSocket will connect when player enters game");
			}
			else
			{
				Logger.Warning("[AutoLogin] ⚠️ Not logged in: " + steamIdStr);
				Logger.Warning("[AutoLogin] Please click the status text in main menu to login via web");
			}
			return success;
		}
		catch (Exception ex4)
		{
			Logger.Error("[AutoLogin] Exception during login: " + ex4.Message);
			return false;
		}
		finally
		{
			_isLoginInProgress = false;
			Logger.Info("[AutoLogin] Login process completed");
		}
	}

	public static void Reset()
	{
		_hasAttemptedLogin = false;
		_isLoginInProgress = false;
		_lastAttemptAtUtc = DateTime.MinValue;
		Logger.Info("[AutoLogin] Reset login state");
	}
}


