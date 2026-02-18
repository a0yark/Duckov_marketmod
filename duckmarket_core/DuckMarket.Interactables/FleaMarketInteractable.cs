using System;
using System.Collections;
using System.Reflection;
using DuckMarket.Core;
using Duckov.UI;
using FleaMarket.UI;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Interactables;

public class FleaMarketInteractable : InteractableBase
{
	private new void Awake()
	{
		try
		{
			FieldInfo field = typeof(InteractableBase).GetField("interactTime", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field != null)
			{
				field.SetValue(this, 0f);
			}
			base.interactableGroup = true;
			LocalizationManager.OnLanguageChanged += OnLanguageChanged;
			Logger.Info("[FleaMarketInteractable] Initialized successfully");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[FleaMarketInteractable] Error in Awake: {0}", arg));
		}
	}

	private new void Start()
	{
		try
		{
			StartCoroutine(DelayedUpdateInteractName());
			Logger.Info(string.Format("[FleaMarketInteractable] ✅ Start完成，当前语言: {0}", LocalizationManager.GetCurrentLanguage()));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[FleaMarketInteractable] Error in Start: {0}", arg));
		}
	}

	private new void OnDestroy()
	{
		LocalizationManager.OnLanguageChanged -= OnLanguageChanged;
	}

	private IEnumerator DelayedUpdateInteractName()
	{
		yield return null;
		yield return null;
		UpdateInteractName();
	}

	private void UpdateInteractName()
	{
		try
		{
			string openDuckMarketInteractionKey = LocalizationStrings.GetOpenDuckMarketInteractionKey();
			string localizedInteractName = LocalizationStrings.GetOpenDuckMarketInteractionName();
			Logger.Info(string.Format("[FleaMarketInteractable] 🌐 当前语言: {0}", LocalizationManager.GetCurrentLanguage()));
			Logger.Info("[FleaMarketInteractable] 🔍 预期翻译: " + localizedInteractName);
			try
			{
				Type type = Type.GetType("SodaCraft.Localizations.LocalizationManager, SodaLocalization");
				if (type != null)
				{
					MethodInfo method = type.GetMethod("SetOverrideText", BindingFlags.Static | BindingFlags.Public);
					if (method != null)
					{
						method.Invoke(null, new object[2]
						{
							openDuckMarketInteractionKey,
							localizedInteractName
						});
						Logger.Info("[FleaMarketInteractable] ✅ 手动注入 localization override: " + openDuckMarketInteractionKey + " = " + localizedInteractName);
					}
				}
			}
			catch (Exception ex)
			{
				Logger.Warning("[FleaMarketInteractable] ⚠️ 手动注入失败（可能已经注入）: " + ex.Message);
			}
			InteractName = openDuckMarketInteractionKey;
			Logger.Info("[FleaMarketInteractable] ✅ 已设置 InteractName key = " + openDuckMarketInteractionKey);
			Logger.Info("[FleaMarketInteractable] 🔍 实际显示: " + InteractName);
		}
		catch (Exception ex2)
		{
			Logger.Error(string.Format("[FleaMarketInteractable] ❌ 更新交互名称失败: {0}", ex2));
			Logger.Error("Stack trace: " + ex2.StackTrace);
		}
	}

	private void OnLanguageChanged(LocalizationManager.Language newLanguage)
	{
		try
		{
			Logger.Info(string.Format("[FleaMarketInteractable] 🌍 语言切换事件触发: {0}, 开始更新交互名称...", newLanguage));
			UpdateInteractName();
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[FleaMarketInteractable] ❌ 处理语言切换失败: {0}", arg));
		}
	}

	protected override void OnInteractFinished()
	{
		try
		{
			Logger.Info("[FleaMarketInteractable] Opening Duck Market (New UI) from Black Market Facility");
			DuckMarketView_NoteClone instance = DuckMarketView_NoteClone.Instance;
			if (instance != null)
			{
				if (!instance.open)
				{
					instance.Open((ManagedUIElement)null);
					Logger.Verbose("[FleaMarketInteractable] ✅ Duck Market (New UI) opened");
				}
				else
				{
					Logger.Info("[FleaMarketInteractable] Duck Market (New UI) already open");
				}
			}
			else
			{
				Logger.Error("[FleaMarketInteractable] ❌ DuckMarketView_NoteClone.Instance is null");
				Logger.Info("[FleaMarketInteractable] Fallback to old Flea Market UI");
				FleaMarketUIManager.OpenFleaMarket();
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[FleaMarketInteractable] Failed to open Duck Market: {0}", arg));
			try
			{
				Logger.Info("[FleaMarketInteractable] Error fallback to old Flea Market UI");
				FleaMarketUIManager.OpenFleaMarket();
			}
			catch (Exception arg2)
			{
				Logger.Error(string.Format("[FleaMarketInteractable] Fallback also failed: {0}", arg2));
			}
		}
	}
}


