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
	protected override void Awake()
	{
		base.Awake();
		Instance = this;
		DuckMarket.Logger.Info("[DuckMarket] ========== 开始初始化鸭鸭市场UI ==========");
		try
		{
			LocalizationManager.Initialize();
			SyncGameLanguageOnStartup();
			SubscribeToLanguageChanges();
			FindOriginalNoteIndexView();
			CloneNoteIndexView();
			GetComponentReferences();
			CustomizeUI();
			InitializeEntryPool();
			InitializeItemDisplay();
			InitializeDealButton();
			WrapInspectorInScrollView();
			DuckMarket.Logger.Verbose("[DuckMarket] ========== ✅ 初始化完成 ==========");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 初始化失败: {0}", arg));
		}
	}

	private void CleanupAllClonedPanels()
	{
		try
		{
			if (_currentPurchasePanel != null)
			{
				UnityEngine.Object.Destroy(_currentPurchasePanel);
				_currentPurchasePanel = null;
				DuckMarket.Logger.Verbose("[DuckMarket] 🧹 已销毁当前购买详情面板");
			}
			Type type = Type.GetType("Duckov.StrongNotification, TeamSoda.Duckov.Core");
			if (type == null)
			{
				return;
			}
			PropertyInfo property = type.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
			if (property == null)
			{
				return;
			}
			object value = property.GetValue(null);
			if (value == null || value as MonoBehaviour == null)
			{
				return;
			}
			FieldInfo field = type.GetField("mainFadeGroup", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null)
			{
				return;
			}
			MonoBehaviour monoBehaviour = field.GetValue(value) as MonoBehaviour;
			if (monoBehaviour == null)
			{
				return;
			}
			int removedPanelCount = 0;
			for (int childIndex = monoBehaviour.transform.childCount - 1; childIndex >= 0; childIndex--)
			{
				Transform child = monoBehaviour.transform.GetChild(childIndex);
				if (child.name == "CustomPurchasePanel" || child.name == "ClonedItemDetailsPanel" || child.name == "DedicatedPurchasePanel")
				{
					UnityEngine.Object.Destroy(child.gameObject);
					removedPanelCount++;
				}
			}
			if (removedPanelCount > 0)
			{
				DuckMarket.Logger.Info(string.Format("[DuckMarket] 🧹 清理了 {0} 个克隆面板", removedPanelCount));
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 清理克隆面板失败: {0}", arg));
		}
	}

	private void RemoveDOTweenComponents(GameObject panel)
	{
		try
		{
			Type type = Type.GetType("DG.Tweening.DOTweenAnimation, DOTween");
			if (type == null)
			{
				DuckMarket.Logger.Verbose("[DuckMarket] ℹ️ 未找到DOTweenAnimation类型，可能游戏未使用DOTween");
				return;
			}
			Component[] componentsInChildren = panel.GetComponentsInChildren(type, includeInactive: true);
			if (componentsInChildren.Length == 0)
			{
				DuckMarket.Logger.Verbose("[DuckMarket] ℹ️ 面板中没有DOTween组件");
				return;
			}
			int removedTweenCount = 0;
			Component[] array = componentsInChildren;
			for (int i = 0; i < array.Length; i++)
			{
				MonoBehaviour monoBehaviour = array[i] as MonoBehaviour;
				if (monoBehaviour != null)
				{
					monoBehaviour.enabled = false;
					UnityEngine.Object.Destroy(monoBehaviour);
					removedTweenCount++;
				}
			}
			DuckMarket.Logger.Info(string.Format("[DuckMarket] 🧹 已移除 {0} 个DOTween组件，避免引用错误", removedTweenCount));
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 移除DOTween组件失败: {0}", arg));
		}
	}

	private void AddMoneyDisplayToTopRight()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 💰 添加资产显示到右上角...");
			InventoryView inventoryView = UnityEngine.Object.FindObjectOfType<InventoryView>(includeInactive: true);
			if (inventoryView == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 找不到InventoryView，尝试通过GameplayUIManager获取...");
				inventoryView = GameplayUIManager.GetViewInstance<InventoryView>();
			}
			if (inventoryView == null)
			{
				DuckMarket.Logger.Error("[DuckMarket]   - ❌ 找不到InventoryView，无法克隆MoneyDisplay");
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到InventoryView: " + inventoryView.gameObject.name);
			MoneyDisplay[] componentsInChildren = inventoryView.GetComponentsInChildren<MoneyDisplay>(includeInactive: true);
			if (componentsInChildren == null || componentsInChildren.Length == 0)
			{
				DuckMarket.Logger.Error("[DuckMarket]   - ❌ InventoryView中找不到MoneyDisplay组件");
				return;
			}
			MoneyDisplay moneyDisplay = componentsInChildren[0];
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到MoneyDisplay: " + moneyDisplay.gameObject.name);
			if (_fadeGroup == null)
			{
				DuckMarket.Logger.Error("[DuckMarket]   - ❌ 找不到FadeGroup");
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到FadeGroup: " + _fadeGroup.name);
			Transform transform = moneyDisplay.transform.parent;
			if (transform == null)
			{
				DuckMarket.Logger.Error("[DuckMarket]   - ❌ MoneyDisplay没有父容器");
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到MoneyDisplay父容器: " + transform.name);
			GameObject gameObject = UnityEngine.Object.Instantiate(transform.gameObject);
			gameObject.name = "MoneyDisplayContainer_Cloned";
			Button[] componentsInChildren2 = gameObject.GetComponentsInChildren<Button>(includeInactive: true);
			foreach (Button button in componentsInChildren2)
			{
				UnityEngine.Object.Destroy(button.gameObject);
				DuckMarket.Logger.Verbose("[DuckMarket]   - 删除不需要的按钮: " + button.gameObject.name);
			}
			Transform transform2 = gameObject.transform.Find("CashIcon");
			if (transform2 != null)
			{
				UnityEngine.Object.Destroy(transform2.gameObject);
				DuckMarket.Logger.Info("[DuckMarket]   - 删除现金图标: CashIcon");
			}
			Transform transform3 = gameObject.transform.Find("CashText");
			if (transform3 != null)
			{
				UnityEngine.Object.Destroy(transform3.gameObject);
				DuckMarket.Logger.Info("[DuckMarket]   - 删除现金文本: CashText");
			}
			Transform transform4 = _fadeGroup?.transform.Find("Content/LeftLayout");
			if (transform4 == null)
			{
				DuckMarket.Logger.Error("[DuckMarket]   - ❌ 找不到LeftLayout");
				UnityEngine.Object.Destroy(gameObject);
				return;
			}
			gameObject.transform.SetParent(transform4, worldPositionStays: false);
			DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ MoneyDisplay添加到LeftLayout");
			RectTransform component = gameObject.GetComponent<RectTransform>();
			if (component != null)
			{
				component.anchorMin = new Vector2(1f, 1f);
				component.anchorMax = new Vector2(1f, 1f);
				component.pivot = new Vector2(1f, 1f);
				component.anchoredPosition = new Vector2(0f, 0f);
				component.sizeDelta = new Vector2(420f, 50f);
				LayoutElement layoutElement = gameObject.GetComponent<LayoutElement>();
				if (layoutElement == null)
				{
					layoutElement = gameObject.AddComponent<LayoutElement>();
				}
				layoutElement.ignoreLayout = true;
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ MoneyDisplay使用绝对定位在右上角: anchoredPosition=(-10, -10)");
			}
			else
			{
				DuckMarket.Logger.Error("[DuckMarket]   - ❌ 克隆的MoneyDisplay容器没有RectTransform");
				UnityEngine.Object.Destroy(gameObject);
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 添加MoneyDisplay失败: {0}", arg));
		}
	}

	protected override void OnOpen()
	{
		base.OnOpen();
		ItemDisplayPatch.RefreshStorageCache();
		EnsurePlaceHolderHidden();
		if (_isPurchaseOrderMode)
		{
			LoadPurchaseOrdersAsync().Forget();
		}
		else
		{
			LoadListingsAsync().Forget();
		}
		try
		{
			if (_searchBar != null)
			{
				TMP_InputField componentInChildren = _searchBar.GetComponentInChildren<TMP_InputField>();
				if (componentInChildren != null)
				{
					componentInChildren.SetTextWithoutNotify("");
					componentInChildren.interactable = true;
					componentInChildren.readOnly = false;
					componentInChildren.caretPosition = 0;
					componentInChildren.selectionAnchorPosition = 0;
					componentInChildren.selectionFocusPosition = 0;
				}
			}
			_currentSearchText = "";
			if (_fadeGroup != null)
			{
				_fadeGroup.Show();
			}
			Transform transform = _fadeGroup.transform.Find("Content");
			if (transform != null)
			{
				Transform transform2 = transform.Find("LeftLayout");
				if (transform2 != null)
				{
					Canvas.ForceUpdateCanvases();
					LayoutRebuilder.ForceRebuildLayoutImmediate(transform2.GetComponent<RectTransform>());
					RectTransform component = transform2.GetComponent<RectTransform>();
					float width = component.rect.width;
					RectTransform component2 = transform.GetComponent<RectTransform>();
					transform.Find("Inspector");
					float width2 = component2.rect.width;
					float inspectorPanelWidth = 936f;
					float leftPadding = 16f;
					float rightSpacing = 20f;
					float availableListWidth = width2 - inspectorPanelWidth - leftPadding - rightSpacing;
					component.offsetMin = new Vector2(leftPadding, component.offsetMin.y);
					component.offsetMax = new Vector2(leftPadding + availableListWidth, component.offsetMax.y);
					Canvas.ForceUpdateCanvases();
					LayoutRebuilder.ForceRebuildLayoutImmediate(component);
					width = component.rect.width;
					Transform transform3 = transform2.Find("Entries Scroll View");
					if (transform3 != null)
					{
						RectTransform component3 = transform3.GetComponent<RectTransform>();
						if (component3 != null && component3.rect.width < width - 10f)
						{
							component3.sizeDelta = new Vector2(width, component3.sizeDelta.y);
							Canvas.ForceUpdateCanvases();
							LayoutRebuilder.ForceRebuildLayoutImmediate(component);
						}
					}
				}
			}
			if (!_hasPopulatedItems && _inspectorInventoryDisplay != null && _itemDisplayPool != null)
			{
				PopulateGameItems();
				_hasPopulatedItems = true;
			}
			RefreshEntries();
			UpdateDynamicUILanguage();
			if (_inspectorInventoryDisplay != null && _hasPopulatedItems)
			{
				RefreshMarketItemDisplays();
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ OnOpen失败: {0}", arg));
		}
	}

	private void RefreshMarketItemDisplays()
	{
		try
		{
			if (_inspectorInventoryDisplay == null)
			{
				return;
			}
			PropertyInfo property = typeof(InventoryDisplay).GetProperty("SelectedPage", BindingFlags.Instance | BindingFlags.Public);
			if (property != null && property.CanRead)
			{
				int selectedPage = (int)property.GetValue(_inspectorInventoryDisplay);
				MethodInfo method = typeof(InventoryDisplay).GetMethod("SetPage", BindingFlags.Instance | BindingFlags.Public);
				if (method != null)
				{
					method.Invoke(_inspectorInventoryDisplay, new object[1] { selectedPage });
					DuckMarket.Logger.Info(string.Format("[DuckMarket] ✅ 已刷新物品栏显示（当前第 {0} 页）", selectedPage));
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ RefreshMarketItemDisplays失败: {0}", arg));
		}
	}

	protected override void OnClose()
	{
		base.OnClose();
		ItemDisplayPatch.ClearCache();
		DuckMarket.Logger.Info("[DuckMarket] OnClose - 隐藏UI");
		try
		{
			if (_searchBar != null)
			{
				TMP_InputField componentInChildren = _searchBar.GetComponentInChildren<TMP_InputField>();
				if (componentInChildren != null)
				{
					componentInChildren.DeactivateInputField();
					componentInChildren.SetTextWithoutNotify("");
					DuckMarket.Logger.Verbose("[DuckMarket] ✅ 左侧搜索框已清空");
				}
			}
			if (_inspectorSearchBar != null)
			{
				TMP_InputField componentInChildren2 = _inspectorSearchBar.GetComponentInChildren<TMP_InputField>();
				if (componentInChildren2 != null)
				{
					componentInChildren2.DeactivateInputField();
					componentInChildren2.SetTextWithoutNotify("");
					DuckMarket.Logger.Verbose("[DuckMarket] ✅ Inspector搜索框已清空");
				}
			}
			_currentSearchText = "";
			CleanupAllClonedPanels();
			if (_fadeGroup != null)
			{
				_fadeGroup.Hide();
			}
			ClearAllEntries();
			_listings.Clear();
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ UI已隐藏");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ OnClose失败: {0}", arg));
		}
	}

	private void EnsurePlaceHolderHidden()
	{
		if (_inspector == null)
		{
			return;
		}
		try
		{
			Transform transform = _inspector.transform.Find("PlaceHolder");
			if (transform != null && transform.gameObject.activeSelf)
			{
				transform.gameObject.SetActive(value: false);
				DuckMarket.Logger.Info("[DuckMarket] ✅ OnOpen时强制禁用PlaceHolder");
			}
		}
		catch (Exception ex)
		{
			DuckMarket.Logger.Warning("[DuckMarket] ⚠️ EnsurePlaceHolderHidden失败: " + ex.Message);
		}
	}

	private void FindOriginalNoteIndexView()
	{
		DuckMarket.Logger.Verbose("[DuckMarket] 🔍 寻找原始NoteIndexView...");
		if (GameplayUIManager.Instance != null)
		{
			_originalView = GameplayUIManager.GetViewInstance<NoteIndexView>();
			if (_originalView != null)
			{
				DuckMarket.Logger.Verbose("[DuckMarket] ✅ 通过GameplayUIManager找到: " + _originalView.gameObject.name);
				return;
			}
		}
		DuckMarket.Logger.Warning("[DuckMarket] ⚠️ GameplayUIManager获取失败，尝试场景查找...");
		_originalView = UnityEngine.Object.FindObjectOfType<NoteIndexView>(includeInactive: true);
		if (_originalView == null)
		{
			throw new Exception("找不到原始的NoteIndexView！请确保在GameplayUIManager初始化后调用。");
		}
		DuckMarket.Logger.Verbose("[DuckMarket] ✅ 通过场景查找找到: " + _originalView.gameObject.name);
	}

	private void CloneNoteIndexView()
	{
		DuckMarket.Logger.Info("[DuckMarket] 📋 克隆GameObject结构...");
		_clonedViewRoot = UnityEngine.Object.Instantiate(_originalView.gameObject, base.transform);
		_clonedViewRoot.name = "DuckMarket_NoteClone";
		RectTransform component = _clonedViewRoot.GetComponent<RectTransform>();
		if (component != null)
		{
			component.anchorMin = Vector2.zero;
			component.anchorMax = Vector2.one;
			component.sizeDelta = Vector2.zero;
			component.anchoredPosition = Vector2.zero;
		}
		Canvas canvas = _clonedViewRoot.GetComponent<Canvas>();
		if (canvas == null)
		{
			DuckMarket.Logger.Verbose("[DuckMarket]   - 在克隆的GameObject上添加新Canvas组件");
			canvas = _clonedViewRoot.AddComponent<Canvas>();
			DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 已添加新Canvas组件");
		}
		else
		{
			DuckMarket.Logger.Verbose("[DuckMarket]   - 克隆的GameObject上已有Canvas组件");
		}
		canvas.overrideSorting = true;
		canvas.sortingOrder = -1;
		DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - ✅ Canvas设置完成: sortingOrder={0}, overrideSorting={1}", canvas.sortingOrder, canvas.overrideSorting));
		DuckMarket.Logger.Info("[DuckMarket]   - Canvas GameObject: " + canvas.gameObject.name);
		if (_clonedViewRoot.GetComponent<GraphicRaycaster>() == null)
		{
			DuckMarket.Logger.Verbose("[DuckMarket]   - 添加GraphicRaycaster组件以支持UI交互");
			_clonedViewRoot.AddComponent<GraphicRaycaster>();
			DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ GraphicRaycaster已添加");
		}
		else
		{
			DuckMarket.Logger.Verbose("[DuckMarket]   - GraphicRaycaster组件已存在");
		}
		NoteIndexView component2 = _clonedViewRoot.GetComponent<NoteIndexView>();
		if (component2 != null)
		{
			UnityEngine.Object.Destroy(component2);
			DuckMarket.Logger.Verbose("[DuckMarket]   - 已移除原始NoteIndexView脚本");
		}
		DuckMarket.Logger.Verbose(string.Format("[DuckMarket] ✅ GameObject克隆完成，子对象数量: {0}", _clonedViewRoot.transform.childCount));
	}

	private void GetComponentReferences()
	{
		DuckMarket.Logger.Verbose("[DuckMarket] 🔗 获取组件引用...");
		_fadeGroup = _clonedViewRoot.GetComponentInChildren<FadeGroup>();
		DuckMarket.Logger.Info("[DuckMarket]   - FadeGroup: " + ((_fadeGroup != null) ? "✅" : "❌"));
		ScrollRect[] componentsInChildren = _clonedViewRoot.GetComponentsInChildren<ScrollRect>(includeInactive: true);
		_scrollView = ((componentsInChildren.Length != 0) ? componentsInChildren[0] : null);
		DuckMarket.Logger.Info("[DuckMarket]   - ScrollRect: " + ((_scrollView != null) ? string.Format("✅ ({0}个)", componentsInChildren.Length) : "❌"));
		NoteIndexView_Entry[] componentsInChildren2 = _clonedViewRoot.GetComponentsInChildren<NoteIndexView_Entry>(includeInactive: true);
		_entryTemplate = ((componentsInChildren2.Length != 0) ? componentsInChildren2[0] : null);
		DuckMarket.Logger.Info("[DuckMarket]   - EntryTemplate: " + ((_entryTemplate != null) ? string.Format("✅ (找到{0}个)", componentsInChildren2.Length) : "❌"));
		if (_scrollView != null && _scrollView.content != null)
		{
			Transform transform = _scrollView.content.Find("Entry");
			if (transform != null)
			{
				_entryTemplate = transform.GetComponent<NoteIndexView_Entry>();
				_entryTemplate.gameObject.SetActive(value: false);
				DuckMarket.Logger.Info("[DuckMarket]   - 使用Content下的Entry作为模板");
			}
		}
		Transform transform2 = _clonedViewRoot.transform.Find("Content/LeftLayout/Entries Scroll View/PlaceHolder");
		if (transform2 == null)
		{
			transform2 = _clonedViewRoot.transform.Find("FadeGroup/Content/LeftLayout/Entries Scroll View/PlaceHolder");
		}
		if (transform2 == null)
		{
			transform2 = _clonedViewRoot.transform.Find("FadeGroup/Content/LeftLayout/NoEntryIndicator");
		}
		if (transform2 == null)
		{
			transform2 = _clonedViewRoot.transform.Find("FadeGroup/NoEntryIndicator");
		}
		if (transform2 == null)
		{
			transform2 = _clonedViewRoot.transform.Find("NoEntryIndicator");
		}
		if (transform2 == null)
		{
			Transform transform3 = _clonedViewRoot.transform.Find("FadeGroup/Content/LeftLayout");
			if (transform3 == null)
			{
				transform3 = _clonedViewRoot.transform.Find("Content/LeftLayout");
			}
			if (transform3 != null)
			{
				Transform transform4 = transform3.Find("Entries Scroll View");
				if (transform4 != null)
				{
					Transform transform5 = transform4.Find("PlaceHolder");
					if (transform5 != null)
					{
						transform2 = transform5;
						DuckMarket.Logger.Verbose("[DuckMarket]   - 在Entries Scroll View下找到PlaceHolder");
					}
				}
				if (transform2 == null)
				{
					Transform[] componentsInChildren3 = transform3.GetComponentsInChildren<Transform>(includeInactive: true);
					foreach (Transform transform6 in componentsInChildren3)
					{
						if (transform6.name.Contains("NoEntry") || transform6.name.Contains("Indicator") || transform6.name.Contains("Empty") || transform6.name.Contains("PlaceHolder") || transform6.name.Contains("Placeholder"))
						{
							transform2 = transform6;
							DuckMarket.Logger.Verbose("[DuckMarket]   - 递归找到可能的指示器: " + transform6.name);
							break;
						}
					}
				}
			}
		}
		_noEntryIndicator = ((transform2 != null) ? transform2.gameObject : null);
		string noEntryIndicatorStatus = "⚠️ 未找到";
		if (_noEntryIndicator != null)
		{
			noEntryIndicatorStatus = "✅ (" + _noEntryIndicator.name + ")";
		}
		DuckMarket.Logger.Info("[DuckMarket]   - NoEntryIndicator: " + noEntryIndicatorStatus);
		TextMeshProUGUI[] componentsInChildren4 = _clonedViewRoot.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
		foreach (TextMeshProUGUI textMeshProUGUI in componentsInChildren4)
		{
			if (textMeshProUGUI.gameObject.name.Contains("Count") || textMeshProUGUI.gameObject.name.Contains("count"))
			{
				_noteCountText = textMeshProUGUI;
				if (_noteCountText != null && _noteCountText.gameObject != null)
				{
					_noteCountText.gameObject.SetActive(value: false);
					DuckMarket.Logger.Verbose("[DuckMarket]   - NoteCountText: ✅ 已找到并隐藏");
				}
				break;
			}
		}
		if (_noteCountText == null)
		{
			DuckMarket.Logger.Verbose("[DuckMarket]   - NoteCountText: ⚠️ 未找到");
		}
		try
		{
			Transform transform7 = _clonedViewRoot.transform.Find("Content");
			if (transform7 != null)
			{
				Transform transform8 = transform7.Find("Inspector");
				if (transform8 != null)
				{
					Component component = transform8.GetComponent("NoteIndexView_Inspector");
					_inspector = ((component != null) ? component : transform8);
					DuckMarket.Logger.Info("[DuckMarket]   - Inspector: ✅ (从克隆的Content中找到: " + transform8.gameObject.name + ")");
				}
				else
				{
					DuckMarket.Logger.Warning("[DuckMarket]   - Inspector: ⚠️ 在克隆的Content中找不到Inspector");
				}
			}
			else
			{
				DuckMarket.Logger.Error("[DuckMarket]   - Inspector: ❌ 找不到克隆的Content");
			}
		}
		catch (Exception ex)
		{
			DuckMarket.Logger.Error("[DuckMarket]   - Inspector: ❌ 获取失败: " + ex.Message);
		}
		DuckMarket.Logger.Verbose("[DuckMarket] ✅ 组件引用获取完成");
	}

	private void CustomizeUI()
	{
		DuckMarket.Logger.Verbose("[DuckMarket] 🎨 定制UI...");
		try
		{
			LogGameObjectHierarchy(_clonedViewRoot.transform, 0);
			SetupLocalizationOverrides();
			string currentLanguageKey = GetCurrentLanguageKey();
			DuckMarket.Logger.Verbose("[DuckMarket] 🌐 当前游戏语言Key: " + currentLanguageKey);
			foreach (Component item in (from c in _clonedViewRoot.GetComponentsInChildren<Component>(includeInactive: true)
				where c.GetType().Name == "TextLocalizor"
				select c).ToList())
			{
				PropertyInfo property = item.GetType().GetProperty("Key");
				if (property != null && property.GetValue(item) is string localizationKey && (localizationKey.Contains("Note") || localizationKey.Contains("笔记") || localizationKey.Contains("筆記")))
				{
					property.SetValue(item, currentLanguageKey);
					DuckMarket.Logger.Verbose("[DuckMarket] ✅ 设置TextLocalizor Key为: " + currentLanguageKey);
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
					if (property2 != null && property2.GetValue(item2) is string localizationKey && (localizationKey.Contains("Note") || localizationKey.Contains("笔记") || localizationKey.Contains("筆記")))
					{
						property2.SetValue(item2, currentLanguageKey);
						DuckMarket.Logger.Verbose("[DuckMarket] ✅ 设置ViewTabs中的TextLocalizor Key为: " + currentLanguageKey);
					}
				}
			}
			if (_fadeGroup != null)
			{
				GameObject gameObject = _fadeGroup.gameObject;
				DuckMarket.Logger.Info("[DuckMarket]   - FadeGroup GameObject: " + gameObject.name);
				Transform transform = gameObject.transform.Find("Content");
				if (transform != null)
				{
					RectTransform component = transform.GetComponent<RectTransform>();
					if (component != null)
					{
						DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - Content当前: anchorMin={0}, anchorMax={1}, sizeDelta={2}", component.anchorMin, component.anchorMax, component.sizeDelta));
						DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - Content当前offsetMin: {0}, offsetMax: {1}", component.offsetMin, component.offsetMax));
						component.sizeDelta = new Vector2(-200f, -100f);
						DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - ✅ 调整Content sizeDelta: {0}", component.sizeDelta));
						component.offsetMin = new Vector2(component.offsetMin.x, component.offsetMin.y + 50f);
						component.offsetMax = new Vector2(component.offsetMax.x, component.offsetMax.y - 50f);
						DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - ✅ 调整Content垂直位置：offsetMin={0}, offsetMax={1}", component.offsetMin, component.offsetMax));
						LayoutElement component2 = transform.GetComponent<LayoutElement>();
						if (component2 != null)
						{
							DuckMarket.Logger.Verbose("[DuckMarket]   - Content LayoutElement当前状态:");
							DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - preferredWidth: {0}", component2.preferredWidth));
							DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - minWidth: {0}", component2.minWidth));
							component2.preferredWidth = -1f;
							component2.minWidth = -1f;
							DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 移除Content LayoutElement宽度限制");
						}
						HorizontalLayoutGroup component3 = transform.GetComponent<HorizontalLayoutGroup>();
						if (component3 != null)
						{
							DuckMarket.Logger.Verbose("[DuckMarket]   - Content HorizontalLayoutGroup当前设置:");
							DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - padding: L={0}, R={1}", component3.padding.left, component3.padding.right));
							DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - spacing: {0}", component3.spacing));
							DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - childControlWidth: {0}", component3.childControlWidth));
							DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - childForceExpandWidth: {0}", component3.childForceExpandWidth));
							component3.padding.left = 16;
							component3.padding.right = 16;
							component3.spacing = 20f;
							component3.childControlWidth = false;
							component3.childForceExpandWidth = false;
							DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 调整HorizontalLayoutGroup: padding(L=16,R=16), spacing=20, childControlWidth=false");
						}
						Transform transform2 = transform.Find("LeftLayout");
						if (transform2 != null)
						{
							RectTransform component4 = transform2.GetComponent<RectTransform>();
							if (component4 != null)
							{
								LayoutElement component5 = transform2.GetComponent<LayoutElement>();
								if (component5 != null)
								{
									DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - LeftLayout当前宽度: {0}", component5.preferredWidth));
									component5.preferredWidth = 700f;
									DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - ✅ 调整LeftLayout宽度: {0}", component5.preferredWidth));
								}
								else
								{
									DuckMarket.Logger.Info(string.Format("[DuckMarket]   - LeftLayout当前宽度: {0}", component4.sizeDelta.x));
									component4.sizeDelta = new Vector2(700f, component4.sizeDelta.y);
									DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - ✅ 调整LeftLayout宽度: {0}", component4.sizeDelta.x));
								}
								Transform transform3 = transform2.Find("Entries Scroll View");
								if (transform3 != null)
								{
									RectTransform component6 = transform3.GetComponent<RectTransform>();
									LayoutElement component7 = transform3.GetComponent<LayoutElement>();
									if (component7 != null)
									{
										DuckMarket.Logger.Verbose("[DuckMarket]   - Entries Scroll View当前状态:");
										DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - RectTransform: anchorMin={0}, anchorMax={1}, sizeDelta={2}", component6.anchorMin, component6.anchorMax, component6.sizeDelta));
										DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - LayoutElement: preferredWidth={0}, minWidth={1}, flexibleWidth={2}", component7.preferredWidth, component7.minWidth, component7.flexibleWidth));
										component7.preferredWidth = -1f;
										component7.minWidth = -1f;
										component7.flexibleWidth = 1f;
										component6.sizeDelta = new Vector2(0f, component6.sizeDelta.y);
										DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 调整Entries Scroll View: flexibleWidth=1, sizeDelta.x=0");
									}
									else
									{
										DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ Entries Scroll View 没有 LayoutElement 组件");
									}
								}
								VerticalLayoutGroup component8 = transform2.GetComponent<VerticalLayoutGroup>();
								if (component8 != null)
								{
									DuckMarket.Logger.Verbose("[DuckMarket]   - VerticalLayoutGroup当前设置:");
									DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - padding: L={0}, R={1}, T={2}, B={3}", component8.padding.left, component8.padding.right, component8.padding.top, component8.padding.bottom));
									DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - spacing: {0}", component8.spacing));
									DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - childControlWidth: {0}", component8.childControlWidth));
									DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - childForceExpandWidth: {0}", component8.childForceExpandWidth));
									component8.padding.left = 0;
									component8.padding.right = 0;
									component8.childControlWidth = true;
									component8.childForceExpandWidth = true;
									DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 调整VerticalLayoutGroup: padding(L=0,R=0), childControlWidth=true, childForceExpandWidth=true");
									Canvas.ForceUpdateCanvases();
									LayoutRebuilder.ForceRebuildLayoutImmediate(component4);
									DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - 验证设置: childControlWidth={0}, childForceExpandWidth={1}", component8.childControlWidth, component8.childForceExpandWidth));
								}
							}
						}
						Transform transform4 = transform.Find("Inspector");
						if (transform4 != null)
						{
							RectTransform component9 = transform4.GetComponent<RectTransform>();
							if (component9 != null)
							{
								LayoutElement component10 = transform4.GetComponent<LayoutElement>();
								if (component10 != null)
								{
									DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - Inspector（详情面板）当前宽度: {0}", component10.preferredWidth));
									component10.preferredWidth = 936f;
									DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - ✅ 保持Inspector宽度: {0}", component10.preferredWidth));
								}
								else
								{
									DuckMarket.Logger.Info(string.Format("[DuckMarket]   - Inspector（详情面板）当前宽度: {0}", component9.sizeDelta.x));
									component9.sizeDelta = new Vector2(936f, component9.sizeDelta.y);
									DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - ✅ 保持Inspector宽度: {0}", component9.sizeDelta.x));
								}
							}
						}
					}
				}
				else
				{
					DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 找不到Content GameObject！");
				}
			}
			InitializeSearchBar();
			InitializeMyListingsButton();
			InitializeInspectorSearchBar();
			InitializeInspectorInventoryDisplay();
			InitializePaginationButtons();
			AddMoneyDisplayToTopRight();
			AddFilterDisplayToInspector();
			AddFilterButtonsToSearchBar();
			AnalyzeFormulaRegisterButton();
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ UI定制完成");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 定制UI失败: {0}", arg));
		}
	}

	private void InitializeEntryPool()
	{
		DuckMarket.Logger.Verbose("[DuckMarket] 🏊 初始化对象池...");
		if (_entryTemplate == null)
		{
			DuckMarket.Logger.Error("[DuckMarket] ❌ EntryTemplate为空，无法初始化对象池");
			return;
		}
		if (_scrollView == null || _scrollView.content == null)
		{
			DuckMarket.Logger.Error("[DuckMarket] ❌ ScrollView或Content为空，无法初始化对象池");
			return;
		}
		_entryPool = new PrefabPool<NoteIndexView_Entry>(_entryTemplate, _scrollView.content);
		for (int i = 0; i < 10; i++)
		{
			NoteIndexView_Entry item = _entryPool.Get();
			_entryPool.Release(item);
		}
		DuckMarket.Logger.Verbose(string.Format("[DuckMarket] ✅ 对象池初始化完成（预加载{0}个Entry）", 10));
	}

	private void InitializeItemDisplay()
	{
		DuckMarket.Logger.Verbose("[DuckMarket] 🎨 初始化物品显示组件...");
		try
		{
			InventoryView inventoryView = GameplayUIManager.GetViewInstance<InventoryView>();
			if (inventoryView == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 找不到InventoryView，尝试场景查找...");
				inventoryView = UnityEngine.Object.FindObjectOfType<InventoryView>(includeInactive: true);
			}
			if (inventoryView == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到InventoryView，无法获取ItemDisplay prefab");
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到InventoryView: " + inventoryView.gameObject.name);
			InventoryDisplay[] componentsInChildren = inventoryView.GetComponentsInChildren<InventoryDisplay>(includeInactive: true);
			if (componentsInChildren == null || componentsInChildren.Length == 0)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ InventoryView中找不到InventoryDisplay组件");
				return;
			}
			InventoryDisplay inventoryDisplay = componentsInChildren[0];
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到InventoryDisplay: " + inventoryDisplay.gameObject.name);
			FieldInfo field = typeof(InventoryDisplay).GetField("entryPrefab", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到InventoryDisplay.entryPrefab字段");
				return;
			}
			InventoryEntry inventoryEntry = field.GetValue(inventoryDisplay) as InventoryEntry;
			if (inventoryEntry == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ InventoryEntry prefab为空");
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到InventoryEntry prefab: " + inventoryEntry.gameObject.name);
			FieldInfo field2 = typeof(InventoryEntry).GetField("itemDisplay", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field2 == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到InventoryEntry.itemDisplay字段");
				return;
			}
			ItemDisplay itemDisplay = field2.GetValue(inventoryEntry) as ItemDisplay;
			if (itemDisplay == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ ItemDisplay为空");
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到ItemDisplay: " + itemDisplay.gameObject.name);
			_itemDisplayPrefab = UnityEngine.Object.Instantiate(itemDisplay.gameObject, base.transform).GetComponent<ItemDisplay>();
			_itemDisplayPrefab.gameObject.name = "ItemDisplay_Prefab";
			_itemDisplayPrefab.gameObject.SetActive(value: false);
			_itemDisplayPool = new PrefabPool<ItemDisplay>(_itemDisplayPrefab, _clonedViewRoot.transform);
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ ItemDisplay初始化完成");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 初始化ItemDisplay失败: {0}", arg));
		}
	}

	private void InitializeDealButton()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🔘 初始化购买按钮...");
			DemandPanel demandPanel = UnityEngine.Object.FindObjectOfType<DemandPanel>(includeInactive: true);
			if (demandPanel == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 找不到DemandPanel，尝试使用SupplyPanel");
				InitializeDealButtonFromSupplyPanel();
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到DemandPanel: " + demandPanel.gameObject.name);
			FieldInfo field = typeof(DemandPanel).GetField("entryTemplate", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 找不到DemandPanel.entryTemplate字段");
				InitializeDealButtonFromSupplyPanel();
				return;
			}
			DemandPanel_Entry demandPanel_Entry = field.GetValue(demandPanel) as DemandPanel_Entry;
			if (demandPanel_Entry == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ DemandPanel_Entry prefab为空");
				InitializeDealButtonFromSupplyPanel();
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到DemandPanel_Entry prefab: " + demandPanel_Entry.gameObject.name);
			FieldInfo field2 = typeof(DemandPanel_Entry).GetField("dealButton", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field2 == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 找不到DemandPanel_Entry.dealButton字段");
				InitializeDealButtonFromSupplyPanel();
				return;
			}
			Button button = field2.GetValue(demandPanel_Entry) as Button;
			if (button == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ dealButton为空");
				InitializeDealButtonFromSupplyPanel();
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到dealButton: " + button.gameObject.name);
			_dealButtonPrefab = UnityEngine.Object.Instantiate(button.gameObject, base.transform).GetComponent<Button>();
			_dealButtonPrefab.gameObject.name = "DealButton_Prefab";
			_dealButtonPrefab.gameObject.SetActive(value: false);
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 购买按钮初始化完成（使用DemandPanel按钮）");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 初始化购买按钮失败: {0}", arg));
			InitializeDealButtonFromSupplyPanel();
		}
	}

	private void InitializeDealButtonFromSupplyPanel()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🔘 从SupplyPanel初始化购买按钮...");
			SupplyPanel supplyPanel = UnityEngine.Object.FindObjectOfType<SupplyPanel>(includeInactive: true);
			if (supplyPanel == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 找不到SupplyPanel，使用默认按钮样式");
				CreateDefaultDealButton();
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到SupplyPanel: " + supplyPanel.gameObject.name);
			FieldInfo field = typeof(SupplyPanel).GetField("entryTemplate", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 找不到SupplyPanel.entryTemplate字段");
				CreateDefaultDealButton();
				return;
			}
			SupplyPanel_Entry supplyPanel_Entry = field.GetValue(supplyPanel) as SupplyPanel_Entry;
			if (supplyPanel_Entry == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ SupplyPanel_Entry prefab为空");
				CreateDefaultDealButton();
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到SupplyPanel_Entry prefab: " + supplyPanel_Entry.gameObject.name);
			FieldInfo field2 = typeof(SupplyPanel_Entry).GetField("dealButton", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field2 == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 找不到SupplyPanel_Entry.dealButton字段");
				CreateDefaultDealButton();
				return;
			}
			Button button = field2.GetValue(supplyPanel_Entry) as Button;
			if (button == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ dealButton为空");
				CreateDefaultDealButton();
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 找到dealButton: " + button.gameObject.name);
			_dealButtonPrefab = UnityEngine.Object.Instantiate(button.gameObject, base.transform).GetComponent<Button>();
			_dealButtonPrefab.gameObject.name = "DealButton_Prefab";
			_dealButtonPrefab.gameObject.SetActive(value: false);
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 购买按钮初始化完成（使用SupplyPanel按钮）");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 从SupplyPanel初始化购买按钮失败: {0}", arg));
			CreateDefaultDealButton();
		}
	}

	private void CreateDefaultDealButton()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🔘 创建默认购买按钮...");
			GameObject gameObject = new GameObject("DealButton_Default");
			gameObject.transform.SetParent(base.transform);
			gameObject.SetActive(value: false);
			RectTransform rectTransform = gameObject.AddComponent<RectTransform>();
			rectTransform.sizeDelta = new Vector2(100f, 60f);
			gameObject.AddComponent<Image>().color = new Color(0.2f, 0.7f, 0.2f, 1f);
			_dealButtonPrefab = gameObject.AddComponent<Button>();
			GameObject obj = new GameObject("Text");
			obj.transform.SetParent(rectTransform);
			RectTransform rectTransform2 = obj.AddComponent<RectTransform>();
			rectTransform2.anchorMin = Vector2.zero;
			rectTransform2.anchorMax = Vector2.one;
			rectTransform2.offsetMin = Vector2.zero;
			rectTransform2.offsetMax = Vector2.zero;
			TextMeshProUGUI textMeshProUGUI = obj.AddComponent<TextMeshProUGUI>();
			textMeshProUGUI.text = LocalizationStrings.GetBuyButtonLabel();
			textMeshProUGUI.alignment = TextAlignmentOptions.Center;
			textMeshProUGUI.fontSize = 24f;
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 默认购买按钮创建完成");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 创建默认购买按钮失败: {0}", arg));
		}
	}
}

