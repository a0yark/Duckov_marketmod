using System;
using Cysharp.Threading.Tasks;
using DuckMarket.UI.Options;
using Duckov.Options.UI;
using HarmonyLib;

namespace DuckMarket.Patches;

[HarmonyPatch(typeof(OptionsPanel))]
public static class PauseMenuPatch
{
	private static bool _optionsTabInitialized;

	[HarmonyPostfix]
	[HarmonyPatch("OnOpen")]
	private static void OnOpen_Postfix(OptionsPanel __instance)
	{
		try
		{
			if (!_optionsTabInitialized)
			{
				Logger.Info("[OptionsPanelPatch] OptionsPanel opened, initializing DuckMarket options tab...");
				InitializeOptionsTabAsync(__instance).Forget();
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[OptionsPanelPatch] Error in OnOpen_Postfix: {0}", arg));
		}
	}

	private static async UniTaskVoid InitializeOptionsTabAsync(OptionsPanel optionsPanel)
	{

		try
		{
			await UniTask.DelayFrame(1);
			await DuckMarketOptionsTab.InitializeAsync(optionsPanel);
			_optionsTabInitialized = true;
			Logger.Info("[OptionsPanelPatch] ✅ DuckMarket options tab initialized successfully");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[OptionsPanelPatch] Error initializing options tab: {0}", arg));
		}
	}
}



