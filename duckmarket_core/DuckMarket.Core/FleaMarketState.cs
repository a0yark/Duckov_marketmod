using System;
using DuckMarket.Network;
using Saves;

namespace DuckMarket.Core;

public static class FleaMarketState
{
	private static GameState _currentState;

	public static GameState CurrentState
	{
		get
		{
			return _currentState;
		}
		private set
		{
			if (_currentState != value)
			{
				GameState currentState = _currentState;
				_currentState = value;
				Logger.Info(string.Format("[State] {0} -> {1}", currentState, value));
				FleaMarketState.OnStateChanged?.Invoke(currentState, value);
			}
		}
	}

	public static int CurrentSaveSlot => SavesSystem.CurrentSlot;

	public static bool IsAuthenticated => !string.IsNullOrEmpty(ApiClient.AuthToken);

	public static bool IsWebSocketConnected => WebSocketClient.IsConnected;

	public static event Action<GameState, GameState>? OnStateChanged;

	public static void SetState(GameState newState)
	{
		CurrentState = newState;
	}

	public static void Reset()
	{
		_currentState = GameState.Menu;
		Logger.Info("[State] Reset to Menu");
	}
}
