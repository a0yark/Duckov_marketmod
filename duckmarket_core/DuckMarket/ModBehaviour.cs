using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Cysharp.Threading.Tasks;
using DuckMarket.Core;
using DuckMarket.Interactables;
using DuckMarket.Network;
using DuckMarket.Patches;
using DuckMarket.Services;
using Duckov.Modding;
using FleaMarket.UI;
using HarmonyLib;
using ItemStatsSystem;
using Saves;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.SceneManagement;

namespace DuckMarket;

public class ModBehaviour : Duckov.Modding.ModBehaviour
{
	private const string HarmonyId = "com.ducknewmarket.mod";

	private static Harmony? _harmonyInstance;

	public static ModBehaviour? Instance { get; private set; }

	static ModBehaviour()
	{
		try
		{
			Logger.Info("⚡ ========== ModBehaviour static constructor called ==========");
			Logger.Info("📍 Assembly: " + typeof(ModBehaviour).Assembly.FullName);
			Logger.Info("📍 Location: " + typeof(ModBehaviour).Assembly.Location);
		}
		catch (Exception arg)
		{
			Debug.LogError(string.Format("[DuckMarket] Error in static constructor: {0}", arg));
		}
	}

	private void Awake()
	{
		Instance = this;
		Logger.Info("🚀 ========== Duck Market Mod Awake() called ==========");
		Logger.Info("🆔 MOD Name: DuckMarket");
		Logger.Info(string.Format("📍 Instance ID: {0}", GetInstanceID()));
		Logger.Info("📍 GameObject: " + base.gameObject.name);
	}

	private void OnEnable()
	{
		try
		{
			Logger.Info("🔧 ========== Initializing Duck Market Mod ==========");
			Logger.Info("📝 Step 0: Initialize settings system...");
			DuckMarketSettings.Initialize();
			Logger.Info("✅ Step 0 complete");
			Logger.Info("📝 Step 1: Clean up old FleaMarketInteractable instances...");
			CleanupOldFleaMarketInteractables();
			Logger.Info("✅ Step 1 complete");
			Logger.Info("📝 Step 2: Inject localization overrides into game's LocalizationManager...");
			InjectLocalizationOverrides();
			Logger.Info("✅ Step 2 complete");
			Logger.Info("📝 Step 3: Apply Harmony patches...");
			ApplyHarmonyPatches();
			Logger.Info("✅ Step 3 complete");
			Logger.Info("📝 Step 4: Initialize core systems...");
			ApiClient.Initialize();
			SteamTicketAuth.Initialize();
			FleaMarketManager.Initialize();
			NotificationQueue.Initialize();
			SoundManager.Initialize();
			NotificationStyleCustomizer.Initialize();
			Logger.Info("✅ Step 4 complete");
			Logger.Info("📝 Step 5: Setup WebSocket message handlers...");
			SetupWebSocketHandlers();
			Logger.Info("✅ Step 5 complete");
			Logger.Info("📝 Step 6: Subscribe to game events...");
			SubscribeToGameEvents();
			Logger.Info("✅ Step 6 complete");
			Logger.Info("📝 Step 7: Auto-login on game startup...");
			AutoLoginManager.TryAutoLoginAsync().Forget();
			Logger.Info("✅ Step 7 complete");
			Logger.Info("📝 Step 8: Initialize test UI key listener...");
			TestUIKeyListener.Initialize();
			Logger.Info("✅ Step 8 complete");
			Logger.Info("📝 Step 9: Setup fallback UI initialization...");
			StartCoroutine(DelayedUIFallbackCheck());
			Logger.Info("✅ Step 9 complete");
			Logger.Info("🎉 ========== Duck Market Mod initialized successfully! ==========");
		}
		catch (Exception ex)
		{
			Logger.Error(string.Format("❌ Failed to initialize Duck Market Mod: {0}", ex));
			Logger.Error("Stack trace: " + ex.StackTrace);
		}
	}

