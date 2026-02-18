using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Cysharp.Threading.Tasks;
using DuckMarket;
using DuckMarket.Core;
using DuckMarket.Models;
using DuckMarket.Network;
using DuckMarket.Patches;
using DuckMarket.Services;
using DuckMarket.UI;
using Duckov.BlackMarkets.UI;
using Duckov.Economy;
using Duckov.NoteIndexs;
using Duckov.UI;
using Duckov.UI.Animations;
using Duckov.UI.Inventories;
using Duckov.Utilities;
using ItemStatsSystem;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FleaMarket.UI;

public partial class DuckMarketView_NoteClone
{
	private const string DefaultLanguageTitleKey = "DuckMarket.Title.zh-CN";

	private static string MapSodaLanguageToTitleKey(string languageName)
	{
		return languageName switch
		{
			"ChineseSimplified" => "DuckMarket.Title.zh-CN",
			"ChineseTraditional" => "DuckMarket.Title.zh-TW",
			"English" => "DuckMarket.Title.en-US",
			"Japanese" => "DuckMarket.Title.ja-JP",
			"Korean" => "DuckMarket.Title.ko-KR",
			_ => DefaultLanguageTitleKey,
		};
	}

	private static string BuildLocalizedTextKey(string baseKey, string currentLanguageKey)
	{
		string languageSuffix = currentLanguageKey switch
		{
			"DuckMarket.Title.zh-CN" => ".zh-CN",
			"DuckMarket.Title.zh-TW" => ".zh-TW",
			"DuckMarket.Title.en-US" => ".en-US",
			"DuckMarket.Title.ja-JP" => ".ja-JP",
			"DuckMarket.Title.ko-KR" => ".ko-KR",
			_ => ".zh-CN",
		};
		return baseKey + languageSuffix;
	}

