using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using DuckMarket.Core;
using DuckMarket.Services;
using Newtonsoft.Json;

namespace DuckMarket.Network;

public static class WebSocketClient
{
	private const int MAX_RECONNECT_ATTEMPTS = 10;

	private const int BASE_RECONNECT_DELAY_SECONDS = 4;

	private static ClientWebSocket? _webSocket;

	private static CancellationTokenSource? _cancellationTokenSource;

	private static string? _wsUrl;

	private static string _lastToken = "";

	private static int _lastSaveSlot;

	private static int _reconnectAttempts;

	private static readonly Random _random = new Random();

	private static bool _authenticationFailed;

	private static bool _isReconnecting;

	public static bool IsConnected { get; private set; }

	public static event Action<WebSocketMessage>? OnMessageReceived;

	public static event Action<bool>? OnConnectionStateChanged;

	public static async UniTask<bool> ConnectAsync(string token, int saveSlot)
	{

		try
		{
			if (IsConnected)
			{
				Logger.Warning("[WebSocketClient] Already connected");
				return true;
			}
			_lastToken = token;
			_lastSaveSlot = saveSlot;
			string webSocketBaseUrl = ApiClient.GetWebSocketBaseUrl();
			_wsUrl = string.Format("{0}/ws?token={1}&save_slot={2}", webSocketBaseUrl, token, saveSlot);
			Logger.Verbose("[WebSocketClient] WebSocket URL: " + _wsUrl);
			Logger.Info(string.Format("[WebSocketClient] Connecting to WebSocket (save_slot={0})", saveSlot));
			_webSocket = new ClientWebSocket();
			_webSocket.Options.SetRequestHeader("User-Agent", ModVersion.UserAgent ?? "");
			_cancellationTokenSource = new CancellationTokenSource();
			await _webSocket.ConnectAsync(new Uri(_wsUrl), _cancellationTokenSource.Token);
			Logger.Verbose(string.Format("[WebSocketClient] ConnectAsync completed, State: {0}", _webSocket.State));
			IsConnected = true;
			_reconnectAttempts = 0;
			WebSocketClient.OnConnectionStateChanged?.Invoke(obj: true);
			Logger.Info("[WebSocketClient] Connected successfully");
			await UniTask.Delay(100);
			Logger.Verbose(string.Format("[WebSocketClient] After delay, State: {0}", _webSocket.State));
			Logger.Verbose("[WebSocketClient] Starting ReceiveMessagesAsync...");
			ReceiveMessagesAsync().Forget();
			Logger.Verbose("[WebSocketClient] Starting SendPingAsync...");
			SendPingAsync().Forget();
			Logger.Verbose(string.Format("[WebSocketClient] All tasks started, State: {0}", _webSocket.State));
			return true;
		}
		catch (Exception ex)
		{
			Logger.Error("[WebSocketClient] Connection error: " + ex.Message);
			IsConnected = false;
			WebSocketClient.OnConnectionStateChanged?.Invoke(obj: false);
			return false;
		}
	}

	public static async UniTask DisconnectAsync(bool isIntentional = true)
	{
		try
		{
			if (IsConnected && _webSocket != null)
			{
				Logger.Info(string.Format("[WebSocketClient] Disconnecting... (Intentional: {0})", isIntentional));
				_cancellationTokenSource?.Cancel();
				if (_webSocket.State == WebSocketState.Open)
				{
					await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnecting", CancellationToken.None);
				}
				_webSocket?.Dispose();
				_webSocket = null;
				_cancellationTokenSource?.Dispose();
				_cancellationTokenSource = null;
				IsConnected = false;
				WebSocketClient.OnConnectionStateChanged?.Invoke(obj: false);
				if (!isIntentional)
				{
					Logger.Warning("[WebSocketClient] ⚠️ 非主动断开连接，播放错误音效并显示通知");
					_isReconnecting = true;
					SoundManager.PlayErrorSound();
					NotificationService.ShowNotification(LocalizationManager.GetText("websocket.disconnected", "市场连接已断开"), playSound: false, NotificationStyleCustomizer.NotificationType.Error);
				}
				else
				{
					_isReconnecting = false;
				}
				Logger.Info("[WebSocketClient] Disconnected");
			}
		}
		catch (Exception ex)
		{
			Logger.Error("[WebSocketClient] Disconnect error: " + ex.Message);
		}
	}

