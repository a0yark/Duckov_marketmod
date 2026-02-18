using System;
using System.Linq;
using DuckMarket.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DuckMarket.UI;

public class GameStyleSearchBar : MonoBehaviour
{
	public Button _searchButton;

	public Button _refreshButton;

	private TMP_InputField _searchInput;

	public GameObject SearchBarContainer { get; private set; }

	public string SearchText => _searchInput != null ? _searchInput.text : string.Empty;

	public event Action<string> OnSearchTextChanged;

	public event Action OnSearchButtonClicked;

	public event Action OnRefreshButtonClicked;

	private void Update()
	{
		if (_searchInput == null || !_searchInput.isFocused || !Input.GetMouseButtonDown(0))
		{
			return;
		}

		if (SearchBarContainer == null)
		{
			return;
		}

		RectTransform containerRect = SearchBarContainer.GetComponent<RectTransform>();
		if (containerRect != null && !RectTransformUtility.RectangleContainsScreenPoint(containerRect, Input.mousePosition, null))
		{
			_searchInput.DeactivateInputField(false);
		}
	}

	private void OnDestroy()
	{
		if (_searchInput == null)
		{
			return;
		}

		_searchInput.onValueChanged.RemoveListener(OnInputValueChanged);
		_searchInput.onSelect.RemoveListener(OnInputFieldFocused);
		_searchInput.onDeselect.RemoveListener(OnInputFieldUnfocused);
	}

	public void SetSearchText(string queryText)
	{
		if (_searchInput != null)
		{
			_searchInput.SetTextWithoutNotify(queryText);
		}
	}

	public void UpdatePlaceholder(string newPlaceholder)
	{
		try
		{
			if (_searchInput?.placeholder is TextMeshProUGUI placeholderText)
			{
				placeholderText.text = newPlaceholder;
				Logger.Verbose("[GameStyleSearchBar] ✅ 更新占位符: " + newPlaceholder);
			}
		}
		catch (Exception exception)
		{
			Logger.Error(string.Format("[GameStyleSearchBar] ❌ 更新占位符失败: {0}", exception));
		}
	}

	public static GameStyleSearchBar Create(Transform parent, TextMeshProUGUI templateText, Button templateButton = null, string placeholder = null, float height = 50f, float yOffset = 0f, bool includeButtons = true)
	{
		try
		{
			GameObject container = new GameObject("DuckMarketSearchBarContainer");
			container.transform.SetParent(parent, false);

			GameStyleSearchBar searchBar = container.AddComponent<GameStyleSearchBar>();
			searchBar.SearchBarContainer = container;

			RectTransform containerRect = container.AddComponent<RectTransform>();
			containerRect.anchorMin = new Vector2(0f, 1f);
			containerRect.anchorMax = new Vector2(0f, 1f);
			containerRect.pivot = new Vector2(0f, 1f);
			containerRect.anchoredPosition = new Vector2(0f, yOffset);
			containerRect.sizeDelta = new Vector2(0f, height);

			HorizontalLayoutGroup layoutGroup = container.AddComponent<HorizontalLayoutGroup>();
			layoutGroup.childControlWidth = false;
			layoutGroup.childControlHeight = false;
			layoutGroup.childForceExpandWidth = false;
			layoutGroup.childForceExpandHeight = false;
			layoutGroup.spacing = 10f;
			layoutGroup.padding = new RectOffset(0, 0, 0, 0);

			ContentSizeFitter sizeFitter = container.AddComponent<ContentSizeFitter>();
			sizeFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
			sizeFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
			container.AddComponent<LayoutElement>().preferredHeight = height;

			BuildInputArea(searchBar, container.transform, templateText, placeholder, height);
			RegisterInputEvents(searchBar);

			if (includeButtons)
			{
				searchBar._searchButton = CreateSearchButton(container.transform, templateButton, templateText, height, LocalizationStrings.GetSearchButtonLabel());
				if (searchBar._searchButton != null)
				{
					searchBar._searchButton.onClick.AddListener(() => searchBar.OnSearchButtonClicked?.Invoke());
				}

				searchBar._refreshButton = CreateSearchButton(container.transform, templateButton, templateText, height, LocalizationStrings.GetRefreshButtonLabel());
				if (searchBar._refreshButton != null)
				{
					searchBar._refreshButton.onClick.AddListener(() => searchBar.OnRefreshButtonClicked?.Invoke());
				}
			}

			Logger.Verbose(string.Format("[GameStyleSearchBar] ✅ 搜索框创建成功 (高度: {0}px, Y偏移: {1}px, 字符限制: 24)", height, yOffset));
			return searchBar;
		}
		catch (Exception exception)
		{
			Logger.Error(string.Format("[GameStyleSearchBar] ❌ 创建搜索框失败: {0}", exception));
			return null;
		}
	}