	private string GetCurrentLanguageKey()
	{
		try
		{
			Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "SodaLocalization");
			if (assembly == null)
			{
				return DefaultLanguageTitleKey;
			}
			Type type = assembly.GetType("SodaCraft.Localizations.LocalizationManager");
			if (type == null)
			{
				return DefaultLanguageTitleKey;
			}
			PropertyInfo property = type.GetProperty("CurrentLanguage", BindingFlags.Static | BindingFlags.Public);
			if (property == null)
			{
				return DefaultLanguageTitleKey;
			}
			object value = property.GetValue(null);
			if (value == null)
			{
				return DefaultLanguageTitleKey;
			}
			string languageName = value.ToString();
			DuckMarket.Logger.Verbose("[DuckMarket] 🌐 检测到系统语言: " + languageName);
			return MapSodaLanguageToTitleKey(languageName);
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 获取当前语言失败: {0}", arg));
		}
		return DefaultLanguageTitleKey;
	}

	private LocalizationManager.Language ConvertSystemLanguageToLocalizationLanguage(SystemLanguage systemLanguage)
	{
		return systemLanguage switch
		{
			SystemLanguage.Chinese => LocalizationManager.Language.ChineseSimplified, 
			SystemLanguage.ChineseSimplified => LocalizationManager.Language.ChineseSimplified, 
			SystemLanguage.ChineseTraditional => LocalizationManager.Language.ChineseTraditional, 
			SystemLanguage.Japanese => LocalizationManager.Language.Japanese, 
			SystemLanguage.Korean => LocalizationManager.Language.Korean, 
			_ => LocalizationManager.Language.English, 
		};
	}

	private string GetLocalizedText(string baseKey)
	{
		try
		{
			string currentLanguageKey = GetCurrentLanguageKey();
			string localizedTextKey = BuildLocalizedTextKey(baseKey, currentLanguageKey);
			DuckMarket.Logger.Verbose("[DuckMarket] 🔍 获取本地化文本: " + localizedTextKey);
			Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "SodaLocalization");
			if (assembly == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ SodaLocalization程序集未找到");
				return localizedTextKey;
			}
			Type type = assembly.GetType("SodaCraft.Localizations.LocalizationManager");
			if (type == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ LocalizationManager类型未找到");
				return localizedTextKey;
			}
			MethodInfo method = type.GetMethod("GetText", BindingFlags.Static | BindingFlags.Public, null, new Type[1] { typeof(string) }, null);
			if (method != null)
			{
				if (method.Invoke(null, new object[1] { localizedTextKey }) is string localizedText && !string.IsNullOrEmpty(localizedText) && localizedText != localizedTextKey)
				{
					DuckMarket.Logger.Verbose("[DuckMarket] ✅ 获取本地化文本成功: " + localizedTextKey + " = " + localizedText);
					return localizedText;
				}
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 获取本地化文本返回空或键本身: " + localizedTextKey);
			}
			else
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ GetText方法未找到");
			}
		}
		catch (Exception ex)
		{
			DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 获取本地化文本异常 (" + baseKey + "): " + ex.Message);
		}
		return baseKey;
	}

	private void SyncGameLanguageOnStartup()
	{
		try
		{
			Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "SodaLocalization");
			if (assembly == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 无法获取SodaLocalization程序集，使用默认语言");
				return;
			}
			Type type = assembly.GetType("SodaCraft.Localizations.LocalizationManager");
			if (type == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 无法获取LocalizationManager类型，使用默认语言");
				return;
			}
			PropertyInfo property = type.GetProperty("CurrentLanguage", BindingFlags.Static | BindingFlags.Public);
			if (property != null)
			{
				SystemLanguage systemLanguage = (SystemLanguage)property.GetValue(null);
				DuckMarket.Logger.Verbose(string.Format("[DuckMarket] 🌐 启动时检测到游戏语言: {0}", systemLanguage));
				LocalizationManager.Language language = ConvertSystemLanguageToLocalizationLanguage(systemLanguage);
				LocalizationManager.SetLanguage(language);
				DuckMarket.Logger.Verbose(string.Format("[DuckMarket] ✅ LocalizationManager语言已同步: {0}", language));
			}
			else
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 无法获取CurrentLanguage属性，使用默认语言");
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 同步游戏语言失败: {0}", arg));
		}
	}

	private void SubscribeToLanguageChanges()
	{
		try
		{
			Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "SodaLocalization");
			if (assembly == null)
			{
				return;
			}
			Type type = assembly.GetType("SodaCraft.Localizations.LocalizationManager");
			if (!(type == null))
			{
				MethodInfo method = type.GetMethod("add_OnSetLanguage", BindingFlags.Static | BindingFlags.Public);
				if (method != null)
				{
					Delegate obj = Delegate.CreateDelegate(typeof(Action<>).MakeGenericType(typeof(SystemLanguage)), this, typeof(DuckMarketView_NoteClone).GetMethod("OnLanguageChanged", BindingFlags.Instance | BindingFlags.NonPublic));
					method.Invoke(null, new object[1] { obj });
					DuckMarket.Logger.Verbose("[DuckMarket] ✅ 已订阅语言切换事件");
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 订阅语言切换事件失败: {0}", arg));
		}
	}

	private void OnLanguageChanged(SystemLanguage newLanguage)
	{
		DuckMarket.Logger.Verbose(string.Format("[DuckMarket] 🌐 游戏语言已切换: {0}", newLanguage));
		LocalizationManager.Language language = ConvertSystemLanguageToLocalizationLanguage(newLanguage);
		LocalizationManager.SetLanguage(language);
		DuckMarket.Logger.Verbose(string.Format("[DuckMarket] ✅ LocalizationManager语言已同步: {0}", language));
		string currentLanguageKey = GetCurrentLanguageKey();
		DuckMarket.Logger.Verbose("[DuckMarket] 🔄 更新标题本地化键: " + currentLanguageKey);
		try
		{
			List<Component> list = (from c in _clonedViewRoot?.GetComponentsInChildren<Component>(includeInactive: true)
				where c.GetType().Name == "TextLocalizor"
				select c).ToList();
			if (list != null)
			{
				foreach (Component item in list)
				{
					PropertyInfo property = item.GetType().GetProperty("Key");
					if (property != null && property.GetValue(item) is string localizationKey && localizationKey.StartsWith("DuckMarket.Title"))
					{
						property.SetValue(item, currentLanguageKey);
						DuckMarket.Logger.Verbose("[DuckMarket] ✅ 已更新TextLocalizor Key为: " + currentLanguageKey);
					}
				}
			}
			ViewTabs viewTabs = base.transform.parent?.parent?.GetComponent<ViewTabs>();
			if (viewTabs != null)
			{
				foreach (Component item2 in (from c in viewTabs.GetComponentsInChildren<Component>(includeInactive: true)
					where c.GetType().Name == "TextLocalizor"
					select c).ToList())
				{
					PropertyInfo property2 = item2.GetType().GetProperty("Key");
					if (property2 != null && property2.GetValue(item2) is string localizationKey && localizationKey.StartsWith("DuckMarket.Title"))
					{
						property2.SetValue(item2, currentLanguageKey);
						DuckMarket.Logger.Verbose("[DuckMarket] ✅ 已更新ViewTabs中的TextLocalizor Key为: " + currentLanguageKey);
					}
				}
			}
			UpdateDynamicUILanguage();
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新标题本地化键失败: {0}", arg));
		}
	}

	private void UpdateDynamicUILanguage()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🔄 开始更新动态UI语言...");
			UpdateFilterButtonsLanguage();
			UpdateSearchBarButtonsLanguage();
			UpdateSearchBarPlaceholders();
			UpdatePaginationLanguage();
			UpdateItemsLoadedTextLanguage();
			UpdatePurchasePlaceholderLanguage();
			UpdateListingEntryBuyButtonsLanguage();
			UpdateInspectorInventoryDisplayLanguage();
			UpdateShowOwnedOnlyButtonLanguage();
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 动态UI语言更新完成");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新动态UI语言失败: {0}", arg));
		}
	}

	private void UpdateFilterButtonsLanguage()
	{
		try
		{
			if (_marketButton != null)
			{
				FieldInfo field = typeof(InventoryFilterDisplayEntry).GetField("icon", BindingFlags.Instance | BindingFlags.NonPublic);
				InventoryFilterDisplayEntry component = _marketButton.GetComponent<InventoryFilterDisplayEntry>();
				if (component != null && field != null)
				{
					Image image = field.GetValue(component) as Image;
					if (image != null)
					{
						Transform transform = image.transform.Find("ButtonText");
						if (transform != null)
						{
							TextMeshProUGUI component2 = transform.GetComponent<TextMeshProUGUI>();
							if (component2 != null)
							{
								component2.text = LocalizationStrings.GetMarketFilterLabel();
								DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 更新市场按钮文本: " + component2.text);
							}
						}
					}
				}
			}
			if (!(_purchaseButton != null))
			{
				return;
			}
			FieldInfo field2 = typeof(InventoryFilterDisplayEntry).GetField("icon", BindingFlags.Instance | BindingFlags.NonPublic);
			InventoryFilterDisplayEntry component3 = _purchaseButton.GetComponent<InventoryFilterDisplayEntry>();
			if (!(component3 != null) || !(field2 != null))
			{
				return;
			}
			Image image2 = field2.GetValue(component3) as Image;
			if (!(image2 != null))
			{
				return;
			}
			Transform transform2 = image2.transform.Find("ButtonText");
			if (transform2 != null)
			{
				TextMeshProUGUI component4 = transform2.GetComponent<TextMeshProUGUI>();
				if (component4 != null)
				{
					component4.text = LocalizationStrings.GetPurchaseFilterLabel();
					DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 更新收购按钮文本: " + component4.text);
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新筛选按钮语言失败: {0}", arg));
		}
	}

	private void UpdateSearchBarButtonsLanguage()
	{
		try
		{
			if (_searchBar != null)
			{
				if (_searchBar._searchButton != null)
				{
					TextMeshProUGUI[] componentsInChildren = _searchBar._searchButton.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
					foreach (TextMeshProUGUI textMeshProUGUI in componentsInChildren)
					{
						textMeshProUGUI.text = LocalizationStrings.GetSearchButtonLabel();
						DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 更新搜索按钮文本: " + textMeshProUGUI.text);
					}
				}
				if (_searchBar._refreshButton != null)
				{
					TextMeshProUGUI[] componentsInChildren = _searchBar._refreshButton.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
					foreach (TextMeshProUGUI textMeshProUGUI2 in componentsInChildren)
					{
						textMeshProUGUI2.text = LocalizationStrings.GetRefreshButtonLabel();
						DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 更新刷新按钮文本: " + textMeshProUGUI2.text);
					}
				}
			}
			if (_myListingsButton != null)
			{
				TextMeshProUGUI[] componentsInChildren = _myListingsButton.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
				foreach (TextMeshProUGUI textMeshProUGUI3 in componentsInChildren)
				{
					textMeshProUGUI3.text = LocalizationStrings.GetMyListingsButtonLabel();
					DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 更新我的商品按钮文本: " + textMeshProUGUI3.text);
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新搜索栏按钮语言失败: {0}", arg));
		}
	}

	private void UpdateSearchBarPlaceholders()
	{
		try
		{
			if (_searchBar != null)
			{
				string searchItemNamePlaceholder = LocalizationStrings.GetSearchItemNamePlaceholder();
				_searchBar.UpdatePlaceholder(searchItemNamePlaceholder);
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 更新搜索框占位符: " + searchItemNamePlaceholder);
			}
			if (_inspectorSearchBar != null)
			{
				string advancedFilterPlaceholder = LocalizationStrings.GetAdvancedFilterPlaceholder();
				_inspectorSearchBar.UpdatePlaceholder(advancedFilterPlaceholder);
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 更新高级筛选框占位符: " + advancedFilterPlaceholder);
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新搜索框占位符语言失败: {0}", arg));
		}
	}

	private void UpdatePaginationLanguage()
	{
		try
		{
			if (_pageInfoText != null)
			{
				_pageInfoText.text = LocalizationStrings.GetPaginationText(_currentPage + 1, _totalItems);
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 更新分页文本: " + _pageInfoText.text);
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新分页语言失败: {0}", arg));
		}
	}

	private void UpdateItemsLoadedTextLanguage()
	{
		try
		{
			if (!(_inspectorInventoryDisplay != null))
			{
				return;
			}
			FieldInfo field = typeof(InventoryDisplay).GetField("displayNameText", BindingFlags.Instance | BindingFlags.NonPublic);
			if (!(field != null))
			{
				return;
			}
			TextMeshProUGUI textMeshProUGUI = field.GetValue(_inspectorInventoryDisplay) as TextMeshProUGUI;
			if (textMeshProUGUI != null)
			{
				string originalLabel = textMeshProUGUI.text;
				int result = 0;
				Match match = Regex.Match(originalLabel, "\\d+");
				if (match.Success)
				{
					int.TryParse(match.Value, out result);
				}
				textMeshProUGUI.text = LocalizationStrings.GetItemsLoadedText(result);
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 更新已加载物品文本: " + textMeshProUGUI.text);
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新已加载物品文本语言失败: {0}", arg));
		}
	}

	private void UpdatePurchasePlaceholderLanguage()
	{
		try
		{
			if (_purchasePlaceholder != null)
			{
				TextMeshProUGUI componentInChildren = _purchasePlaceholder.GetComponentInChildren<TextMeshProUGUI>();
				if (componentInChildren != null)
				{
					componentInChildren.text = LocalizationStrings.GetPurchasePlaceholder();
					DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 更新收购占位符文本: " + componentInChildren.text);
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新收购占位符语言失败: {0}", arg));
		}
	}

	private void SetupLocalizationOverrides()
	{
		try
		{
			Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault((Assembly a) => a.GetName().Name == "SodaLocalization");
			if (assembly == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 找不到SodaLocalization程序集");
				return;
			}
			Type type = assembly.GetType("SodaCraft.Localizations.LocalizationManager");
			if (type == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 找不到LocalizationManager类型");
				return;
			}
			MethodInfo method = type.GetMethod("SetOverrideText", BindingFlags.Static | BindingFlags.Public);
			if (method == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ SetOverrideText方法未找到");
				return;
			}
			(string, string)[] array = new(string, string)[19]
			{
				("market.title", "鸭鸭市场"),
				("DuckMarket.Title", "鸭鸭市场"),
				("DuckMarket.Title.zh-CN", "鸭鸭市场"),
				("DuckMarket.Title.zh-TW", "鴨鴨市場"),
				("DuckMarket.Title.en-US", "Duck Market"),
				("DuckMarket.Title.ja-JP", "Duck Market"),
				("DuckMarket.Title.ko-KR", "Duck Market"),
				("market.seller", "卖家"),
				("DuckMarket.Seller.zh-CN", "卖家"),
				("DuckMarket.Seller.zh-TW", "賣家"),
				("DuckMarket.Seller.en-US", "Seller"),
				("DuckMarket.Seller.ja-JP", "出品者"),
				("DuckMarket.Seller.ko-KR", "판매자"),
				("market.per_item", "每个物品"),
				("DuckMarket.PerItem.zh-CN", "每个物品"),
				("DuckMarket.PerItem.zh-TW", "每個物品"),
				("DuckMarket.PerItem.en-US", "Per Item"),
				("DuckMarket.PerItem.ja-JP", "個あたり"),
				("DuckMarket.PerItem.ko-KR", "개당")
			};
			for (int entryIndex = 0; entryIndex < array.Length; entryIndex++)
			{
				var (localizationKey, localizedValue) = array[entryIndex];
				method.Invoke(null, new object[2] { localizationKey, localizedValue });
				DuckMarket.Logger.Verbose("[DuckMarket] ✅ 注册本地化文本: " + localizationKey + " = " + localizedValue);
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 设置本地化覆盖失败: {0}", arg));
		}
	}

	private void UpdateListingEntryBuyButtonsLanguage()
	{
		try
		{
			if (_scrollView == null || _scrollView.content == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ ScrollView content为null，跳过更新购买按钮");
				return;
			}
			NoteIndexView_Entry[] componentsInChildren = _scrollView.content.GetComponentsInChildren<NoteIndexView_Entry>(includeInactive: true);
			DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - 找到 {0} 个Entry", componentsInChildren.Length));
			int updatedBuyButtonCount = 0;
			int updatedStatusTextCount = 0;
			NoteIndexView_Entry[] array = componentsInChildren;
			foreach (NoteIndexView_Entry noteIndexView_Entry in array)
			{
				Button componentInChildren = noteIndexView_Entry.GetComponentInChildren<Button>(includeInactive: true);
				if (componentInChildren != null && componentInChildren.gameObject.name == "Deal")
				{
					TextMeshProUGUI[] componentsInChildren2 = componentInChildren.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
					for (int j = 0; j < componentsInChildren2.Length; j++)
					{
						componentsInChildren2[j].text = LocalizationStrings.GetBuyButtonLabel();
					}
					updatedBuyButtonCount++;
				}
				if (!_entrySoldOutTexts.ContainsKey(noteIndexView_Entry))
				{
					continue;
				}
				GameObject gameObject = _entrySoldOutTexts[noteIndexView_Entry];
				if (!(gameObject != null))
				{
					continue;
				}
				TextMeshProUGUI component = gameObject.GetComponent<TextMeshProUGUI>();
				if (component != null)
				{
					if (gameObject.name == "SoldOutText")
					{
						component.text = LocalizationStrings.GetItemSoldOutLabel();
					}
					else if (gameObject.name == "PurchaseSuccessText")
					{
						component.text = LocalizationStrings.GetPurchaseSuccessLabel();
					}
					updatedStatusTextCount++;
				}
			}
			DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - ✅ 更新了 {0} 个购买按钮, {1} 个状态文字", updatedBuyButtonCount, updatedStatusTextCount));
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新购买按钮语言失败: {0}", arg));
		}
	}

	private void UpdateInspectorInventoryDisplayLanguage()
	{
		try
		{
			if (_inspectorInventoryDisplay == null)
			{
				DuckMarket.Logger.Verbose("[DuckMarket]   - ⚠️ _inspectorInventoryDisplay 为 null，跳过更新");
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket] 🔄 开始更新右侧物品栏语言...");
			MethodInfo method = typeof(InventoryDisplay).GetMethod("Refresh", BindingFlags.Instance | BindingFlags.Public);
			if (method != null)
			{
				method.Invoke(_inspectorInventoryDisplay, null);
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 调用了 InventoryDisplay.Refresh()");
			}
			else
			{
				PropertyInfo property = typeof(InventoryDisplay).GetProperty("Target", BindingFlags.Instance | BindingFlags.Public);
				if (property != null && property.CanRead && property.CanWrite)
				{
					object value = property.GetValue(_inspectorInventoryDisplay);
					if (value != null)
					{
						property.SetValue(_inspectorInventoryDisplay, null);
						property.SetValue(_inspectorInventoryDisplay, value);
						DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 重新设置了 InventoryDisplay.Target 以触发刷新");
					}
					else
					{
						DuckMarket.Logger.Verbose("[DuckMarket]   - ⚠️ InventoryDisplay.Target 为 null");
					}
				}
				else
				{
					DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 找不到 InventoryDisplay.Target 属性");
				}
			}
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 右侧物品栏语言更新完成");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新右侧物品栏语言失败: {0}", arg));
		}
	}

	private void UpdateShowOwnedOnlyButtonLanguage()
	{
		try
		{
			if (_showOwnedOnlyButton == null)
			{
				DuckMarket.Logger.Verbose("[DuckMarket]   - ⚠️ '仅显示拥有的物品'按钮为空，跳过语言更新");
				return;
			}
			string buttonLabel = LocalizationManager.GetText("market.show_owned_only", "仅拥有");
			TextMeshProUGUI[] componentsInChildren = _showOwnedOnlyButton.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].text = buttonLabel;
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 更新'仅显示拥有的物品'按钮文本: " + buttonLabel);
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新'仅显示拥有的物品'按钮语言失败: {0}", arg));
		}
	}
}

