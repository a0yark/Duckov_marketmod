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
	private void InitializePaginationButtons()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 📄 初始化分页按钮...");
			Transform transform = _clonedViewRoot.transform.Find("Content");
			if (transform == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ Content为空，无法创建分页按钮");
				return;
			}
			Transform transform2 = transform.Find("LeftLayout");
			if (transform2 == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ LeftLayout为空，无法创建分页按钮");
				return;
			}
			_paginationContainer = new GameObject("PaginationContainer");
			_paginationContainer.transform.SetParent(transform2, worldPositionStays: false);
			RectTransform rectTransform = _paginationContainer.AddComponent<RectTransform>();
			rectTransform.anchorMin = new Vector2(0f, 0f);
			rectTransform.anchorMax = new Vector2(1f, 0f);
			rectTransform.pivot = new Vector2(0.5f, 0f);
			rectTransform.anchoredPosition = new Vector2(0f, 10f);
			rectTransform.sizeDelta = new Vector2(0f, 40f);
			HorizontalLayoutGroup horizontalLayoutGroup = _paginationContainer.AddComponent<HorizontalLayoutGroup>();
			horizontalLayoutGroup.childAlignment = TextAnchor.MiddleCenter;
			horizontalLayoutGroup.spacing = 10f;
			horizontalLayoutGroup.childControlWidth = false;
			horizontalLayoutGroup.childControlHeight = false;
			horizontalLayoutGroup.childForceExpandWidth = false;
			horizontalLayoutGroup.childForceExpandHeight = false;
			Button button = null;
			try
			{
				InventoryView inventoryView = UnityEngine.Object.FindObjectOfType<InventoryView>(includeInactive: true);
				if (inventoryView != null)
				{
					FieldInfo field = inventoryView.GetType().BaseType.GetField("exitButton", BindingFlags.Instance | BindingFlags.NonPublic);
					if (field != null)
					{
						button = field.GetValue(inventoryView) as Button;
						if (button != null)
						{
							DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 从View获取到exitButton（左箭头按钮）");
						}
					}
				}
			}
			catch (Exception ex)
			{
				DuckMarket.Logger.Error("[DuckMarket]   - ❌ 获取exitButton失败: " + ex.Message);
			}
			_prevPageButton = CreatePaginationButton("PrevPageButton", "", button);
			_prevPageButton.transform.SetParent(_paginationContainer.transform, worldPositionStays: false);
			_prevPageButton.onClick.AddListener(OnPrevPageClicked);
			GameObject gameObject = new GameObject("PageInfo");
			gameObject.transform.SetParent(_paginationContainer.transform, worldPositionStays: false);
			gameObject.AddComponent<RectTransform>().sizeDelta = new Vector2(250f, 40f);
			_pageInfoText = gameObject.AddComponent<TextMeshProUGUI>();
			_pageInfoText.text = LocalizationStrings.GetPaginationText(1, 0);
			_pageInfoText.fontSize = 18f;
			_pageInfoText.alignment = TextAlignmentOptions.Center;
			_pageInfoText.color = Color.white;
			TextMeshProUGUI[] componentsInChildren = _clonedViewRoot.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
			if (componentsInChildren.Length != 0 && componentsInChildren[0].font != null)
			{
				_pageInfoText.font = componentsInChildren[0].font;
			}
			_nextPageButton = CreatePaginationButton("NextPageButton", "", button, 180f);
			_nextPageButton.transform.SetParent(_paginationContainer.transform, worldPositionStays: false);
			_nextPageButton.onClick.AddListener(OnNextPageClicked);
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 分页按钮初始化完成");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 初始化分页按钮失败: {0}", arg));
		}
	}

	private Button CreatePaginationButton(string name, string buttonText, Button templateButton, float rotateZ = 0f)
	{
		Button result;
		if (templateButton != null)
		{
			GameObject gameObject = UnityEngine.Object.Instantiate(templateButton.gameObject);
			gameObject.name = name;
			gameObject.SetActive(value: false);
			Component[] array = (from c in gameObject.GetComponentsInChildren<Component>(includeInactive: true)
				where c.GetType().Name == "TextLocalizor" || c.GetType().Name == "FadeGroup" || c.GetType().Name == "FadeElement" || c.GetType().Name == "TrueShadow"
				select c).ToArray();
			foreach (Component component in array)
			{
				if (component != null && !(component is Transform) && !(component is RectTransform))
				{
					UnityEngine.Object.Destroy(component);
				}
			}
			TextMeshProUGUI[] componentsInChildren = gameObject.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
			if (string.IsNullOrEmpty(buttonText))
			{
				TextMeshProUGUI[] array2 = componentsInChildren;
				for (int textIndex = 0; textIndex < array2.Length; textIndex++)
				{
					array2[textIndex].gameObject.SetActive(value: false);
				}
			}
			else
			{
				TextMeshProUGUI[] array2 = componentsInChildren;
				for (int textIndex = 0; textIndex < array2.Length; textIndex++)
				{
					array2[textIndex].text = buttonText;
				}
			}
			RectTransform component2 = gameObject.GetComponent<RectTransform>();
			if (component2 != null)
			{
				component2.sizeDelta = new Vector2(40f, 40f);
				component2.localScale = new Vector3(0.65f, 0.65f, 1f);
				if (rotateZ != 0f)
				{
					component2.localEulerAngles = new Vector3(0f, 0f, rotateZ);
				}
			}
			gameObject.SetActive(value: true);
			result = gameObject.GetComponent<Button>();
		}
		else
		{
			GameObject gameObject = new GameObject(name);
			gameObject.AddComponent<RectTransform>().sizeDelta = new Vector2(120f, 40f);
			gameObject.AddComponent<Image>().color = new Color(0.3f, 0.3f, 0.3f, 1f);
			result = gameObject.AddComponent<Button>();
			GameObject obj = new GameObject("Text");
			obj.transform.SetParent(gameObject.transform, worldPositionStays: false);
			RectTransform rectTransform = obj.AddComponent<RectTransform>();
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = Vector2.one;
			rectTransform.sizeDelta = Vector2.zero;
			TextMeshProUGUI textMeshProUGUI = obj.AddComponent<TextMeshProUGUI>();
			textMeshProUGUI.text = buttonText;
			textMeshProUGUI.fontSize = 18f;
			textMeshProUGUI.color = Color.white;
			textMeshProUGUI.alignment = TextAlignmentOptions.Center;
			TextMeshProUGUI[] componentsInChildren2 = _clonedViewRoot.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
			if (componentsInChildren2.Length != 0 && componentsInChildren2[0].font != null)
			{
				textMeshProUGUI.font = componentsInChildren2[0].font;
			}
		}
		return result;
	}

	private void UpdatePaginationButtons()
	{
		try
		{
			if (_pageInfoText != null)
			{
				_pageInfoText.text = LocalizationStrings.GetPaginationText(_currentPage + 1, _totalItems);
			}
			if (!_paginationButtonsTemporarilyDisabled)
			{
				if (_prevPageButton != null)
				{
					_prevPageButton.interactable = _currentPage > 0;
				}
				if (_nextPageButton != null)
				{
					_nextPageButton.interactable = _currentPage < _totalPages - 1;
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新分页按钮状态失败: {0}", arg));
		}
	}

	private IEnumerator DisableButtonTemporarily(Button button, float duration)
	{
		if (!(button == null))
		{
			button.interactable = false;
			yield return new WaitForSeconds(duration);
			button.interactable = true;
		}
	}

	private IEnumerator DisablePaginationButtonsTemporarily(float duration)
	{
		_paginationButtonsTemporarilyDisabled = true;
		if (_prevPageButton != null)
		{
			_prevPageButton.interactable = false;
		}
		if (_nextPageButton != null)
		{
			_nextPageButton.interactable = false;
		}
		yield return new WaitForSeconds(duration);
		_paginationButtonsTemporarilyDisabled = false;
		UpdatePaginationButtons();
	}

	private void OnPrevPageClicked()
	{
		try
		{
			if (_currentPage > 0 && !_paginationButtonsTemporarilyDisabled)
			{
				StartCoroutine(DisablePaginationButtonsTemporarily(1f));
				_currentPage--;
				DuckMarket.Logger.Info(string.Format("[DuckMarket] ◀ 上一页，当前页: {0}", _currentPage + 1));
				if (_isPurchaseOrderMode)
				{
					LoadPurchaseOrdersAsync().Forget();
				}
				else
				{
					LoadListingsAsync().Forget();
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 上一页失败: {0}", arg));
		}
	}

	private void OnNextPageClicked()
	{
		try
		{
			if (_currentPage < _totalPages - 1 && !_paginationButtonsTemporarilyDisabled)
			{
				StartCoroutine(DisablePaginationButtonsTemporarily(1f));
				_currentPage++;
				DuckMarket.Logger.Info(string.Format("[DuckMarket] ▶ 下一页，当前页: {0}", _currentPage + 1));
				if (_isPurchaseOrderMode)
				{
					LoadPurchaseOrdersAsync().Forget();
				}
				else
				{
					LoadListingsAsync().Forget();
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 下一页失败: {0}", arg));
		}
	}

	private void AddFilterButtonsToSearchBar()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🎨 添加筛选按钮到搜索栏左侧...");
			if (_inspectorFilterDisplay == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ _inspectorFilterDisplay为空，无法复制筛选按钮");
				return;
			}
			if (_searchBar == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ _searchBar为空，无法添加筛选按钮");
				return;
			}
			if (_entriesScrollView == null)
			{
				Transform transform = _fadeGroup.transform.Find("Content/LeftLayout");
				if (transform != null)
				{
					_entriesScrollView = transform.Find("Entries Scroll View")?.gameObject;
					if (_entriesScrollView != null)
					{
						DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 保存商品列表ScrollView引用");
					}
				}
			}
			Transform transform2 = _searchBar.transform;
			DuckMarket.Logger.Verbose("[DuckMarket]   - 搜索栏容器: " + transform2.name);
			Transform transform3 = _inspectorFilterDisplay.transform;
			List<Transform> list = new List<Transform>();
			for (int i = 0; i < transform3.childCount; i++)
			{
				if (list.Count >= 2)
				{
					break;
				}
				Transform child = transform3.GetChild(i);
				if (child.gameObject.activeSelf && child.name.Contains("FilterEntry(Clone)"))
				{
					list.Add(child);
					DuckMarket.Logger.Verbose("[DuckMarket]   - 找到源按钮: " + child.name);
				}
			}
			if (list.Count < 2)
			{
				DuckMarket.Logger.Warning(string.Format("[DuckMarket]   - ⚠️ 只找到 {0} 个激活的筛选按钮", list.Count));
				return;
			}
			string[] array = new string[2]
			{
				LocalizationStrings.GetMarketFilterLabel(),
				LocalizationStrings.GetPurchaseFilterLabel()
			};
			List<GameObject> list2 = new List<GameObject>();
			for (int j = 0; j < list.Count; j++)
			{
				GameObject gameObject = UnityEngine.Object.Instantiate(list[j].gameObject, transform2, worldPositionStays: false);
				gameObject.name = "MarketFilterButton_" + array[j];
				list2.Add(gameObject);
				switch (j)
				{
				case 0:
					_marketButton = gameObject;
					break;
				case 1:
					_purchaseButton = gameObject;
					break;
				}
				gameObject.transform.SetSiblingIndex(j);
				gameObject.SetActive(value: true);
				RectTransform component = gameObject.GetComponent<RectTransform>();
				if (component != null)
				{
					component.anchorMin = new Vector2(0f, 0.5f);
					component.anchorMax = new Vector2(0f, 0.5f);
					component.pivot = new Vector2(0.5f, 0.5f);
					component.anchoredPosition = Vector2.zero;
					component.sizeDelta = new Vector2(100f, 50f);
				}
				LayoutElement layoutElement = gameObject.GetComponent<LayoutElement>();
				if (layoutElement == null)
				{
					layoutElement = gameObject.AddComponent<LayoutElement>();
				}
				layoutElement.preferredWidth = 100f;
				layoutElement.preferredHeight = 50f;
				layoutElement.minWidth = 120f;
				layoutElement.minHeight = 50f;
				layoutElement.flexibleWidth = 0f;
				layoutElement.flexibleHeight = 0f;
				layoutElement.ignoreLayout = false;
				InventoryFilterDisplayEntry component2 = gameObject.GetComponent<InventoryFilterDisplayEntry>();
				if (component2 != null)
				{
					Type typeFromHandle = typeof(InventoryFilterDisplayEntry);
					FieldInfo field = typeFromHandle.GetField("icon", BindingFlags.Instance | BindingFlags.NonPublic);
					if (field != null)
					{
						Image image = field.GetValue(component2) as Image;
						if (image != null)
						{
							image.enabled = false;
							DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 禁用icon图标的Image组件");
							GameObject gameObject2 = image.gameObject;
							Transform transform4 = gameObject2.transform.Find("ButtonText");
							if (transform4 == null)
							{
								GameObject obj = new GameObject("ButtonText", typeof(RectTransform));
								obj.transform.SetParent(gameObject2.transform, worldPositionStays: false);
								transform4 = obj.transform;
								DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 创建ButtonText子对象（带RectTransform）");
							}
							TextMeshProUGUI textMeshProUGUI = transform4.GetComponent<TextMeshProUGUI>();
							if (textMeshProUGUI == null)
							{
								textMeshProUGUI = transform4.gameObject.AddComponent<TextMeshProUGUI>();
								DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 添加TextMeshProUGUI组件");
							}
							textMeshProUGUI.text = array[j];
							textMeshProUGUI.fontSize = 24f;
							textMeshProUGUI.alignment = TextAlignmentOptions.Center;
							textMeshProUGUI.color = Color.white;
							textMeshProUGUI.fontStyle = FontStyles.Bold;
							textMeshProUGUI.enableAutoSizing = false;
							RectTransform component3 = transform4.GetComponent<RectTransform>();
							if (component3 != null)
							{
								component3.anchorMin = Vector2.zero;
								component3.anchorMax = Vector2.one;
								component3.offsetMin = Vector2.zero;
								component3.offsetMax = Vector2.zero;
								component3.sizeDelta = Vector2.zero;
								DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 配置RectTransform填充icon区域");
							}
							transform4.gameObject.SetActive(value: true);
							gameObject2.SetActive(value: true);
							DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 在按钮内部添加文字: " + array[j]);
						}
					}
					FieldInfo field2 = typeFromHandle.GetField("nameDisplay", BindingFlags.Instance | BindingFlags.NonPublic);
					if (field2 != null)
					{
						TextMeshProUGUI textMeshProUGUI2 = field2.GetValue(component2) as TextMeshProUGUI;
						if (textMeshProUGUI2 != null)
						{
							textMeshProUGUI2.gameObject.SetActive(value: false);
							DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 隐藏tooltip（nameDisplay）");
						}
					}
					component2.enabled = true;
				}
				Transform transform5 = gameObject.transform.Find("ButtonShape");
				if (transform5 != null)
				{
					transform5.gameObject.SetActive(value: true);
				}
				CanvasGroup component4 = gameObject.GetComponent<CanvasGroup>();
				if (component4 != null)
				{
					component4.alpha = 1f;
					component4.blocksRaycasts = true;
					component4.interactable = true;
				}
				if (gameObject.GetComponent<Button>() == null)
				{
					gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
					DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 添加Button组件");
				}
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 创建筛选按钮: " + array[j] + " (80px宽)");
			}
			SetupButtonClickHandlers(list2);
			SetButtonSelected(_marketButton, isSelected: true);
			SetButtonSelected(_purchaseButton, isSelected: false);
			if (_marketButton != null)
			{
				_marketButton.transform.SetSiblingIndex(0);
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 市场按钮设置为索引0（最左边）");
			}
			if (_purchaseButton != null)
			{
				_purchaseButton.transform.SetSiblingIndex(1);
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 收购按钮设置为索引1");
			}
			Transform transform6 = transform2.Find("SearchBar");
			if (transform6 != null)
			{
				transform6.SetSiblingIndex(2);
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 搜索框设置为索引2");
			}
			Transform transform7 = transform2.Find("搜索Button");
			if (transform7 != null)
			{
				transform7.SetSiblingIndex(3);
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 搜索按钮设置为索引3");
			}
			else
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 未找到搜索Button");
			}
			Transform transform8 = transform2.Find("刷新Button");
			if (transform8 != null)
			{
				transform8.SetSiblingIndex(4);
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 刷新按钮设置为索引4");
			}
			else
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 未找到刷新Button");
			}
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 筛选按钮已添加到搜索栏，顺序：市场 → 收购 → 搜索框 → 搜索 → 刷新 → (余额)");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 添加筛选按钮到搜索栏失败: {0}", arg));
		}
	}

	private void SetupButtonClickHandlers(List<GameObject> buttons)
	{
		for (int i = 0; i < buttons.Count; i++)
		{
			Button component = buttons[i].GetComponent<Button>();
			if (component != null)
			{
				component.onClick.RemoveAllListeners();
				component.interactable = true;
				component.enabled = true;
				int buttonIndex = i;
				component.onClick.AddListener(delegate
				{
					OnMarketFilterButtonClicked(buttonIndex);
				});
				DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - ✅ 设置按钮[{0}]({1})的点击事件", i, (i == 0) ? "市场" : "收购"));
			}
			else
			{
				DuckMarket.Logger.Warning(string.Format("[DuckMarket]   - ⚠️ 按钮[{0}]没有Button组件", i));
			}
		}
	}

	private void OnMarketFilterButtonClicked(int buttonIndex)
	{
		DuckMarket.Logger.Verbose(string.Format("[DuckMarket] 🔘 筛选按钮点击: {0} ({1})", buttonIndex, (buttonIndex == 0) ? "市场" : "收购"));
		SetButtonSelected(_marketButton, buttonIndex == 0);
		SetButtonSelected(_purchaseButton, buttonIndex == 1);
		switch (buttonIndex)
		{
		case 0:
			ShowMarketListings();
			break;
		case 1:
			ShowPurchaseListings();
			break;
		}
	}

	private void SetButtonSelected(GameObject button, bool isSelected)
	{
		if (button == null)
		{
			return;
		}
		try
		{
			InventoryFilterDisplayEntry component = button.GetComponent<InventoryFilterDisplayEntry>();
			if (!(component != null))
			{
				return;
			}
			FieldInfo field = typeof(InventoryFilterDisplayEntry).GetField("selectedIndicator", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field != null)
			{
				GameObject gameObject = field.GetValue(component) as GameObject;
				if (gameObject != null)
				{
					gameObject.SetActive(isSelected);
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - 设置按钮选中状态: {0} = {1}", button.name, isSelected));
				}
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 设置按钮选中状态失败: {0}", arg));
		}
	}

	private void ShowMarketListings()
	{
		DuckMarket.Logger.Verbose("[DuckMarket] 📦 切换到：市场商品列表");
		try
		{
			_isPurchaseOrderMode = false;
			if (_entriesScrollView != null)
			{
				_entriesScrollView.SetActive(value: true);
			}
			if (_purchasePlaceholder != null)
			{
				_purchasePlaceholder.SetActive(value: false);
			}
			if (_paginationContainer != null)
			{
				_paginationContainer.SetActive(value: true);
			}
			_currentPage = 0;
			if (_isMyListingsMode)
			{
				DuckMarket.Logger.Info("[DuckMarket] 🔄 切换到出售tab，加载我的出售挂单");
				LoadListingsAsync().Forget();
			}
			else
			{
				LoadListingsAsync().Forget();
			}
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 正在加载市场商品列表...");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 显示市场列表失败: {0}", arg));
		}
	}

	private void ShowPurchaseListings()
	{
		DuckMarket.Logger.Verbose("[DuckMarket] 📦 切换到：求购订单列表");
		try
		{
			_isPurchaseOrderMode = true;
			if (_entriesScrollView != null)
			{
				_entriesScrollView.SetActive(value: true);
			}
			if (_purchasePlaceholder != null)
			{
				_purchasePlaceholder.SetActive(value: false);
			}
			if (_paginationContainer != null)
			{
				_paginationContainer.SetActive(value: true);
			}
			_currentPage = 0;
			if (_isMyListingsMode)
			{
				DuckMarket.Logger.Info("[DuckMarket] 🔄 切换到求购tab，加载我的求购挂单");
				LoadPurchaseOrdersAsync().Forget();
			}
			else
			{
				LoadPurchaseOrdersAsync().Forget();
			}
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 正在加载求购订单列表...");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 显示求购订单列表失败: {0}", arg));
		}
	}

	private void CreatePurchasePlaceholder()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🎨 创建收购占位符...");
			Transform transform = _fadeGroup.transform.Find("Content/LeftLayout");
			if (transform == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 未找到LeftLayout");
				return;
			}
			_purchasePlaceholder = new GameObject("PurchasePlaceholder", typeof(RectTransform));
			_purchasePlaceholder.transform.SetParent(transform, worldPositionStays: false);
			RectTransform component = _purchasePlaceholder.GetComponent<RectTransform>();
			component.anchorMin = new Vector2(0f, 0f);
			component.anchorMax = new Vector2(1f, 1f);
			component.offsetMin = Vector2.zero;
			component.offsetMax = Vector2.zero;
			component.sizeDelta = Vector2.zero;
			_purchasePlaceholder.AddComponent<LayoutElement>().flexibleHeight = 1f;
			GameObject obj = new GameObject("Text", typeof(RectTransform));
			obj.transform.SetParent(_purchasePlaceholder.transform, worldPositionStays: false);
			RectTransform component2 = obj.GetComponent<RectTransform>();
			component2.anchorMin = Vector2.zero;
			component2.anchorMax = Vector2.one;
			component2.offsetMin = Vector2.zero;
			component2.offsetMax = Vector2.zero;
			TextMeshProUGUI textMeshProUGUI = obj.AddComponent<TextMeshProUGUI>();
			textMeshProUGUI.text = LocalizationStrings.GetPurchasePlaceholder();
			textMeshProUGUI.fontSize = 36f;
			textMeshProUGUI.alignment = TextAlignmentOptions.Center;
			textMeshProUGUI.color = new Color(0.7f, 0.7f, 0.7f);
			textMeshProUGUI.fontStyle = FontStyles.Bold;
			Transform transform2 = transform.Find("Entries Scroll View");
			if (transform2 != null)
			{
				int siblingIndex = transform2.GetSiblingIndex();
				_purchasePlaceholder.transform.SetSiblingIndex(siblingIndex);
			}
			_purchasePlaceholder.SetActive(value: false);
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 收购占位符创建完成");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 创建收购占位符失败: {0}", arg));
		}
	}

	private void ApplyFilters()
	{
		try
		{
			DuckMarket.Logger.Info(string.Format("[DuckMarket] 应用筛选: 搜索='{0}', Tags={1}", _currentSearchText, _selectedTags.Count));
			_filteredListings = _listings.Where(delegate(Listing l)
			{
				if (!string.IsNullOrEmpty(_currentSearchText) && !l.item_name.ToLower().Contains(_currentSearchText.ToLower()))
				{
					return false;
				}
				if (_selectedTags.Count > 0)
				{
					Item item = CreateItemFromListingAsync(l).GetAwaiter().GetResult();
					if (!(item != null))
					{
						return false;
					}
					bool hasAnySelectedTag = _selectedTags.Any((Tag tag) => item.Tags.Contains(tag));
					UnityEngine.Object.Destroy(item.gameObject);
					if (!hasAnySelectedTag)
					{
						return false;
					}
				}
				return true;
			}).ToList();
			DuckMarket.Logger.Verbose(string.Format("[DuckMarket] ✅ 筛选完成: {0}/{1} 商品", _filteredListings.Count, _listings.Count));
			RefreshEntriesWithFiltered();
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 应用筛选失败: {0}", arg));
		}
	}

	private void RefreshEntriesWithFiltered()
	{
		try
		{
			ClearAllEntries();
			if (_filteredListings.Count == 0)
			{
				if (_noEntryIndicator != null)
				{
					_noEntryIndicator.SetActive(value: true);
				}
				DuckMarket.Logger.Info("[DuckMarket]   - 筛选结果为空");
			}
			else
			{
				if (_noEntryIndicator != null)
				{
					_noEntryIndicator.SetActive(value: false);
				}
				RefreshEntriesAsyncWithFiltered().Forget();
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 刷新筛选结果失败: {0}", arg));
		}
	}

	private async UniTaskVoid RefreshEntriesAsyncWithFiltered()
	{
		try
		{
			for (int i = 0; i < _filteredListings.Count; i++)
			{
				Listing listing = _filteredListings[i];
				NoteIndexView_Entry noteIndexView_Entry = _entryPool.Get();
				SetupEntry(noteIndexView_Entry, listing, i + 1);
				_activeEntries.Add(noteIndexView_Entry);
				if ((i + 1) % 3 == 0)
				{
					await UniTask.Yield();
				}
			}
			DuckMarket.Logger.Verbose(string.Format("[DuckMarket] ✅ 创建了 {0} 个筛选Entry", _activeEntries.Count));
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 异步加载筛选Entry失败: {0}", arg));
		}
	}

	private void OnRefreshButtonClicked()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🔄 刷新商品按钮被点击");
			if (_searchBar != null)
			{
				StartCoroutine(DisableButtonTemporarily(_searchBar._searchButton, 1f));
				StartCoroutine(DisableButtonTemporarily(_searchBar._refreshButton, 1f));
			}
			if (_myListingsButton != null)
			{
				StartCoroutine(DisableButtonTemporarily(_myListingsButton, 1f));
			}
			_currentPage = 0;
			_currentSearchText = "";
			if (_searchBar != null)
			{
				_searchBar.SetSearchText("");
			}
			_isMyListingsMode = false;
			UpdateMyListingsButtonState();
			_filterItemTypeId = null;
			_filterSortBy = "created_at";
			if (_isPurchaseOrderMode)
			{
				DuckMarket.Logger.Verbose("[DuckMarket] 🔄 刷新求购订单列表");
				LoadPurchaseOrdersAsync().Forget();
			}
			else
			{
				DuckMarket.Logger.Verbose("[DuckMarket] 🔄 刷新商品列表");
				LoadListingsAsync().Forget();
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 刷新商品失败: {0}", arg));
		}
	}

	private void OnSearchTextChanged(string searchText)
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🔍 搜索文本变化: '" + searchText + "'");
			_currentSearchText = searchText;
			if (_inspectorSearchBar != null && _inspectorSearchBar.SearchText != searchText)
			{
				_inspectorSearchBar.SetSearchText(searchText);
			}
			ApplyFilters();
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 搜索文本变化处理失败: {0}", arg));
		}
	}

	private void OnSearchButtonClicked()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🔍 搜索按钮点击，当前搜索文本: '" + _currentSearchText + "'");
			if (_searchBar != null)
			{
				StartCoroutine(DisableButtonTemporarily(_searchBar._searchButton, 1f));
				StartCoroutine(DisableButtonTemporarily(_searchBar._refreshButton, 1f));
			}
			_currentPage = 0;
			if (_isPurchaseOrderMode)
			{
				DuckMarket.Logger.Verbose("[DuckMarket] 🔍 搜索求购订单");
				LoadPurchaseOrdersAsync().Forget();
			}
			else
			{
				DuckMarket.Logger.Verbose("[DuckMarket] 🔍 搜索商品");
				LoadListingsAsync().Forget();
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 搜索按钮点击处理失败: {0}", arg));
		}
	}

	private void InitializeSearchBar()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🔍 初始化搜索框...");
			Transform transform = _clonedViewRoot.transform.Find("Content");
			if (transform == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ Content为空，无法创建搜索框");
				return;
			}
			Transform transform2 = transform.Find("LeftLayout");
			if (transform2 == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ LeftLayout为空，无法创建搜索框");
				return;
			}
			TextMeshProUGUI templateText = null;
			TextMeshProUGUI[] componentsInChildren = _clonedViewRoot.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
			if (componentsInChildren.Length != 0)
			{
				templateText = componentsInChildren[0];
			}
			Button button = null;
			try
			{
				InventoryView inventoryView = UnityEngine.Object.FindObjectOfType<InventoryView>(includeInactive: true);
				if (inventoryView != null)
				{
					FieldInfo field = typeof(InventoryView).GetField("inventoryDisplay", BindingFlags.Instance | BindingFlags.NonPublic);
					if (field != null)
					{
						InventoryDisplay inventoryDisplay = field.GetValue(inventoryView) as InventoryDisplay;
						if (inventoryDisplay != null)
						{
							FieldInfo field2 = typeof(InventoryDisplay).GetField("sortButton", BindingFlags.Instance | BindingFlags.NonPublic);
							if (field2 != null)
							{
								button = field2.GetValue(inventoryDisplay) as Button;
								if (button != null)
								{
									DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 找到模板按钮: sortButton");
								}
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 获取模板按钮失败: " + ex.Message);
			}
			_searchBar = GameStyleSearchBar.Create(transform2, templateText, button, LocalizationStrings.GetSearchItemNamePlaceholder(), 50f, -60f);
			if (_searchBar != null)
			{
				_searchBar.transform.SetAsFirstSibling();
				LayoutElement layoutElement = _searchBar.gameObject.GetComponent<LayoutElement>();
				if (layoutElement == null)
				{
					layoutElement = _searchBar.gameObject.AddComponent<LayoutElement>();
				}
				layoutElement.preferredHeight = 50f;
				layoutElement.flexibleWidth = 1f;
				ContentSizeFitter component = _searchBar.gameObject.GetComponent<ContentSizeFitter>();
				if (component != null)
				{
					component.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
					DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 禁用ContentSizeFitter水平约束，容器宽度填充整个LeftLayout");
				}
				LayoutElement layoutElement2 = layoutElement;
				if (layoutElement2 != null)
				{
					layoutElement2.preferredWidth = -1f;
					layoutElement2.minWidth = -1f;
					DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 移除Container的preferredWidth/minWidth，使用flexibleWidth填充");
				}
				Transform transform3 = _searchBar.transform.Find("SearchBar");
				if (transform3 != null)
				{
					LayoutElement layoutElement3 = transform3.GetComponent<LayoutElement>();
					if (layoutElement3 == null)
					{
						layoutElement3 = transform3.gameObject.AddComponent<LayoutElement>();
					}
					layoutElement3.flexibleWidth = 1f;
					layoutElement3.preferredWidth = -1f;
					DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ SearchBar输入框使用flexibleWidth填充剩余空间");
				}
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 搜索框使用VerticalLayoutGroup布局");
				CanvasGroup canvasGroup = _searchBar.gameObject.GetComponent<CanvasGroup>();
				if (canvasGroup == null)
				{
					canvasGroup = _searchBar.gameObject.AddComponent<CanvasGroup>();
				}
				canvasGroup.alpha = 1f;
				canvasGroup.interactable = true;
				canvasGroup.blocksRaycasts = true;
				_searchBar.OnSearchTextChanged += OnSearchTextChanged;
				_searchBar.OnSearchButtonClicked += OnSearchButtonClicked;
				_searchBar.OnRefreshButtonClicked += OnRefreshButtonClicked;
				DuckMarket.Logger.Verbose("[DuckMarket] ✅ 搜索框初始化成功");
				DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - 搜索框位置: {0}", _searchBar.transform.position));
				DuckMarket.Logger.Info(string.Format("[DuckMarket]   - 搜索框localPosition: {0}", _searchBar.transform.localPosition));
				DuckMarket.Logger.Info(string.Format("[DuckMarket]   - 搜索框anchoredPosition: {0}", _searchBar.GetComponent<RectTransform>().anchoredPosition));
				DuckMarket.Logger.Info(string.Format("[DuckMarket]   - 搜索框sizeDelta: {0}", _searchBar.GetComponent<RectTransform>().sizeDelta));
				DuckMarket.Logger.Info(string.Format("[DuckMarket]   - 搜索框pivot: {0}", _searchBar.GetComponent<RectTransform>().pivot));
				DuckMarket.Logger.Verbose("[DuckMarket]   - 搜索框父对象: " + _searchBar.transform.parent.name);
				DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - 搜索框SiblingIndex: {0}", _searchBar.transform.GetSiblingIndex()));
				DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - LeftLayout子对象数量: {0}", transform2.childCount));
				VerticalLayoutGroup component2 = transform2.GetComponent<VerticalLayoutGroup>();
				if (component2 != null)
				{
					DuckMarket.Logger.Verbose("[DuckMarket]   - LeftLayout有VerticalLayoutGroup:");
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - padding: L={0}, R={1}, T={2}, B={3}", component2.padding.left, component2.padding.right, component2.padding.top, component2.padding.bottom));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - spacing: {0}", component2.spacing));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - childControlWidth: {0}", component2.childControlWidth));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - childControlHeight: {0}", component2.childControlHeight));
				}
				else
				{
					DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ LeftLayout没有VerticalLayoutGroup！");
				}
				LayoutElement component3 = _searchBar.GetComponent<LayoutElement>();
				if (component3 != null)
				{
					DuckMarket.Logger.Info("[DuckMarket]   - 搜索框有LayoutElement:");
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - preferredHeight: {0}", component3.preferredHeight));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]     - flexibleWidth: {0}", component3.flexibleWidth));
				}
				else
				{
					DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 搜索框没有LayoutElement！");
				}
				DuckMarket.Logger.Verbose("[DuckMarket]   - LeftLayout子对象列表:");
				for (int i = 0; i < transform2.childCount; i++)
				{
					Transform child = transform2.GetChild(i);
					RectTransform component4 = child.GetComponent<RectTransform>();
					DuckMarket.Logger.Info(string.Format("[DuckMarket]     [{0}] {1} - active:{2}, pos:{3}, size:{4}", i, child.name, child.gameObject.activeSelf, component4.anchoredPosition, component4.sizeDelta));
				}
			}
			else
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 搜索框创建失败");
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 初始化搜索框失败: {0}", arg));
		}
	}

	private void InitializeMyListingsButton()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 📦 初始化'我的商品'按钮...");
			if (_searchBar == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 搜索框为空，无法创建'我的商品'按钮");
				return;
			}
			if (_searchBar._searchButton == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 搜索按钮为空，无法创建'我的商品'按钮");
				return;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(_searchBar._searchButton.gameObject, _searchBar.transform);
			gameObject.name = "MyListingsButton";
			gameObject.SetActive(value: false);
			_myListingsButton = gameObject.GetComponent<Button>();
			if (_myListingsButton == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 克隆的'我的商品'按钮没有Button组件");
				return;
			}
			MonoBehaviour[] components = gameObject.GetComponents<MonoBehaviour>();
			foreach (MonoBehaviour monoBehaviour in components)
			{
				if (!(monoBehaviour == null))
				{
					string componentTypeName = monoBehaviour.GetType().Name;
					if (componentTypeName == "ViewsProxy" || componentTypeName == "PointerDownUpEvents" || componentTypeName == "SizeDeltaToggle")
					{
						DuckMarket.Logger.Verbose("[DuckMarket]   - 删除组件: " + componentTypeName);
						UnityEngine.Object.Destroy(monoBehaviour);
					}
				}
			}
			Component[] array = (from c in gameObject.GetComponentsInChildren<Component>(includeInactive: true)
				where c != null && c.GetType().Name == "TextLocalizor"
				select c).ToArray();
			DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - 🔍 找到 {0} 个TextLocalizor组件", array.Length));
			Component[] array2 = array;
			foreach (Component component in array2)
			{
				DuckMarket.Logger.Verbose("[DuckMarket]     - 删除TextLocalizor: " + component.gameObject.name);
				UnityEngine.Object.Destroy(component);
			}
			_myListingsButton.onClick.RemoveAllListeners();
			_myListingsButton.onClick.AddListener(OnMyListingsButtonClicked);
			TextMeshProUGUI[] componentsInChildren = gameObject.GetComponentsInChildren<TextMeshProUGUI>(includeInactive: true);
			DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - 🔍 按钮包含 {0} 个TextMeshProUGUI组件", componentsInChildren.Length));
			TextMeshProUGUI[] array3 = componentsInChildren;
			foreach (TextMeshProUGUI textMeshProUGUI in array3)
			{
				DuckMarket.Logger.Verbose("[DuckMarket]     - 更新前: " + textMeshProUGUI.gameObject.name + " = '" + textMeshProUGUI.text + "'");
				textMeshProUGUI.text = LocalizationStrings.GetMyListingsButtonLabel();
				DuckMarket.Logger.Verbose("[DuckMarket]     - 更新后: " + textMeshProUGUI.gameObject.name + " = '" + textMeshProUGUI.text + "'");
			}
			RectTransform component2 = gameObject.GetComponent<RectTransform>();
			if (component2 != null)
			{
				component2.sizeDelta = new Vector2(180f, 50f);
			}
			LayoutElement component3 = gameObject.GetComponent<LayoutElement>();
			if (component3 != null)
			{
				component3.preferredWidth = 180f;
				component3.flexibleWidth = -1f;
			}
			gameObject.transform.SetAsLastSibling();
			gameObject.SetActive(value: true);
			UpdateMyListingsButtonState();
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ '我的商品'按钮初始化成功");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 初始化'我的商品'按钮失败: {0}", arg));
		}
	}

	private void OnMyListingsButtonClicked()
	{
		try
		{
			DuckMarket.Logger.Info(string.Format("[DuckMarket] 📦 '我的挂单'按钮点击，当前模式: {0}", _isMyListingsMode));
			_isMyListingsMode = !_isMyListingsMode;
			_filterItemTypeId = null;
			_filterItemName = null;
			UpdateMyListingsButtonState();
			if (_myListingsButton != null)
			{
				StartCoroutine(DisableButtonTemporarily(_myListingsButton, 1f));
			}
			_currentPage = 0;
			if (_isPurchaseOrderMode)
			{
				DuckMarket.Logger.Info("[DuckMarket] 🔄 重新加载求购挂单，模式: " + (_isMyListingsMode ? "我的挂单" : "所有挂单"));
				LoadPurchaseOrdersAsync().Forget();
			}
			else
			{
				DuckMarket.Logger.Info("[DuckMarket] 🔄 重新加载出售挂单，模式: " + (_isMyListingsMode ? "我的挂单" : "所有挂单"));
				LoadListingsAsync().Forget();
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ '我的挂单'按钮点击处理失败: {0}", arg));
		}
	}

	private void UpdateMyListingsButtonState()
	{
		if (_myListingsButton == null)
		{
			return;
		}
		try
		{
			Image component = _myListingsButton.GetComponent<Image>();
			if (component != null)
			{
				if (_isMyListingsMode)
				{
					component.color = new Color(0.3f, 0.6f, 1f, 1f);
				}
				else
				{
					component.color = Color.white;
				}
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 更新'我的商品'按钮状态: " + (_isMyListingsMode ? "选中" : "未选中"));
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 更新'我的商品'按钮状态失败: {0}", arg));
		}
	}
}

