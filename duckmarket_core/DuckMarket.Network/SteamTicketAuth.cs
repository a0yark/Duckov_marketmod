using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Steamworks;

namespace DuckMarket.Network;

public static class SteamTicketAuth
{
	private static HAuthTicket _currentTicketHandle = HAuthTicket.Invalid;

	private static byte[] _currentTicketData = null;

	private static TaskCompletionSource<bool> _sessionTicketResponseTcs = null;

	private static TaskCompletionSource<(bool success, byte[] ticketData, EResult result)> _webApiTicketResponseTcs = null;

	private static Callback<GetAuthSessionTicketResponse_t> _authTicketCallback;

	private static Callback<GetTicketForWebApiResponse_t> _webApiTicketCallback;

	private static Callback<ValidateAuthTicketResponse_t> _validateTicketCallback;

	private static bool _isInitialized = false;

	private static TaskCompletionSource<(bool isValid, string errorCode)> _peerValidationTcs = null;

	public static void Initialize()
	{
		if (_isInitialized)
		{
			return;
		}
		try
		{
			_authTicketCallback = Callback<GetAuthSessionTicketResponse_t>.Create(OnAuthTicketResponse);
			_webApiTicketCallback = Callback<GetTicketForWebApiResponse_t>.Create(OnWebApiTicketResponse);
			_validateTicketCallback = Callback<ValidateAuthTicketResponse_t>.Create(OnValidateTicketResponse);
			_isInitialized = true;
			Logger.Info("[SteamTicketAuth] Initialized successfully");
		}
		catch (Exception ex)
		{
			Logger.Error("[SteamTicketAuth] Failed to initialize: " + ex.Message);
			throw;
		}
	}

	public static async UniTask<string> GetAuthTicketAsync(bool cancelPrevious = true)
	{
		return await GetAuthSessionTicketAsync(cancelPrevious);
	}

	public static async UniTask<string> GetAuthSessionTicketAsync(bool cancelPrevious = true)
	{
		if (!_isInitialized)
		{
			Logger.Error("[SteamTicketAuth] Not initialized! Call Initialize() first.");
			return null;
		}
		if (!SteamManager.Initialized)
		{
			Logger.Error("[SteamTicketAuth] Steam is not initialized!");
			return null;
		}
		try
		{
			if (cancelPrevious)
			{
				CancelCurrentTicket();
			}
			byte[] ticketBuffer = new byte[1024];
			uint ticketSize = 0u;
			SteamNetworkingIdentity pSteamNetworkingIdentity = default(SteamNetworkingIdentity);
			_currentTicketHandle = SteamUser.GetAuthSessionTicket(ticketBuffer, ticketBuffer.Length, out ticketSize, ref pSteamNetworkingIdentity);
			if (_currentTicketHandle == HAuthTicket.Invalid)
			{
				Logger.Error("[SteamTicketAuth] Failed to get auth session ticket");
				return null;
			}
			Logger.Info(string.Format("[SteamTicketAuth] Ticket requested, handle: {0}, size: {1}", _currentTicketHandle, ticketSize));
			_sessionTicketResponseTcs = new TaskCompletionSource<bool>();
			UniTask rightTask = UniTask.Delay(TimeSpan.FromSeconds(10.0));
			(bool, bool) tuple = await UniTask.WhenAny(UniTask.Create<bool>(async () => await _sessionTicketResponseTcs.Task), rightTask);
			if (!tuple.Item1)
			{
				Logger.Error("[SteamTicketAuth] Ticket response timeout");
				CancelCurrentTicket();
				return null;
			}
			if (!tuple.Item2)
			{
				Logger.Error("[SteamTicketAuth] Ticket validation failed");
				CancelCurrentTicket();
				return null;
			}
			_currentTicketData = new byte[ticketSize];
			Array.Copy(ticketBuffer, _currentTicketData, ticketSize);
			string ticketHex = BitConverter.ToString(_currentTicketData).Replace("-", "");
			Logger.Info(string.Format("[SteamTicketAuth] Ticket generated successfully, hex length: {0}", ticketHex.Length));
			return ticketHex;
		}
		catch (Exception ex)
		{
			Logger.Error("[SteamTicketAuth] Exception in GetAuthTicketAsync: " + ex.Message);
			CancelCurrentTicket();
			return null;
		}
	}