	private static async UniTaskVoid ReceiveMessagesAsync()
	{
		byte[] buffer = new byte[4096];
		List<byte> messageBuffer = new List<byte>();
		Logger.Verbose("[WebSocketClient] ReceiveMessagesAsync started");
		try
		{
			while (IsConnected && _webSocket != null && _webSocket.State == WebSocketState.Open)
			{
				Logger.Verbose(string.Format("[WebSocketClient] Waiting for message... (State: {0})", _webSocket.State));
				WebSocketReceiveResult webSocketReceiveResult = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), _cancellationTokenSource.Token);
				Logger.Verbose(string.Format("[WebSocketClient] ReceiveAsync returned: MessageType={0}, Count={1}, EndOfMessage={2}", webSocketReceiveResult.MessageType, webSocketReceiveResult.Count, webSocketReceiveResult.EndOfMessage));
				if (webSocketReceiveResult.MessageType == WebSocketMessageType.Close)
				{
					Logger.Info("[WebSocketClient] Server closed connection");
					await DisconnectAsync(isIntentional: false);
					break;
				}
				if (webSocketReceiveResult.MessageType != WebSocketMessageType.Text)
				{
					continue;
				}
				messageBuffer.AddRange(new ArraySegment<byte>(buffer, 0, webSocketReceiveResult.Count));
				Logger.Verbose(string.Format("[WebSocketClient] Received fragment: {0} bytes, EndOfMessage: {1}", webSocketReceiveResult.Count, webSocketReceiveResult.EndOfMessage));
				if (webSocketReceiveResult.EndOfMessage)
				{
					string message = Encoding.UTF8.GetString(messageBuffer.ToArray());
					messageBuffer.Clear();
					Logger.Verbose("[WebSocketClient] Received complete message: " + message);
					try
					{
						WebSocketMessage webSocketMessage = JsonConvert.DeserializeObject<WebSocketMessage>(message);
						if (webSocketMessage != null)
						{
							if (webSocketMessage.type != "pong")
							{
								Logger.Info("[WebSocketClient] 📨 Received message type: " + webSocketMessage.type);
							}
							else
							{
								Logger.Verbose("[WebSocketClient] Parsed message type: " + webSocketMessage.type);
							}
							if (webSocketMessage.type == "error" && webSocketMessage.message != null && (webSocketMessage.message.Contains("authentication") || webSocketMessage.message.Contains("unauthorized") || webSocketMessage.message.Contains("token") || webSocketMessage.message.Contains("鉴权") || webSocketMessage.message.Contains("认证")))
							{
								Logger.Error("[WebSocketClient] 🔐 Authentication failed: " + webSocketMessage.message);
								_authenticationFailed = true;
								await DisconnectAsync(isIntentional: false);
								TriggerReauthenticationAsync().Forget();
								break;
							}
							WebSocketClient.OnMessageReceived?.Invoke(webSocketMessage);
						}
					}
					catch (Exception ex)
					{
						Logger.Error("[WebSocketClient] Error parsing message: " + ex.Message);
						Logger.Error("[WebSocketClient] Message content: " + message);
					}
				}
				else
				{
					Logger.Verbose("[WebSocketClient] Waiting for more fragments...");
				}
			}
		}
		catch (OperationCanceledException)
		{
			Logger.Info("[WebSocketClient] Receive operation cancelled");
		}
		catch (Exception ex3)
		{
			Logger.Error("[WebSocketClient] Receive error: " + ex3.Message);
			await DisconnectAsync(isIntentional: false);
			TryReconnectAsync().Forget();
		}
	}

	public static async UniTask SendMessageAsync(object message)
	{
		try
		{
			if (!IsConnected || _webSocket == null || _webSocket.State != WebSocketState.Open)
			{
				Logger.Warning("[WebSocketClient] Cannot send message: not connected");
				return;
			}
			string json = JsonConvert.SerializeObject(message);
			byte[] bytes = Encoding.UTF8.GetBytes(json);
			await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, endOfMessage: true, _cancellationTokenSource.Token);
			Logger.Verbose("[WebSocketClient] Sent message: " + json);
		}
		catch (Exception ex)
		{
			Logger.Error("[WebSocketClient] Error sending message: " + ex.Message);
		}
	}

	private static async UniTaskVoid SendPingAsync()
	{

		try
		{
			while (IsConnected && _webSocket != null && _webSocket.State == WebSocketState.Open)
			{
				await UniTask.Delay(TimeSpan.FromSeconds(30.0));
				if (IsConnected && _webSocket != null && _webSocket.State == WebSocketState.Open)
				{
					string s = JsonConvert.SerializeObject(new
					{
						type = "ping"
					});
					byte[] bytes = Encoding.UTF8.GetBytes(s);
					await _webSocket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, endOfMessage: true, _cancellationTokenSource.Token);
					continue;
				}
				break;
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			Logger.Error("[WebSocketClient] Ping error: " + ex2.Message);
		}
	}

	private static async UniTaskVoid TryReconnectAsync()
	{
		if (_authenticationFailed)
		{
			Logger.Warning("[WebSocketClient] 🔐 Authentication failed, stopping reconnection attempts");
			Logger.Verbose("[WebSocketClient] Waiting for re-authentication...");
			return;
		}
		if (_reconnectAttempts >= 10)
		{
			Logger.Warning(string.Format("[WebSocketClient] Max reconnection attempts ({0}) reached. Will retry after longer delay...", 10));
			await UniTask.Delay(TimeSpan.FromSeconds(60.0));
			_reconnectAttempts = 0;
			Logger.Info("[WebSocketClient] Resetting reconnection attempts, trying again...");
		}
		_reconnectAttempts++;
		int baseDelaySeconds = 4 * (int)Math.Pow(2.0, Math.Min(_reconnectAttempts - 1, 4));
		int jitterSeconds = _random.Next(0, baseDelaySeconds + 1);
		int totalDelaySeconds = baseDelaySeconds + jitterSeconds;
		Logger.Info(string.Format("[WebSocketClient] Attempting to reconnect ({0}/{1})...", _reconnectAttempts, 10));
		Logger.Info(string.Format("[WebSocketClient] Reconnect delay: {0}s (base) + {1}s (jitter) = {2}s (total)", baseDelaySeconds, jitterSeconds, totalDelaySeconds));
		await UniTask.Delay(TimeSpan.FromSeconds(totalDelaySeconds));
		if (await ConnectAsync(_lastToken, _lastSaveSlot))
		{
			Logger.Info("[WebSocketClient] Reconnection successful!");
			if (_isReconnecting)
			{
				_isReconnecting = false;
				SoundManager.PlaySuccessSound();
				NotificationService.ShowNotification(LocalizationManager.GetText("websocket.reconnected", "市场连接已恢复"), playSound: false);
				Logger.Info("[WebSocketClient] ✅ Reconnection notification sent");
			}
		}
		else
		{
			Logger.Warning(string.Format("[WebSocketClient] Reconnection attempt {0} failed", _reconnectAttempts));
			TryReconnectAsync().Forget();
		}
	}

	public static async UniTask EnsureConnectionAsync()
	{
		if (IsConnected)
		{
			Logger.Info("[WebSocketClient] Already connected");
			return;
		}
		if (string.IsNullOrEmpty(_lastToken))
		{
			Logger.Warning("[WebSocketClient] No saved token for reconnection");
			return;
		}
		Logger.Info("[WebSocketClient] Attempting to restore connection...");
		await ConnectAsync(_lastToken, _lastSaveSlot);
	}

	private static async UniTaskVoid TriggerReauthenticationAsync()
	{

		try
		{
			Logger.Info("[WebSocketClient] 🔐 Triggering re-authentication...");
			await UniTask.Delay(TimeSpan.FromSeconds(1.0));
			if (await AutoLoginManager.TryAutoLoginAsync(forceRelogin: true))
			{
				Logger.Info("[WebSocketClient] ✅ Re-authentication successful!");
				_authenticationFailed = false;
				_reconnectAttempts = 0;
				Logger.Info("[WebSocketClient] Attempting to reconnect with new token...");
				await ConnectAsync(ApiClient.AuthToken, _lastSaveSlot);
			}
			else
			{
				Logger.Error("[WebSocketClient] ❌ Re-authentication failed");
			}
		}
		catch (Exception ex)
		{
			Logger.Error("[WebSocketClient] Error during re-authentication: " + ex.Message);
		}
	}

	public static void ResetAuthenticationFailure()
	{
		_authenticationFailed = false;
		_reconnectAttempts = 0;
		Logger.Info("[WebSocketClient] Authentication failure flag reset");
	}

	private static async UniTaskVoid FetchPendingNotificationsAsync(int saveSlot)
	{

		try
		{
			await UniTask.Delay(TimeSpan.FromSeconds(2.0));
			Logger.Info("[WebSocketClient] Fetching pending notifications...");
			List<ApiClient.PendingNotification> list = await ApiClient.GetPendingNotificationsAsync(saveSlot);
			if (list == null || list.Count == 0)
			{
				Logger.Info("[WebSocketClient] No pending notifications");
				return;
			}
			Logger.Info(string.Format("[WebSocketClient] Found {0} pending notifications, processing...", list.Count));
			foreach (ApiClient.PendingNotification item in list)
			{
				try
				{
					if (item.notification_data == null)
					{
						Logger.Warning(string.Format("[WebSocketClient] Notification {0} has no data", item.notification_id));
						continue;
					}
					string notification_type = item.notification_type;
					WebSocketMessage webSocketMessage;
					if (!(notification_type == "item_sold"))
					{
						if (!(notification_type == "purchase_order_fulfilled"))
						{
							if (!(notification_type == "fulfillment_success"))
							{
								if (notification_type == "listing_expired")
								{
									webSocketMessage = new WebSocketMessage
									{
										type = "listing_expired",
										notification_id = item.notification_id,
										item_type_id = GetIntFromDict(item.notification_data, "item_type_id"),
										item_name = GetStringFromDict(item.notification_data, "item_name"),
										quantity = GetIntFromDict(item.notification_data, "quantity"),
										durability = GetFloatFromDict(item.notification_data, "durability"),
										durability_loss = GetFloatFromDict(item.notification_data, "durability_loss")
									};
									goto IL_0519;
								}
								Logger.Warning("[WebSocketClient] Unknown notification type: " + item.notification_type);
								continue;
							}
							webSocketMessage = new WebSocketMessage
							{
								type = "fulfillment_success",
								notification_id = item.notification_id,
								order_id = GetIntFromDict(item.notification_data, "order_id"),
								item_name = GetStringFromDict(item.notification_data, "item_name"),
								quantity = GetIntFromDict(item.notification_data, "quantity"),
								revenue = GetLongFromDict(item.notification_data, "revenue"),
								tax_paid = GetLongFromDict(item.notification_data, "tax_paid")
							};
							goto IL_0519;
						}
						webSocketMessage = new WebSocketMessage
						{
							type = "purchase_order_fulfilled",
							notification_id = item.notification_id,
							order_id = GetIntFromDict(item.notification_data, "order_id"),
							item_type_id = GetIntFromDict(item.notification_data, "item_type_id"),
							item_name = GetStringFromDict(item.notification_data, "item_name"),
							quantity_fulfilled = GetIntFromDict(item.notification_data, "quantity_fulfilled"),
							order_status = GetStringFromDict(item.notification_data, "order_status"),
							remaining_quantity = GetIntFromDict(item.notification_data, "remaining_quantity"),
							seller_id = GetIntFromDict(item.notification_data, "seller_id"),
							seller_name = GetStringFromDict(item.notification_data, "seller_name"),
							durability = GetFloatFromDict(item.notification_data, "durability"),
							max_durability = GetFloatFromDict(item.notification_data, "max_durability"),
							durability_loss = GetFloatFromDict(item.notification_data, "durability_loss")
						};
						goto IL_0519;
					}
					webSocketMessage = new WebSocketMessage
					{
						type = "item_sold",
						notification_id = item.notification_id,
						purchase_id = GetIntFromDict(item.notification_data, "purchase_id"),
						item_name = GetStringFromDict(item.notification_data, "item_name"),
						item_type_id = GetIntFromDict(item.notification_data, "item_type_id"),
						quantity = GetIntFromDict(item.notification_data, "quantity"),
						price_per_unit = GetLongFromDict(item.notification_data, "price_per_unit"),
						total_price = GetLongFromDict(item.notification_data, "total_price"),
						buyer_id = GetIntFromDict(item.notification_data, "buyer_id"),
						buyer_username = GetStringFromDict(item.notification_data, "buyer_username")
					};
					goto IL_0519;
					IL_0519:
					if (webSocketMessage != null)
					{
						WebSocketClient.OnMessageReceived?.Invoke(webSocketMessage);
						Logger.Info(string.Format("[WebSocketClient] Processed pending {0} notification {1}", item.notification_type, item.notification_id));
					}
				}
				catch (Exception ex)
				{
					Logger.Error(string.Format("[WebSocketClient] Error processing pending notification {0}: {1}", item.notification_id, ex.Message));
				}
			}
			Logger.Info(string.Format("[WebSocketClient] ✅ Processed {0} pending notifications", list.Count));
		}
		catch (Exception ex2)
		{
			Logger.Error("[WebSocketClient] Error fetching pending notifications: " + ex2.Message);
		}
	}

	private static int? GetIntFromDict(Dictionary<string, object> dict, string key)
	{
		if (dict.TryGetValue(key, out object value))
		{
			if (value is long longValue)
			{
				return (int)longValue;
			}
			if (value is int)
			{
				return (int)value;
			}
			if (value is double doubleValue)
			{
				return (int)doubleValue;
			}
			if (int.TryParse(value.ToString(), out var result))
			{
				return result;
			}
		}
		return null;
	}

	private static long? GetLongFromDict(Dictionary<string, object> dict, string key)
	{
		if (dict.TryGetValue(key, out object value))
		{
			if (value is long)
			{
				return (long)value;
			}
			if (value is int intValue)
			{
				return intValue;
			}
			if (value is double doubleValue)
			{
				return (long)doubleValue;
			}
			if (long.TryParse(value.ToString(), out var result))
			{
				return result;
			}
		}
		return null;
	}

	private static string? GetStringFromDict(Dictionary<string, object> dict, string key)
	{
		if (dict.TryGetValue(key, out object value))
		{
			return value?.ToString();
		}
		return null;
	}

	private static float? GetFloatFromDict(Dictionary<string, object> dict, string key)
	{
		if (dict.TryGetValue(key, out object value))
		{
			if (value is float)
			{
				return (float)value;
			}
			if (value is double doubleValue)
			{
				return (float)doubleValue;
			}
			if (value is int intValue)
			{
				return intValue;
			}
			if (value is long longValue)
			{
				return longValue;
			}
			if (float.TryParse(value.ToString(), out var result))
			{
				return result;
			}
		}
		return null;
	}
}