	private void OnDisable()
	{
		try
		{
			Logger.Info("⚠️ Duck Market Mod is being disabled...");
			UnsubscribeFromGameEvents();
			WebSocketClient.DisconnectAsync().Forget();
			FleaMarketManager.Cleanup();
			ApiClient.Cleanup();
			SteamTicketAuth.Cleanup();
			FleaMarketState.Reset();
			SoundManager.Cleanup();
			UnpatchHarmony();
			Logger.Info("✅ Duck Market Mod disabled successfully!");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("❌ Error during OnDisable: {0}", arg));
		}
	}

	private void OnDestroy()
	{
		try
		{
			UnpatchHarmony();
			Instance = null;
			Logger.Info("🗑️ Duck Market Mod destroyed");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("❌ Error during OnDestroy: {0}", arg));
		}
	}

	private static void SetupWebSocketHandlers()
	{
		WebSocketClient.OnMessageReceived += HandleWebSocketMessage;
		WebSocketClient.OnConnectionStateChanged += HandleConnectionStateChanged;
		Logger.Info("WebSocket handlers setup complete");
	}

	private static void HandleWebSocketMessage(WebSocketMessage message)
	{
		try
		{
			Logger.Info("[WebSocket] Received message type: " + message.type);
			string type = message.type;
			if (type != null)
			{
				switch (type.Length)
				{
				case 9:
					switch (type[0])
					{
					case 'c':
						if (!(type == "connected"))
						{
							break;
						}
						Logger.Info("[WebSocket] " + message.message);
						return;
					case 'i':
						if (!(type == "item_sold"))
						{
							break;
						}
						HandleItemSoldNotification(message);
						return;
					}
					break;
				case 24:
					switch (type[15])
					{
					case 'f':
						if (!(type == "purchase_order_fulfilled"))
						{
							break;
						}
						HandlePurchaseOrderFulfilledNotification(message);
						return;
					case 'c':
						if (!(type == "purchase_order_cancelled"))
						{
							break;
						}
						HandlePurchaseOrderCancelledNotification(message);
						return;
					}
					break;
				case 15:
					if (!(type == "listing_expired"))
					{
						break;
					}
					HandleListingExpiredNotification(message);
					return;
				case 23:
					if (!(type == "validate_ticket_request"))
					{
						break;
					}
					HandleValidateTicketRequest(message);
					return;
				case 4:
					if (!(type == "pong"))
					{
						break;
					}
					return;
				}
			}
			Logger.Warning("[WebSocket] Unknown message type: " + message.type);
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[WebSocket] Error handling message: {0}", arg));
		}
	}

	private static void HandleItemSoldNotification(WebSocketMessage message)
	{
		try
		{
			NotificationService.HandleItemSoldNotification(message);
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[WebSocket] Error handling item sold notification: {0}", arg));
		}
	}

	private static void HandleListingExpiredNotification(WebSocketMessage message)
	{
		try
		{
			NotificationService.HandleListingExpiredNotification(message);
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[WebSocket] Error handling listing expired notification: {0}", arg));
		}
	}

	private static void HandlePurchaseOrderFulfilledNotification(WebSocketMessage message)
	{
		try
		{
			NotificationService.HandlePurchaseOrderFulfilledNotification(message);
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[WebSocket] Error handling purchase order fulfilled notification: {0}", arg));
		}
	}

	private static void HandleValidateTicketRequest(WebSocketMessage message)
	{
		try
		{
			Logger.Info("[P2P] Received ticket validation request");
			string request_id = message.request_id;
			string steam_id = message.steam_id;
			string ticket = message.ticket;
			if (string.IsNullOrEmpty(request_id) || string.IsNullOrEmpty(steam_id) || string.IsNullOrEmpty(ticket))
			{
				Logger.Error("[P2P] Invalid validation request: missing required fields");
			}
			else
			{
				ValidateTicketForPeerAsync(request_id, steam_id, ticket).Forget();
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[P2P] Error handling validation request: {0}", arg));
		}
	}

	private static async UniTaskVoid ValidateTicketForPeerAsync(string requestId, string steamId, string ticket)
	{

		try
		{
			Logger.Info("[P2P] Validating ticket for steam_id=" + steamId + ", request_id=" + requestId);
			byte[] array = new byte[ticket.Length / 2];
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = Convert.ToByte(ticket.Substring(i * 2, 2), 16);
			}
			bool isValid = false;
			string errorCode;
			try
			{
				(isValid, errorCode) = await SteamTicketAuth.ValidateTicketForPeerAsync(array, steamId);
				Logger.Info(string.Format("[P2P] Validation result: isValid={0}, errorCode={1}", isValid, errorCode));
			}
			catch (Exception ex)
			{
				Logger.Error("[P2P] Validation error: " + ex.Message);
				errorCode = "VALIDATION_ERROR";
			}
			await WebSocketClient.SendMessageAsync(new
			{
				type = "validate_ticket_response",
				request_id = requestId,
				success = isValid,
				steam_id = steamId,
				error_code = errorCode
			});
			Logger.Info(string.Format("[P2P] Sent validation response: success={0}", isValid));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[P2P] Error in ValidateTicketForPeerAsync: {0}", arg));
		}
	}

	private static void HandleConnectionStateChanged(bool isConnected)
	{
		if (isConnected)
		{
			Logger.Info("[WebSocket] Connection established");
		}
		else
		{
			Logger.Warning("[WebSocket] Connection lost");
		}
	}

	private static void CleanupOldFleaMarketInteractables()
	{
		try
		{
			FleaMarketInteractable[] array = UnityEngine.Object.FindObjectsOfType<FleaMarketInteractable>();
			if (array.Length != 0)
			{
				Logger.Info(string.Format("Found {0} old FleaMarketInteractable instances, cleaning up...", array.Length));
				FleaMarketInteractable[] array2 = array;
				foreach (FleaMarketInteractable fleaMarketInteractable in array2)
				{
					Logger.Info("Destroying old FleaMarketInteractable at " + fleaMarketInteractable.transform.parent?.name);
					UnityEngine.Object.Destroy(fleaMarketInteractable.gameObject);
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("Error cleaning up old FleaMarketInteractable instances: {0}", arg));
		}
	}

	private static void InjectLocalizationOverrides()
	{
		try
		{
			Logger.Info("[LocalizationOverride] 🌐 Syncing game language before injecting overrides...");
			SyncGameLanguageFromGameLocalizationManager();
			Type type = Type.GetType("SodaCraft.Localizations.LocalizationManager, SodaLocalization");
			if (type == null)
			{
				Logger.Error("[LocalizationOverride] ❌ Could not find game's LocalizationManager type");
				return;
			}
			MethodInfo setOverrideTextMethod = type.GetMethod("SetOverrideText", BindingFlags.Static | BindingFlags.Public);
			if (setOverrideTextMethod == null)
			{
				Logger.Error("[LocalizationOverride] ❌ Could not find SetOverrideText method");
				return;
			}
			UpdateLocalizationOverride(setOverrideTextMethod);
			try
			{
				FieldInfo field = type.GetField("OnSetLanguage", BindingFlags.Static | BindingFlags.NonPublic);
				if (field != null)
				{
					Action<SystemLanguage> b = delegate(SystemLanguage newLang)
					{
						Logger.Info(string.Format("[LocalizationOverride] 🌐 Game language changed to: {0}, syncing and updating overrides...", newLang));
						SyncGameLanguageFromGameLocalizationManager();
						UpdateLocalizationOverride(setOverrideTextMethod);
					};
					Delegate value = Delegate.Combine(field.GetValue(null) as Delegate, b);
					field.SetValue(null, value);
					Logger.Info("[LocalizationOverride] ✅ Subscribed to language change events");
				}
				else
				{
					Logger.Warning("[LocalizationOverride] ⚠️ Could not find OnSetLanguage event, translation won't update on language change");
				}
			}
			catch (Exception arg)
			{
				Logger.Error(string.Format("[LocalizationOverride] ❌ Error subscribing to language change events: {0}", arg));
			}
			Logger.Info("[LocalizationOverride] ✅ Localization override system initialized");
		}
		catch (Exception ex)
		{
			Logger.Error(string.Format("[LocalizationOverride] ❌ Error injecting localization overrides: {0}", ex));
			Logger.Error("Stack trace: " + ex.StackTrace);
		}
	}

	private static void SyncGameLanguageFromGameLocalizationManager()
	{
		try
		{
			Type type = Type.GetType("SodaCraft.Localizations.LocalizationManager, SodaLocalization");
			if (type == null)
			{
				Logger.Error("[LocalizationOverride] ❌ Could not find game's LocalizationManager type for language sync");
				return;
			}
			PropertyInfo property = type.GetProperty("CurrentLanguage", BindingFlags.Static | BindingFlags.Public);
			if (property == null)
			{
				Logger.Error("[LocalizationOverride] ❌ Could not find CurrentLanguage property");
				return;
			}
			SystemLanguage systemLanguage = (SystemLanguage)property.GetValue(null);
			Logger.Info(string.Format("[LocalizationOverride] 🌐 Detected game language: {0}", systemLanguage));
			LocalizationManager.Language language = ConvertSystemLanguageToModLanguage(systemLanguage);
			LocalizationManager.SetLanguage(language);
			Logger.Info(string.Format("[LocalizationOverride] ✅ Synced mod language to: {0}", language));
		}
		catch (Exception ex)
		{
			Logger.Error(string.Format("[LocalizationOverride] ❌ Error syncing game language: {0}", ex));
			Logger.Error("Stack trace: " + ex.StackTrace);
		}
	}

	private static LocalizationManager.Language ConvertSystemLanguageToModLanguage(SystemLanguage systemLanguage)
	{
		switch (systemLanguage)
		{
		case SystemLanguage.ChineseSimplified:
			return LocalizationManager.Language.ChineseSimplified;
		case SystemLanguage.ChineseTraditional:
			return LocalizationManager.Language.ChineseTraditional;
		case SystemLanguage.English:
			return LocalizationManager.Language.English;
		case SystemLanguage.Japanese:
			return LocalizationManager.Language.Japanese;
		case SystemLanguage.Korean:
			return LocalizationManager.Language.Korean;
		default:
			Logger.Warning(string.Format("[LocalizationOverride] ⚠️ Unsupported system language {0}, defaulting to English", systemLanguage));
			return LocalizationManager.Language.English;
		}
	}

	private static void UpdateLocalizationOverride(MethodInfo setOverrideTextMethod)
	{
		try
		{
			string openDuckMarketInteractionKey = LocalizationStrings.GetOpenDuckMarketInteractionKey();
			string openDuckMarketInteractionName = LocalizationStrings.GetOpenDuckMarketInteractionName();
			setOverrideTextMethod.Invoke(null, new object[2]
			{
				openDuckMarketInteractionKey,
				openDuckMarketInteractionName
			});
			Logger.Info("[LocalizationOverride] ✅ Updated override: " + openDuckMarketInteractionKey + " = " + openDuckMarketInteractionName);
			foreach (KeyValuePair<string, string> item in new Dictionary<string, string>
			{
				{
					"options.tab.duckmarket",
					LocalizationManager.GetText("options.tab.duckmarket", "Duck Market")
				},
				{
					"Options_DuckMarket_SteamId",
					LocalizationManager.GetText("Options_DuckMarket_SteamId", "Steam ID")
				},
				{
					"Options_DuckMarket_EnableNotifications",
					LocalizationManager.GetText("Options_DuckMarket_EnableNotifications", "Enable Sale Notifications")
				},
				{
					"Options_DuckMarket_NotificationSound",
					LocalizationManager.GetText("Options_DuckMarket_NotificationSound", "Notification Sound")
				},
				{
					"Options_DuckMarket_NotificationDuration",
					LocalizationManager.GetText("Options_DuckMarket_NotificationDuration", "Notification Duration")
				},
				{
					"Options_DuckMarket_ShowRecommendedPrice",
					LocalizationManager.GetText("Options_DuckMarket_ShowRecommendedPrice", "Show Recommended Price")
				},
				{
					"Options_DuckMarket_EnableDebugLog",
					LocalizationManager.GetText("Options_DuckMarket_EnableDebugLog", "Enable Debug Log")
				}
			})
			{
				setOverrideTextMethod.Invoke(null, new object[2] { item.Key, item.Value });
				Logger.Info("[LocalizationOverride] ✅ Updated override: " + item.Key + " = " + item.Value);
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[LocalizationOverride] ❌ Error updating localization override: {0}", arg));
		}
	}

	private static void ApplyHarmonyPatches()
	{
		try
		{
			if (_harmonyInstance != null)
			{
				Logger.Info("⚠️ Harmony instance already exists, skipping patch application");
				return;
			}
			Logger.Info("🔧 Starting Harmony patch application...");
			_harmonyInstance = new Harmony(HarmonyId);
			Assembly assembly = typeof(GameplayUIManagerPatch).Assembly;
			Logger.Info("📦 Applying Harmony patches from assembly: " + assembly.FullName);
			IEnumerable<Type> enumerable = from t in assembly.GetTypes()
				where t.Namespace == "DuckMarket.Patches"
				select t;
			Logger.Info(string.Format("🔍 Found {0} patch classes:", enumerable.Count()));
			foreach (Type item in enumerable)
			{
				Logger.Info("   - " + item.Name);
			}
			_harmonyInstance.PatchAll(assembly);
			Logger.Info("✅ Harmony patches applied successfully");
			IEnumerable<MethodBase> patchedMethods = _harmonyInstance.GetPatchedMethods();
			Logger.Info(string.Format("📊 Total patched methods: {0}", patchedMethods.Count()));
			foreach (MethodBase item2 in patchedMethods)
			{
				Logger.Info("   ✓ Patched: " + item2.DeclaringType?.FullName + "." + item2.Name);
			}
		}
		catch (Exception ex)
		{
			Logger.Error(string.Format("❌ Failed to apply Harmony patches: {0}", ex));
			Logger.Error("Stack trace: " + ex.StackTrace);
		}
	}

	private static void UnpatchHarmony()
	{
		try
		{
			if (_harmonyInstance != null)
			{
				_harmonyInstance.UnpatchAll(HarmonyId);
				_harmonyInstance = null;
				Logger.Info("Harmony patches removed successfully");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("Failed to unpatch Harmony: {0}", arg));
		}
	}

	private static void SubscribeToGameEvents()
	{
		try
		{
			SceneManager.sceneLoaded += OnSceneLoaded;
			SceneManager.activeSceneChanged += OnActiveSceneChanged;
			LevelManager.OnLevelInitialized += OnLevelInitialized;
			SavesSystem.OnSetFile += OnSaveSlotChanged;
			Logger.Info("Subscribed to game events for state management");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("Failed to subscribe to game events: {0}", arg));
		}
	}

	private static void UnsubscribeFromGameEvents()
	{
		try
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
			SceneManager.activeSceneChanged -= OnActiveSceneChanged;
			LevelManager.OnLevelInitialized -= OnLevelInitialized;
			SavesSystem.OnSetFile -= OnSaveSlotChanged;
			Logger.Info("Unsubscribed from game events");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("Failed to unsubscribe from game events: {0}", arg));
		}
	}

	private static void OnActiveSceneChanged(Scene oldScene, Scene newScene)
	{
		try
		{
			Logger.Info("[Scene] Active scene changing: " + oldScene.name + " -> " + newScene.name);
			if (FleaMarketState.CurrentState == GameState.InBase)
			{
				Logger.Info("[State] Leaving base, setting state to Menu to prevent notification processing during scene transition");
				FleaMarketState.SetState(GameState.Menu);
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[Scene] Error in OnActiveSceneChanged: {0}", arg));
		}
	}

	private static async void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{

		try
		{
			Logger.Info(string.Format("[Scene] Scene loaded: {0} (mode: {1})", scene.name, mode));
			if (scene.name.Contains("Menu") || scene.name.Contains("menu"))
			{
				Logger.Info("[State] Returning to main menu, disconnecting WebSocket...");
				FleaMarketState.SetState(GameState.Menu);
				if (WebSocketClient.IsConnected)
				{
					await WebSocketClient.DisconnectAsync();
					Logger.Info("[WebSocket] Disconnected successfully");
				}
			}
			else if (scene.name.Contains("Base"))
			{
				Logger.Info("[Scene] Base scene detected: " + scene.name + ", checking level state...");
				await UniTask.DelayFrame(5);
				if (LevelManager.Instance != null && LevelManager.Instance.IsBaseLevel)
				{
					Logger.Info("[State] Manual check: Player is in base, updating state");
					FleaMarketState.SetState(GameState.InBase);
					Logger.Info("[State] WebSocket connection will be handled by OnLevelInitialized");
				}
				else
				{
					Logger.Info("[State] Manual check: Player not in base");
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[Scene] Error in OnSceneLoaded: {0}", arg));
		}
	}

	private static async void OnLevelInitialized()
	{

		try
		{
			if (LevelManager.Instance != null && LevelManager.Instance.IsBaseLevel)
			{
				Logger.Info("[State] Player entered base");
				FleaMarketState.SetState(GameState.InBase);
				if (!WebSocketClient.IsConnected)
				{
					Logger.Info("[WebSocket] Not connected, attempting to connect...");
					await ConnectWebSocketIfAuthenticated();
				}
				else
				{
					Logger.Info("[WebSocket] Already connected");
				}
				await UniTask.WaitForSeconds(2f);
				await NotificationQueue.ProcessAllAsync();
			}
			else
			{
				Logger.Info("[State] Player entered raid");
				FleaMarketState.SetState(GameState.InRaid);
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[State] Error in OnLevelInitialized: {0}", arg));
		}
	}

	private static async void OnSaveSlotChanged()
	{

		try
		{
			Logger.Info(string.Format("[WebSocket] Save slot changed to {0}", SavesSystem.CurrentSlot));
			await CheckPendingReturnsAsync();
			if (WebSocketClient.IsConnected)
			{
				Logger.Info("[WebSocket] Reconnecting WebSocket for new save slot...");
				await WebSocketClient.DisconnectAsync();
				if (LevelManager.Instance != null && LevelManager.Instance.IsBaseLevel)
				{
					await ConnectWebSocketIfAuthenticated();
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[WebSocket] Error in OnSaveSlotChanged: {0}", arg));
		}
	}

	private static async UniTask CheckPendingReturnsAsync()
	{

		try
		{
			if (string.IsNullOrEmpty(ApiClient.AuthToken))
			{
				return;
			}
			int currentSlot = SavesSystem.CurrentSlot;
			Logger.Info(string.Format("[PendingReturns] Checking for pending returns in save slot {0}...", currentSlot));
			List<PendingReturnItem> items = await ApiClient.GetPendingReturnsAsync(currentSlot);
			if (items == null || items.Count == 0)
			{
				Logger.Info("[PendingReturns] No pending returns found");
				return;
			}
			Logger.Info(string.Format("[PendingReturns] Found {0} items to return", items.Count));
			foreach (PendingReturnItem item in items)
			{
				await ReturnItemToLockerAsync(item);
			}
			NotificationStyleCustomizer.ShowNotification(string.Format("已返还 {0} 件从网页下架的物品到自提柜", items.Count), NotificationStyleCustomizer.NotificationType.Info);
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[PendingReturns] Error checking pending returns: {0}", arg));
		}
	}

	private static async UniTask ReturnItemToLockerAsync(PendingReturnItem itemInfo)
	{
		try
		{
			Logger.Info(string.Format("[PendingReturns] Returning item: {0} (TypeID: {1}) x{2}", itemInfo.item_name, itemInfo.item_type_id, itemInfo.quantity));
			int remainingQuantity = itemInfo.quantity;
			int createdItemsCount = 0;
			while (remainingQuantity > 0)
			{
				Item item = await ItemAssetsCollection.InstantiateAsync(itemInfo.item_type_id);
				if (item == null)
				{
					Logger.Error(string.Format("[PendingReturns] Failed to create item: TypeID {0}", itemInfo.item_type_id));
					break;
				}
				item.Initialize();
				int stackCountToCreate = (item.StackCount = Math.Min(remainingQuantity, item.MaxStackCount));
				Logger.Verbose(string.Format("[PendingReturns] Created item: {0} x{1} (MaxStackCount: {2})", itemInfo.item_name, stackCountToCreate, item.MaxStackCount));
				if (item.UseDurability)
				{
					if (itemInfo.durability.HasValue)
					{
						item.Durability = itemInfo.durability.Value;
						Logger.Info(string.Format("[PendingReturns] Set durability to {0}", itemInfo.durability.Value));
					}
					if (itemInfo.max_durability.HasValue)
					{
						item.MaxDurability = itemInfo.max_durability.Value;
						Logger.Info(string.Format("[PendingReturns] Set max durability to {0}", itemInfo.max_durability.Value));
					}
					if (itemInfo.durability_loss.HasValue)
					{
						item.DurabilityLoss = itemInfo.durability_loss.Value;
						Logger.Info(string.Format("[PendingReturns] Set durability loss to {0}", itemInfo.durability_loss.Value));
					}
				}
				PlayerStoragePatch.BeginModPush();
				PlayerStorage.Push(item, toBufferDirectly: true);
				PlayerStoragePatch.EndModPush();
				remainingQuantity -= stackCountToCreate;
				createdItemsCount++;
			}
			Logger.Info(string.Format("[PendingReturns] ✅ Item returned successfully: {0} x{1} ({2} stacks)", itemInfo.item_name, itemInfo.quantity, createdItemsCount));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[PendingReturns] Error returning item: {0}", arg));
		}
	}

	private static void HandlePurchaseOrderCancelledNotification(WebSocketMessage message)
	{
		try
		{
			Logger.Info("[DuckMarket] 🗑️ 收到求购订单取消通知: " + message.message);
			if (message.order_id.HasValue)
			{
				Logger.Info(string.Format("[DuckMarket] 📋 订单详情: OrderId={0}", message.order_id));
				if (DuckMarketView_NoteClone.Instance != null)
				{
					Logger.Info("[DuckMarket] 🔄 触发求购订单列表刷新");
				}
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[DuckMarket] ❌ 处理求购订单取消通知失败: {0}", arg));
		}
	}

	private static async UniTask ConnectWebSocketIfAuthenticated()
	{
		try
		{
			if (string.IsNullOrEmpty(ApiClient.AuthToken))
			{
				Logger.Info("[WebSocket] Not authenticated, skipping WebSocket connection");
				return;
			}
			int saveSlot = SavesSystem.CurrentSlot;
			Logger.Info(string.Format("[WebSocket] Connecting for save slot {0}...", saveSlot));
			if (await WebSocketClient.ConnectAsync(ApiClient.AuthToken, saveSlot))
			{
				Logger.Info(string.Format("[WebSocket] Connected successfully for save slot {0}", saveSlot));
			}
			else
			{
				Logger.Warning("[WebSocket] Connection failed");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[WebSocket] Connection error: {0}", arg));
		}
	}

	private IEnumerator DelayedUIFallbackCheck()
	{
		yield return new WaitForSeconds(2f);
		try
		{
			Logger.Info("[Fallback] Checking if GameVersionDisplay UI needs compensation...");
			GameVersionDisplayPatch.EnsureUIComponentsCreated();
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[Fallback] Error during UI compensation: {0}", arg));
		}
	}
}





