using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckMarket.UI;

public static class UIBuilder
{
	public static Canvas CreateCanvas(Transform parent)
	{
		GameObject canvasObject = new GameObject("FleaMarketCanvas");
		canvasObject.transform.SetParent(parent, false);

		Canvas canvas = canvasObject.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;

		CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1920f, 1080f);

		canvasObject.AddComponent<GraphicRaycaster>();
		return canvas;
	}

	public static Image CreatePanel(Transform parent, string name, Color color)
	{
		GameObject panelObject = new GameObject(name);
		panelObject.transform.SetParent(parent, false);

		RectTransform panelRect = panelObject.AddComponent<RectTransform>();
		panelRect.anchorMin = Vector2.zero;
		panelRect.anchorMax = Vector2.one;
		panelRect.offsetMin = Vector2.zero;
		panelRect.offsetMax = Vector2.zero;

		Image panelImage = panelObject.AddComponent<Image>();
		panelImage.color = color;
		return panelImage;
	}

	public static Button CreateButton(Transform parent, string name, string buttonText, Color color)
	{
		GameObject buttonObject = new GameObject(name);
		buttonObject.transform.SetParent(parent, false);
		buttonObject.AddComponent<RectTransform>().sizeDelta = new Vector2(100f, 40f);

		Image background = buttonObject.AddComponent<Image>();
		background.color = color;

		Button button = buttonObject.AddComponent<Button>();
		button.targetGraphic = background;

		GameObject textObject = new GameObject("Text");
		textObject.transform.SetParent(buttonObject.transform, false);

		RectTransform textRect = textObject.AddComponent<RectTransform>();
		textRect.anchorMin = Vector2.zero;
		textRect.anchorMax = Vector2.one;
		textRect.offsetMin = Vector2.zero;
		textRect.offsetMax = Vector2.zero;

		TextMeshProUGUI textMesh = textObject.AddComponent<TextMeshProUGUI>();
		textMesh.text = buttonText;
		textMesh.fontSize = 28f;
		textMesh.alignment = TextAlignmentOptions.Center;
		textMesh.color = Color.white;

		return button;
	}

	public static Button CreateButton(Transform parent, string name, string buttonText)
	{
		return CreateButton(parent, name, buttonText, new Color(0.2f, 0.2f, 0.2f, 1f));
	}

	public static TextMeshProUGUI CreateText(Transform parent, string name, string content, Color color, int fontSize, TextAlignmentOptions alignment)
	{
		GameObject textObject = new GameObject(name);
		textObject.transform.SetParent(parent, false);
		textObject.AddComponent<RectTransform>().sizeDelta = new Vector2(400f, 100f);

		TextMeshProUGUI textMesh = textObject.AddComponent<TextMeshProUGUI>();
		textMesh.text = content;
		textMesh.fontSize = fontSize;
		textMesh.alignment = alignment;
		textMesh.color = color;
		return textMesh;
	}

	public static Text CreateText(Transform parent, string name, string content)
	{
		GameObject textObject = new GameObject(name);
		textObject.transform.SetParent(parent, false);
		textObject.AddComponent<RectTransform>().sizeDelta = new Vector2(400f, 100f);

		Text legacyText = textObject.AddComponent<Text>();
		legacyText.text = content;
		legacyText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
		legacyText.fontSize = 16;
		legacyText.alignment = TextAnchor.UpperLeft;
		legacyText.color = Color.white;
		return legacyText;
	}

	public static Image CreateImage(Transform parent, string name, Color color)
	{
		GameObject imageObject = new GameObject(name);
		imageObject.transform.SetParent(parent, false);
		imageObject.AddComponent<RectTransform>().sizeDelta = new Vector2(100f, 100f);

		Image image = imageObject.AddComponent<Image>();
		image.color = color;
		return image;
	}

	public static GameObject CreateInputField(Transform parent, string name, string placeholder)
	{
		GameObject inputObject = new GameObject(name);
		inputObject.transform.SetParent(parent, false);
		inputObject.AddComponent<RectTransform>().sizeDelta = new Vector2(200f, 40f);
		inputObject.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 1f);

		InputField inputField = inputObject.AddComponent<InputField>();
		Text inputText = CreateLegacyInputText(inputObject.transform, "Text", string.Empty, Color.white);
		inputField.textComponent = inputText;

		Text placeholderText = CreateLegacyInputText(inputObject.transform, "Placeholder", placeholder, new Color(1f, 1f, 1f, 0.5f));
		inputField.placeholder = placeholderText;
		return inputObject;
	}

	public static GameObject CreateDropdown(Transform parent, string name)
	{
		GameObject dropdownObject = new GameObject(name);
		dropdownObject.transform.SetParent(parent, false);
		dropdownObject.AddComponent<RectTransform>().sizeDelta = new Vector2(200f, 40f);
		dropdownObject.AddComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 1f);

		Dropdown dropdown = dropdownObject.AddComponent<Dropdown>();
		Text captionText = CreateLegacyInputText(dropdownObject.transform, "Label", string.Empty, Color.white);
		dropdown.captionText = captionText;
		dropdown.itemText = captionText;

		GameObject arrowObject = new GameObject("Arrow");
		arrowObject.transform.SetParent(dropdownObject.transform, false);
		RectTransform arrowRect = arrowObject.AddComponent<RectTransform>();
		arrowRect.anchorMin = new Vector2(1f, 0.5f);
		arrowRect.anchorMax = new Vector2(1f, 0.5f);
		arrowRect.sizeDelta = new Vector2(20f, 20f);
		arrowRect.anchoredPosition = new Vector2(-15f, 0f);
		arrowObject.AddComponent<Image>().color = Color.white;
		return dropdownObject;
	}

	public static ScrollRect CreateScrollRect(Transform parent, string name)
	{
		GameObject scrollObject = new GameObject(name);
		scrollObject.transform.SetParent(parent, false);
		scrollObject.AddComponent<RectTransform>().sizeDelta = new Vector2(400f, 300f);
		scrollObject.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 0.8f);

		ScrollRect scrollRect = scrollObject.AddComponent<ScrollRect>();
		GameObject viewportObject = new GameObject("Viewport");
		viewportObject.transform.SetParent(scrollObject.transform, false);

		RectTransform viewportRect = viewportObject.AddComponent<RectTransform>();
		viewportRect.anchorMin = Vector2.zero;
		viewportRect.anchorMax = Vector2.one;
		viewportRect.offsetMin = Vector2.zero;
		viewportRect.offsetMax = Vector2.zero;
		viewportObject.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 0.8f);
		viewportObject.AddComponent<Mask>().showMaskGraphic = false;

		GameObject contentObject = new GameObject("Content");
		contentObject.transform.SetParent(viewportObject.transform, false);
		RectTransform contentRect = contentObject.AddComponent<RectTransform>();
		contentRect.anchorMin = new Vector2(0f, 1f);
		contentRect.anchorMax = new Vector2(1f, 1f);
		contentRect.pivot = new Vector2(0.5f, 1f);
		contentRect.sizeDelta = new Vector2(0f, 0f);

		VerticalLayoutGroup layout = contentObject.AddComponent<VerticalLayoutGroup>();
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = false;

		scrollRect.content = contentRect;
		scrollRect.viewport = viewportRect;
		scrollRect.vertical = true;
		scrollRect.horizontal = false;
		return scrollRect;
	}

	private static Text CreateLegacyInputText(Transform parent, string name, string content, Color color)
	{
		GameObject textObject = new GameObject(name);
		textObject.transform.SetParent(parent, false);

		RectTransform textRect = textObject.AddComponent<RectTransform>();
		textRect.anchorMin = Vector2.zero;
		textRect.anchorMax = Vector2.one;
		textRect.offsetMin = new Vector2(5f, 0f);
		textRect.offsetMax = new Vector2(-5f, 0f);

		Text legacyText = textObject.AddComponent<Text>();
		legacyText.text = content;
		legacyText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
		legacyText.fontSize = 14;
		legacyText.alignment = TextAnchor.MiddleLeft;
		legacyText.color = color;
		return legacyText;
	}
}
