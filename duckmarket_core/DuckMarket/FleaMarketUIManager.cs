using System;
using DuckMarket.UI;
using Duckov.UI;
using FleaMarket.UI;
using ItemStatsSystem;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket;

public static class FleaMarketUIManager
{
	private static bool _isInitialized;

	private static FleaMarketUIManager_Behaviour _behaviour;

	public static bool IsInSafeHouse { get; private set; }

	public static void Initialize()
	{
		if (_isInitialized)
		{
			return;
		}
		try
		{
			Logger.Info("Initializing Flea Market UI Manager...");
			GameObject val = new GameObject("FleaMarketUIManager");
			_behaviour = val.AddComponent<FleaMarketUIManager_Behaviour>();
			Object.DontDestroyOnLoad((Object)val);
			_isInitialized = true;
			Logger.Info("Flea Market UI Manager initialized successfully");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("Failed to initialize UI Manager: {0}", arg));
		}
	}

	public static void OpenFleaMarket()
	{
		try
		{
			DuckMarketView_NoteClone viewInstance = GameplayUIManager.GetViewInstance<DuckMarketView_NoteClone>();
			if (viewInstance != null)
			{
				viewInstance.Open((ManagedUIElement)null);
				Logger.Info("Duck Market UI opened");
				return;
			}
			Logger.Info("DuckMarketView instance not found, attempting to recreate...");
			if (_behaviour != null)
			{
				_behaviour.EnsureDuckMarketViewExists();
				viewInstance = GameplayUIManager.GetViewInstance<DuckMarketView_NoteClone>();
				if (viewInstance != null)
				{
					viewInstance.Open((ManagedUIElement)null);
					Logger.Info("Duck Market UI opened after recreation");
				}
				else
				{
					Logger.Error("Failed to recreate DuckMarketView");
				}
			}
			else
			{
				Logger.Error("FleaMarketUIManager_Behaviour not found");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("Failed to open Duck Market UI: {0}", arg));
		}
	}

	public static void OpenFleaMarketForListing(Item item)
	{
		try
		{
			if (item == null)
			{
				Logger.Error("Cannot open Flea Market for listing: item is null");
				return;
			}
			ListingCreationView viewInstance = GameplayUIManager.GetViewInstance<ListingCreationView>();
			if (viewInstance != null)
			{
				viewInstance.ShowForItem(item);
				Logger.Info("Listing creation view opened for item: " + item.DisplayName);
			}
			else
			{
				Logger.Error("ListingCreationView instance not found");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("Failed to open Flea Market UI for listing: {0}", arg));
		}
	}

	public static void CloseFleaMarket()
	{
		try
		{
			DuckMarketView_NoteClone viewInstance = GameplayUIManager.GetViewInstance<DuckMarketView_NoteClone>();
			if (viewInstance != null)
			{
				viewInstance.Close();
				Logger.Info("Duck Market UI closed");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("Failed to close Duck Market UI: {0}", arg));
		}
	}

	public static void SetInSafeHouse(bool inSafeHouse)
	{
		if (IsInSafeHouse == inSafeHouse)
		{
			return;
		}
		IsInSafeHouse = inSafeHouse;
		Logger.Info(string.Format("Safe house status changed: {0}", inSafeHouse));
		if (!inSafeHouse)
		{
			GameplayUIManager instance = GameplayUIManager.Instance;
			if (((instance != null) ? instance.ActiveView : null) is DuckMarketView_NoteClone)
			{
				CloseFleaMarket();
			}
		}
	}

	public static void Cleanup()
	{
		if (_behaviour != null)
		{
			Object.Destroy(_behaviour.gameObject);
			_behaviour = null;
		}
		_isInitialized = false;
	}
}


