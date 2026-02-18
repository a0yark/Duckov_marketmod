using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using DuckMarket.Network;
using Duckov.Economy;
using ItemStatsSystem;
using Steamworks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket;

public static class FleaMarketManager
{
	private static bool _initialized;

	public static List<Listing> CachedListings { get; private set; } = new List<Listing>();

	public static string? PlayerSteamId { get; private set; }

	public static void Initialize()
	{
		try
		{
			Logger.Info("Initializing Flea Market Manager...");
			PlayerSteamId = GetPlayerSteamId();
			if (string.IsNullOrEmpty(PlayerSteamId))
			{
				Logger.Error("Failed to get player Steam ID");
				return;
			}

			Logger.Info("Player Steam ID: " + PlayerSteamId);
			FleaMarketUIManager.Initialize();
			_initialized = true;
			Logger.Info("Flea Market Manager initialized successfully");
		}
		catch (Exception ex)
		{
			Logger.Error($"Failed to initialize Flea Market Manager: {ex}");
		}
	}

	public static void Cleanup()
	{
		FleaMarketUIManager.Cleanup();
		_initialized = false;
		CachedListings.Clear();
		PlayerSteamId = null;
		Logger.Info("Flea Market Manager cleaned up");
	}

	private static string? GetPlayerSteamId()
	{
		try
		{
			if (!SteamManager.Initialized)
			{
				Logger.Error("Steam not initialized");
				return null;
			}

			return SteamUser.GetSteamID().ToString();
		}
		catch (Exception ex)
		{
			Logger.Error($"Failed to get Steam ID: {ex}");
			return null;
		}
	}

	public static async UniTask<bool> AuthenticateAsync(string username, string password)
	{
		try
		{
			if (!_initialized || string.IsNullOrEmpty(PlayerSteamId))
			{
				Logger.Error("Flea Market Manager not properly initialized");
				return false;
			}

			Logger.Info("Authenticating player: " + username);
			bool isAuthenticated = await ApiClient.AuthenticateAsync(PlayerSteamId, username, password);
			if (isAuthenticated)
			{
				Logger.Info("Authentication successful");
			}
			else
			{
				Logger.Error("Authentication failed");
			}

			return isAuthenticated;
		}
		catch (Exception ex)
		{
			Logger.Error($"Authentication error: {ex}");
			return false;
		}
	}

	public static async UniTask<bool> RefreshListingsAsync()
	{
		try
		{
			if (!_initialized)
			{
				Logger.Error("Flea Market Manager not initialized");
				return false;
			}

			Logger.Info("Refreshing market listings...");
			var (listings, total) = await ApiClient.GetListingsAsync(null, null, "created_at");
			if (listings == null)
			{
				Logger.Error("Failed to load listings");
				return false;
			}

			CachedListings = listings;
			Logger.Info($"Loaded {listings.Count} listings (total: {total})");
			return true;
		}
		catch (Exception ex)
		{
			Logger.Error($"Error refreshing listings: {ex}");
			return false;
		}
	}

	public static async UniTask<bool> PurchaseItemAsync(int listingId, int quantity)
	{
		try
		{
			if (!_initialized)
			{
				Logger.Error("Flea Market Manager not initialized");
				return false;
			}

			Listing? listing = CachedListings.Find(l => l.id == listingId);
			if (listing == null)
			{
				Logger.Error($"Listing not found: {listingId}");
				return false;
			}

			long totalCost = listing.price * quantity;
			long currentMoney = EconomyManager.Money;
			if (currentMoney < totalCost)
			{
				Logger.Error($"Insufficient funds. Required: {totalCost}, Available: {currentMoney}");
				return false;
			}

			Logger.Info($"Purchasing item {listing.item_name} x{quantity} for {totalCost}");
			if (EconomyManager.Money < totalCost)
			{
				Logger.Error("Insufficient funds");
				return false;
			}

			EconomyManager.Add(-totalCost);
			var (success, itemTypeId, _, purchasedQuantity, durability, durabilityLoss, errorMessage) = await ApiClient.PurchaseItemAsync(listingId, quantity);
			if (!success)
			{
				EconomyManager.Add(totalCost);
				Logger.Error("Purchase failed: " + (errorMessage ?? "Unknown error") + ", money refunded");
				return false;
			}

			await SendItemToPlayerAsync(itemTypeId, purchasedQuantity, durability, durabilityLoss);
			Logger.Info("Purchase successful");
			return true;
		}
		catch (Exception ex)
		{
			Logger.Error($"Purchase error: {ex}");
			return false;
		}
	}

	private static async UniTask SendItemToPlayerAsync(int typeId, int quantity, float? durability = null, float? durabilityLoss = null)
	{
		try
		{
			Logger.Info($"Sending item {typeId} x{quantity} to player (durability: {durability}, durability_loss: {durabilityLoss})...");

			int remainingQuantity = quantity;
			int createdStacks = 0;
			while (remainingQuantity > 0)
			{
				Item item = await ItemAssetsCollection.InstantiateAsync(typeId);
				if ((UnityEngine.Object)item == null)
				{
					Logger.Error($"Failed to create item: {typeId}");
					break;
				}

				item.Initialize();
				int stackCount = Math.Min(remainingQuantity, item.MaxStackCount);
				item.StackCount = stackCount;
				Logger.Verbose($"Created item x{stackCount} (MaxStackCount: {item.MaxStackCount})");

				if (item.UseDurability)
				{
					if (durability.HasValue)
					{
						item.Durability = durability.Value;
						Logger.Verbose($"Set item durability to {durability.Value}");
					}

					if (durabilityLoss.HasValue)
					{
						item.DurabilityLoss = durabilityLoss.Value;
						Logger.Verbose($"Set item durability loss to {durabilityLoss.Value}");
					}
				}

				PlayerStorage.Push(item, true);
				remainingQuantity -= stackCount;
				createdStacks++;
			}

			Logger.Info($"Item sent to player mail system: x{quantity} ({createdStacks} stacks)");
		}
		catch (Exception ex)
		{
			Logger.Error($"Error sending item to player: {ex}");
		}
	}
}