	public static async UniTask<string> GetWebApiAuthTicketAsync(string identity = "duckmarket", bool cancelPrevious = true)
	{
		if (!_isInitialized)
		{
			Logger.Error("[SteamTicketAuth] Not initialized! Call Initialize() first.");
			return null;
		}
		if (!SteamManager.Initialized)
		{
			Logger.Error("[SteamTicketAuth] Steam is not initialized!");
			return null;
		}
		try
		{
			if (cancelPrevious)
			{
				CancelCurrentTicket();
			}
			string identityValue = string.IsNullOrWhiteSpace(identity) ? "duckmarket" : identity.Trim();
			_currentTicketHandle = SteamUser.GetAuthTicketForWebApi(identityValue);
			if (_currentTicketHandle == HAuthTicket.Invalid)
			{
				Logger.Error("[SteamTicketAuth] Failed to get WebApi auth ticket");
				return null;
			}
			Logger.Info(string.Format("[SteamTicketAuth] WebApi ticket requested, handle: {0}, identity: {1}", _currentTicketHandle, identityValue));
			_webApiTicketResponseTcs = new TaskCompletionSource<(bool success, byte[] ticketData, EResult result)>();
			UniTask rightTask = UniTask.Delay(TimeSpan.FromSeconds(10.0));
			(bool, (bool success, byte[] ticketData, EResult result)) tuple = await UniTask.WhenAny(UniTask.Create<(bool success, byte[] ticketData, EResult result)>(async () => await _webApiTicketResponseTcs.Task), rightTask);
			if (!tuple.Item1)
			{
				Logger.Error("[SteamTicketAuth] WebApi ticket response timeout");
				CancelCurrentTicket();
				return null;
			}
			if (!tuple.Item2.success || tuple.Item2.ticketData == null || tuple.Item2.ticketData.Length == 0)
			{
				Logger.Error(string.Format("[SteamTicketAuth] WebApi ticket generation failed: {0}", tuple.Item2.result));
				CancelCurrentTicket();
				return null;
			}
			_currentTicketData = tuple.Item2.ticketData;
			string ticketHex = BitConverter.ToString(_currentTicketData).Replace("-", "");
			Logger.Info(string.Format("[SteamTicketAuth] WebApi ticket generated successfully, hex length: {0}", ticketHex.Length));
			return ticketHex;
		}
		catch (Exception ex)
		{
			Logger.Error("[SteamTicketAuth] Exception in GetWebApiAuthTicketAsync: " + ex.Message);
			CancelCurrentTicket();
			return null;
		}
	}

	private static void OnAuthTicketResponse(GetAuthSessionTicketResponse_t callback)
	{
		Logger.Info(string.Format("[SteamTicketAuth] Ticket response received: Result={0}, Handle={1}", callback.m_eResult, callback.m_hAuthTicket));
		if (callback.m_hAuthTicket != _currentTicketHandle)
		{
			Logger.Warning("[SteamTicketAuth] Received response for different ticket handle");
			return;
		}
		bool isTicketResponseSuccess = callback.m_eResult == EResult.k_EResultOK;
		_sessionTicketResponseTcs?.TrySetResult(isTicketResponseSuccess);
		if (!isTicketResponseSuccess)
		{
			Logger.Error(string.Format("[SteamTicketAuth] Ticket generation failed: {0}", callback.m_eResult));
		}
	}

	private static void OnWebApiTicketResponse(GetTicketForWebApiResponse_t callback)
	{
		Logger.Info(string.Format("[SteamTicketAuth] WebApi ticket response received: Result={0}, Handle={1}, Size={2}", callback.m_eResult, callback.m_hAuthTicket, callback.m_cubTicket));
		if (callback.m_hAuthTicket != _currentTicketHandle)
		{
			Logger.Warning("[SteamTicketAuth] Received WebApi response for different ticket handle");
			return;
		}
		bool isSuccess = callback.m_eResult == EResult.k_EResultOK && callback.m_cubTicket > 0 && callback.m_rgubTicket != null;
		byte[] ticketData = null;
		if (isSuccess)
		{
			ticketData = new byte[callback.m_cubTicket];
			Array.Copy(callback.m_rgubTicket, ticketData, callback.m_cubTicket);
		}
		_webApiTicketResponseTcs?.TrySetResult((isSuccess, ticketData, callback.m_eResult));
	}

