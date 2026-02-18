using DuckMarket.Core;
using DuckMarket.Services;
using Duckov.UI;
using Duckov.UI.Animations;
using ItemStatsSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckMarket.UI;

public class MarketItemOperationMenu : MonoBehaviour
{
	private static MarketItemOperationMenu _instance;

	private RectTransform _rectTransform;

	private RectTransform _contentRectTransform;

	private FadeGroup _fadeGroup;

	private ItemDisplay _targetDisplay;

	private Item _displayingItem;

	private Image _icon;

	private TextMeshProUGUI _nameText;

	private TextMeshProUGUI _weightText;

	private Button _listForSaleButton;

	private Button _filterButton;

	public static MarketItemOperationMenu Instance
	{
		get
		{
			if (_instance == null && ItemOperationMenu.Instance != null)
			{
				_instance = CreateFrom(ItemOperationMenu.Instance);
			}
			return _instance;
		}
	}

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
		{
			Hide();
		}
	}

	private void OnDestroy()
	{
		if (_instance == this)
		{
			_instance = null;
		}
	}

	public static MarketItemOperationMenu CreateFrom(ItemOperationMenu originalMenu)
	{
		if (originalMenu == null)
		{
			Logger.Error("[MarketItemOperationMenu] ❌ 原始菜单为空，无法克隆");
			return null;
		}

		GameObject clonedMenu = Instantiate(originalMenu.gameObject, originalMenu.transform.parent);
		clonedMenu.name = "MarketItemOperationMenu";
		Destroy(clonedMenu.GetComponent<ItemOperationMenu>());

		MarketItemOperationMenu marketMenu = clonedMenu.AddComponent<MarketItemOperationMenu>();
		marketMenu.Initialize();
		Logger.Info("[MarketItemOperationMenu] ✅ 成功克隆市场专用菜单");
		return marketMenu;
	}

	private void Initialize()
	{
		_instance = this;
		_fadeGroup = GetComponent<FadeGroup>();
		_rectTransform = GetComponent<RectTransform>();
		_icon = transform.Find("Icon")?.GetComponent<Image>();
		_nameText = transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
		_weightText = transform.Find("Weight")?.GetComponent<TextMeshProUGUI>();
		_contentRectTransform = transform.Find("Content")?.GetComponent<RectTransform>();

		Button useButton = FindButton("Content/btn_Use");
		Button splitButton = FindButton("Content/btn_Split");
		Button dumpButton = FindButton("Content/btn_Dump");
		Button equipButton = FindButton("Content/btn_Equip");
		Button modifyButton = FindButton("Content/btn_Modify");
		Button unloadButton = FindButton("Content/btn_Unload");
		Button wishlistButton = FindButton("Content/btn_Wishlist");

		Logger.Info(string.Format("[MarketItemOperationMenu] 找到按钮: Use={0}, Split={1}, Dump={2}", useButton != null, splitButton != null, dumpButton != null));
		HideButton(useButton);
		HideButton(splitButton);
		HideButton(dumpButton);
		HideButton(equipButton);
		HideButton(modifyButton);
		HideButton(unloadButton);
		HideButton(wishlistButton);

		Button templateButton = useButton ?? wishlistButton ?? dumpButton;
		if (templateButton == null || _contentRectTransform == null)
		{
			Logger.Warning("[MarketItemOperationMenu] ⚠️ 无法找到按钮模板或Content容器");
			return;
		}

		_listForSaleButton = Instantiate(templateButton, _contentRectTransform);
		_listForSaleButton.name = "btn_MarketListForSale";
		_listForSaleButton.gameObject.SetActive(true);
		SetButtonText(_listForSaleButton, LocalizationStrings.GetListButtonLabel());
		_listForSaleButton.onClick.RemoveAllListeners();
		_listForSaleButton.onClick.AddListener(OnListForSaleClicked);

		_filterButton = Instantiate(templateButton, _contentRectTransform);
		_filterButton.name = "btn_MarketFilter";
		_filterButton.gameObject.SetActive(true);
		SetButtonText(_filterButton, LocalizationManager.GetText("menu.filter", "筛选"));
		_filterButton.onClick.RemoveAllListeners();
		_filterButton.onClick.AddListener(OnFilterClicked);

		Logger.Info("[MarketItemOperationMenu] ✅ 初始化完成");
	}

	private Button FindButton(string path)
	{
		return transform.Find(path)?.GetComponent<Button>();
	}

	private static void HideButton(Button button)
	{
		if (button != null)
		{
			button.gameObject.SetActive(false);
		}
	}

	public void Show(ItemDisplay targetDisplay)
	{
		if (targetDisplay == null)
		{
			Logger.Warning("[MarketItemOperationMenu] ⚠️ targetDisplay is null");
			return;
		}

		_targetDisplay = targetDisplay;
		_displayingItem = targetDisplay.Target;
		if (_displayingItem == null)
		{
			Logger.Warning("[MarketItemOperationMenu] ⚠️ displayingItem is null");
			return;
		}

		if (_icon != null && _displayingItem.Icon != null)
		{
			_icon.sprite = _displayingItem.Icon;
			_icon.enabled = true;
		}
		if (_nameText != null)
		{
			_nameText.text = _displayingItem.DisplayName;
		}
		if (_weightText != null)
		{
			_weightText.text = string.Empty;
		}
		if (_listForSaleButton != null)
		{
			int itemCount = _displayingItem.Stackable ? _displayingItem.StackCount : 1;
			bool canList = itemCount > 0;
			_listForSaleButton.gameObject.SetActive(canList);
			Logger.Verbose(string.Format("[MarketItemOperationMenu] 物品数量: {0}, 显示上架按钮: {1}", itemCount, canList));
		}

		RefreshPosition();
		if (_fadeGroup != null)
		{
			_fadeGroup.Show();
		}
		else
		{
			gameObject.SetActive(true);
		}

		Logger.Verbose("[MarketItemOperationMenu] 显示菜单: " + _displayingItem.DisplayName);
	}

	public void Hide()
	{
		if (_fadeGroup != null)
		{
			_fadeGroup.Hide();
		}
		else
		{
			gameObject.SetActive(false);
		}
	}

	private void RefreshPosition()
	{
		if (_rectTransform == null)
		{
			Logger.Warning("[MarketItemOperationMenu] ⚠️ RectTransform is null");
			return;
		}

		Canvas canvas = GetComponentInParent<Canvas>();
		if (canvas == null || _rectTransform.parent is not RectTransform parentRect)
		{
			Logger.Warning("[MarketItemOperationMenu] ⚠️ Cannot find Canvas or parent rect");
			return;
		}

		Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
		RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, Input.mousePosition, eventCamera, out Vector2 localPoint);
		_rectTransform.anchoredPosition = localPoint;
		Logger.Verbose(string.Format("[MarketItemOperationMenu] 位置: {0}, 鼠标: {1}", localPoint, Input.mousePosition));
	}

	private void OnListForSaleClicked()
	{
		Hide();
		if (_displayingItem == null)
		{
			Logger.Warning("[MarketItemOperationMenu] ⚠️ displayingItem is null");
			return;
		}

		LootView source = FindObjectOfType<LootView>();
		ListingCreationPanel.Show(_displayingItem, source);
		Logger.Info("[MarketItemOperationMenu] 打开上架面板: " + _displayingItem.DisplayName);
	}

	private void OnFilterClicked()
	{
		Hide();
		NotificationService.ShowNotification(LocalizationManager.GetText("menu.filter_coming_soon", "筛选功能即将上线"), playSound: false, NotificationStyleCustomizer.NotificationType.Info);
	}

	private static void SetButtonText(Button button, string buttonLabel)
	{
		if (button == null)
		{
			return;
		}

		TextMeshProUGUI textMesh = button.GetComponentInChildren<TextMeshProUGUI>();
		if (textMesh != null)
		{
			textMesh.text = buttonLabel;
			return;
		}

		Text legacyText = button.GetComponentInChildren<Text>();
		if (legacyText != null)
		{
			legacyText.text = buttonLabel;
		}
	}
}