	private static void BuildInputArea(GameStyleSearchBar searchBar, Transform parent, TextMeshProUGUI templateText, string placeholder, float height)
	{
		GameObject searchBarObject = new GameObject("SearchBar");
		searchBarObject.transform.SetParent(parent, false);
		searchBarObject.AddComponent<RectTransform>().sizeDelta = new Vector2(350f, height);

		Image searchBarBackground = searchBarObject.AddComponent<Image>();
		searchBarBackground.color = new Color(0f, 0f, 0f, 0.537f);
		searchBarBackground.type = Image.Type.Sliced;

		Sprite rect16Sprite = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(sprite => sprite.name == "Rect16");
		if (rect16Sprite != null)
		{
			searchBarBackground.sprite = rect16Sprite;
			Logger.Verbose("[GameStyleSearchBar] ✅ 找到Rect16 Sprite");
		}
		else
		{
			Logger.Warning("[GameStyleSearchBar] ⚠️ 未找到Rect16 Sprite，使用纯色背景");
		}

		LayoutElement inputLayout = searchBarObject.AddComponent<LayoutElement>();
		inputLayout.preferredWidth = 350f;
		inputLayout.preferredHeight = height;

		searchBar._searchInput = searchBarObject.AddComponent<TMP_InputField>();
		searchBar._searchInput.characterLimit = 24;

		GameObject textArea = new GameObject("Text Area");
		textArea.transform.SetParent(searchBarObject.transform, false);

		RectTransform textViewport = textArea.AddComponent<RectTransform>();
		textViewport.anchorMin = Vector2.zero;
		textViewport.anchorMax = Vector2.one;
		textViewport.offsetMin = new Vector2(16f, 8f);
		textViewport.offsetMax = new Vector2(-16f, -8f);
		textArea.AddComponent<RectMask2D>();

		TextMeshProUGUI inputText = CreateTextComponent(textArea.transform, "Text", string.Empty, templateText);
		TextMeshProUGUI placeholderText = CreateTextComponent(textArea.transform, "Placeholder", placeholder ?? LocalizationStrings.GetSearchPlaceholder(), templateText);
		placeholderText.color = new Color(1f, 1f, 1f, 0.3f);

		searchBar._searchInput.textViewport = textViewport;
		searchBar._searchInput.textComponent = inputText;
		searchBar._searchInput.placeholder = placeholderText;
		searchBar._searchInput.caretWidth = 2;
		searchBar._searchInput.caretColor = Color.white;
		searchBar._searchInput.customCaretColor = true;
		searchBar._searchInput.caretBlinkRate = 0.85f;

		Logger.Verbose("[GameStyleSearchBar]   - ✅ 配置输入框光标");
	}

	private static void RegisterInputEvents(GameStyleSearchBar searchBar)
	{
		searchBar._searchInput.onValueChanged.AddListener(searchBar.OnInputValueChanged);
		searchBar._searchInput.onSelect.AddListener(searchBar.OnInputFieldFocused);
		searchBar._searchInput.onDeselect.AddListener(searchBar.OnInputFieldUnfocused);
	}

	private static GameObject CloneFormulaRegisterButton()
	{
		try
		{
			GameObject formulaRegisterView = UnityEngine.Object.FindObjectsOfType<GameObject>(true).FirstOrDefault(go => go.name == "FormulaRegisterView");
			if (formulaRegisterView == null)
			{
				Logger.Warning("[GameStyleSearchBar] ⚠️ 未找到FormulaRegisterView，使用默认按钮样式");
				return null;
			}

			Transform buttonTemplate = formulaRegisterView.transform.Find("Content/BtnContainer_1/btn open formula index");
			if (buttonTemplate == null)
			{
				Logger.Warning("[GameStyleSearchBar] ⚠️ FormulaRegisterView 按钮模板缺失");
				return null;
			}

			Logger.Verbose("[GameStyleSearchBar] ✅ 成功克隆FormulaRegisterView按钮");
			return Instantiate(buttonTemplate.gameObject);
		}
		catch (Exception exception)
		{
			Logger.Error(string.Format("[GameStyleSearchBar] ❌ 克隆FormulaRegisterView按钮失败: {0}", exception));
			return null;
		}
	}

	private static Button CreateSearchButton(Transform parent, Button templateButton, TextMeshProUGUI templateText, float height, string buttonText)
	{
		try
		{
			GameObject buttonObject = CloneFormulaRegisterButton();
			if (buttonObject == null && templateButton != null)
			{
				buttonObject = Instantiate(templateButton.gameObject);
			}
			if (buttonObject == null)
			{
				buttonObject = CreateDefaultButton(buttonText, templateText);
			}

			buttonObject.name = buttonText + "Button";
			buttonObject.transform.SetParent(parent, false);
			buttonObject.SetActive(false);

			Button button = buttonObject.GetComponent<Button>() ?? buttonObject.AddComponent<Button>();
			button.onClick.RemoveAllListeners();
			StripConflictingComponents(buttonObject);
			UpdateAllButtonTexts(buttonObject, buttonText);
			EnsureLayout(buttonObject, height);
			buttonObject.SetActive(true);

			Logger.Verbose("[GameStyleSearchBar] ✅ 创建按钮: " + buttonText);
			return button;
		}
		catch (Exception exception)
		{
			Logger.Error(string.Format("[GameStyleSearchBar] ❌ 创建搜索按钮失败: {0}", exception));
			return null;
		}
	}