	public static void CancelCurrentTicket()
	{
		if (_currentTicketHandle != HAuthTicket.Invalid)
		{
			SteamUser.CancelAuthTicket(_currentTicketHandle);
			Logger.Info(string.Format("[SteamTicketAuth] Cancelled ticket: {0}", _currentTicketHandle));
			_currentTicketHandle = HAuthTicket.Invalid;
		}
		_currentTicketData = null;
		_sessionTicketResponseTcs = null;
		_webApiTicketResponseTcs = null;
	}

	public static async UniTask<(bool isValid, string errorCode)> ValidateTicketForPeerAsync(byte[] ticketBytes, string steamId)
	{
		if (!_isInitialized)
		{
			Logger.Error("[SteamTicketAuth] Not initialized");
			return (false, "NOT_INITIALIZED");
		}
		try
		{
			Logger.Info("[SteamTicketAuth] Validating peer ticket for Steam ID: " + steamId);
			if (!ulong.TryParse(steamId, out var result))
			{
				Logger.Error("[SteamTicketAuth] Invalid Steam ID format: " + steamId);
				return (false, "INVALID_STEAM_ID");
			}
			CSteamID steamIdObj = new CSteamID(result);
			_peerValidationTcs = new TaskCompletionSource<(bool, string)>();
			EBeginAuthSessionResult eBeginAuthSessionResult = SteamUser.BeginAuthSession(ticketBytes, ticketBytes.Length, steamIdObj);
			Logger.Info(string.Format("[SteamTicketAuth] BeginAuthSession result: {0}", eBeginAuthSessionResult));
			if (eBeginAuthSessionResult != EBeginAuthSessionResult.k_EBeginAuthSessionResultOK)
			{
				Logger.Error(string.Format("[SteamTicketAuth] BeginAuthSession failed: {0}", eBeginAuthSessionResult));
				_peerValidationTcs = null;
				return (false, eBeginAuthSessionResult.ToString());
			}
			UniTask<(bool, string)> leftTask = UniTask.RunOnThreadPool<(bool, string)>(async () => await _peerValidationTcs.Task);
			UniTask rightTask = UniTask.Delay(TimeSpan.FromSeconds(10.0));
			var (isValidationCompleted, validationResult) = await UniTask.WhenAny(leftTask, rightTask);
			if (!isValidationCompleted)
			{
				Logger.Error("[SteamTicketAuth] Peer validation timeout");
				SteamUser.EndAuthSession(steamIdObj);
				_peerValidationTcs = null;
				return (false, "TIMEOUT");
			}
			SteamUser.EndAuthSession(steamIdObj);
			_peerValidationTcs = null;
			Logger.Info(string.Format("[SteamTicketAuth] Peer validation result: isValid={0}, errorCode={1}", validationResult.Item1, validationResult.Item2));
			return validationResult;
		}
		catch (Exception ex)
		{
			Logger.Error("[SteamTicketAuth] Error validating peer ticket: " + ex.Message);
			_peerValidationTcs = null;
			return (false, "EXCEPTION");
		}
	}

	private static void OnValidateTicketResponse(ValidateAuthTicketResponse_t response)
	{
		try
		{
			Logger.Info(string.Format("[SteamTicketAuth] Validate ticket response: SteamID={0}, AuthResponse={1}", response.m_SteamID, response.m_eAuthSessionResponse));
			if (_peerValidationTcs == null)
			{
				Logger.Warning("[SteamTicketAuth] Received validate response but no pending validation");
				return;
			}
			bool isPeerAuthSuccess = response.m_eAuthSessionResponse == EAuthSessionResponse.k_EAuthSessionResponseOK;
			string errorCode = (isPeerAuthSuccess ? "" : response.m_eAuthSessionResponse.ToString());
			_peerValidationTcs.TrySetResult((isPeerAuthSuccess, errorCode));
		}
		catch (Exception ex)
		{
			Logger.Error("[SteamTicketAuth] Error in OnValidateTicketResponse: " + ex.Message);
			_peerValidationTcs?.TrySetResult((false, "CALLBACK_ERROR"));
		}
	}

	public static void Cleanup()
	{
		CancelCurrentTicket();
		_authTicketCallback?.Dispose();
		_authTicketCallback = null;
		_webApiTicketCallback?.Dispose();
		_webApiTicketCallback = null;
		_validateTicketCallback?.Dispose();
		_validateTicketCallback = null;
		_isInitialized = false;
		Logger.Info("[SteamTicketAuth] Cleaned up");
	}
}