	private static GameObject CreateDefaultButton(string buttonText, TextMeshProUGUI templateText)
	{
		GameObject buttonObject = new GameObject("SearchButton");
		Image image = buttonObject.AddComponent<Image>();
		image.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
		image.type = Image.Type.Sliced;
		image.sprite = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(sprite => sprite.name == "Rect16");

		GameObject textObject = new GameObject("Text");
		textObject.transform.SetParent(buttonObject.transform, false);
		TextMeshProUGUI textMesh = textObject.AddComponent<TextMeshProUGUI>();
		textMesh.text = buttonText;
		textMesh.fontSize = 24f;
		textMesh.color = Color.white;
		textMesh.alignment = TextAlignmentOptions.Center;
		textMesh.fontStyle = FontStyles.Bold;
		if (templateText != null && templateText.font != null)
		{
			textMesh.font = templateText.font;
		}

		RectTransform textRect = textObject.GetComponent<RectTransform>();
		textRect.anchorMin = Vector2.zero;
		textRect.anchorMax = Vector2.one;
		textRect.sizeDelta = Vector2.zero;
		return buttonObject;
	}

	private static void StripConflictingComponents(GameObject buttonObject)
	{
		foreach (MonoBehaviour behaviour in buttonObject.GetComponentsInChildren<MonoBehaviour>(true))
		{
			if (behaviour == null)
			{
				continue;
			}

			string typeName = behaviour.GetType().Name;
			if (typeName == "ViewsProxy" || typeName == "PointerDownUpEvents" || typeName == "SizeDeltaToggle" || typeName == "TextLocalizor")
			{
				Destroy(behaviour);
			}
		}
	}

	private static void UpdateAllButtonTexts(GameObject buttonObject, string buttonText)
	{
		foreach (TextMeshProUGUI textMesh in buttonObject.GetComponentsInChildren<TextMeshProUGUI>(true))
		{
			textMesh.text = buttonText;
		}
	}

	private static void EnsureLayout(GameObject buttonObject, float height)
	{
		RectTransform rect = buttonObject.GetComponent<RectTransform>() ?? buttonObject.AddComponent<RectTransform>();
		rect.anchorMin = new Vector2(0f, 0.5f);
		rect.anchorMax = new Vector2(0f, 0.5f);
		rect.pivot = new Vector2(0.5f, 0.5f);
		rect.anchoredPosition = Vector2.zero;
		rect.sizeDelta = new Vector2(120f, height);

		LayoutElement layout = buttonObject.GetComponent<LayoutElement>() ?? buttonObject.AddComponent<LayoutElement>();
		layout.preferredWidth = 120f;
		layout.preferredHeight = height;
		layout.flexibleWidth = 0f;
		layout.flexibleHeight = 0f;
	}

	private static TextMeshProUGUI CreateTextComponent(Transform parent, string name, string initialText, TextMeshProUGUI template)
	{
		GameObject textObject = new GameObject(name);
		textObject.transform.SetParent(parent, false);

		TextMeshProUGUI textMesh = textObject.AddComponent<TextMeshProUGUI>();
		textMesh.text = initialText;
		textMesh.fontSize = 24f;
		textMesh.color = new Color(1f, 1f, 1f, 0.502f);
		textMesh.alignment = TextAlignmentOptions.Left;
		textMesh.fontStyle = FontStyles.Bold;

		if (template != null && template.font != null)
		{
			textMesh.font = template.font;
		}
		else
		{
			TMP_FontAsset fallbackFont = Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(font => font.name.Contains("ResourceHanRoundedCN-Medium"));
			if (fallbackFont != null)
			{
				textMesh.font = fallbackFont;
			}
		}

		RectTransform textRect = textObject.GetComponent<RectTransform>();
		textRect.anchorMin = Vector2.zero;
		textRect.anchorMax = Vector2.one;
		textRect.sizeDelta = Vector2.zero;
		return textMesh;
	}

	private void OnInputValueChanged(string value)
	{
		OnSearchTextChanged?.Invoke(value);
	}

	private void OnInputFieldFocused(string value)
	{
		Logger.Info("[GameStyleSearchBar] 输入框获得焦点");
	}

	private void OnInputFieldUnfocused(string value)
	{
		Logger.Info("[GameStyleSearchBar] 输入框失去焦点");
		if (_searchInput != null && _searchInput.isFocused)
		{
			_searchInput.DeactivateInputField(false);
		}
	}

	public void ClearSearch()
	{
		if (_searchInput != null)
		{
			_searchInput.text = string.Empty;
		}
	}

	public void SetInteractable(bool interactable)
	{
		if (_searchInput != null)
		{
			_searchInput.interactable = interactable;
		}
	}
}
