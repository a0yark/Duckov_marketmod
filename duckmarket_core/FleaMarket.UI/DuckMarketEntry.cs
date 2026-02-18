using System;
using DuckMarket;
using DuckMarket.Core;
using DuckMarket.Network;
using Logger = DuckMarket.Logger;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FleaMarket.UI;

public class DuckMarketEntry : MonoBehaviour
{
	private Image _background;

	private TextMeshProUGUI _buttonText;

	private TextMeshProUGUI _durabilityText;

	private TextMeshProUGUI _itemNameText;

	private TextMeshProUGUI _priceText;

	private Button _purchaseButton;

	private TextMeshProUGUI _quantityText;

	private TextMeshProUGUI _sellerText;

	public Listing Listing { get; private set; }

	public event Action<DuckMarketEntry> OnPurchaseClicked;

	public static DuckMarketEntry Create(Transform parent)
	{
		GameObject val = new GameObject("DuckMarketEntry");
		val.transform.SetParent(parent, false);
		val.layer = parent.gameObject.layer;
		DuckMarketEntry duckMarketEntry = val.AddComponent<DuckMarketEntry>();
		duckMarketEntry.BuildUI();
		return duckMarketEntry;
	}

	private void BuildUI()
	{
		RectTransform obj = gameObject.AddComponent<RectTransform>();
		obj.anchorMin = new Vector2(0f, 1f);
		obj.anchorMax = new Vector2(0f, 1f);
		obj.pivot = new Vector2(0f, 1f);
		obj.sizeDelta = new Vector2(280f, 120f);
		_background = gameObject.AddComponent<Image>();
		_background.color = new Color(0.15f, 0.15f, 0.15f, 0.95f);
		LayoutElement obj2 = gameObject.AddComponent<LayoutElement>();
		obj2.preferredWidth = 280f;
		obj2.preferredHeight = 120f;
		CreateContent();
	}

	private void CreateContent()
	{
		GameObject val = new GameObject("MainContainer");
		val.transform.SetParent(transform, false);
		val.layer = gameObject.layer;
		RectTransform obj = val.AddComponent<RectTransform>();
		obj.anchorMin = Vector2.zero;
		obj.anchorMax = Vector2.one;
		obj.sizeDelta = Vector2.zero;
		obj.anchoredPosition = Vector2.zero;
		VerticalLayoutGroup obj2 = val.AddComponent<VerticalLayoutGroup>();
		((LayoutGroup)obj2).padding = new RectOffset(10, 10, 8, 8);
		((HorizontalOrVerticalLayoutGroup)obj2).spacing = 4f;
		((LayoutGroup)obj2).childAlignment = (TextAnchor)0;
		((HorizontalOrVerticalLayoutGroup)obj2).childControlWidth = true;
		((HorizontalOrVerticalLayoutGroup)obj2).childControlHeight = false;
		((HorizontalOrVerticalLayoutGroup)obj2).childForceExpandWidth = true;
		((HorizontalOrVerticalLayoutGroup)obj2).childForceExpandHeight = false;
		CreateItemNameText(val.transform);
		CreateInfoArea(val.transform);
		CreateSellerText(val.transform);
		CreatePurchaseButton(val.transform);
	}

	private void CreateItemNameText(Transform parent)
	{
		GameObject val = new GameObject("ItemName");
		val.transform.SetParent(parent, false);
		val.layer = parent.gameObject.layer;
		val.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 24f);
		_itemNameText = val.AddComponent<TextMeshProUGUI>();
		_itemNameText.fontSize = 18f;
		_itemNameText.fontStyle = (FontStyles)1;
		_itemNameText.color = new Color(1f, 0.9f, 0.6f);
		_itemNameText.alignment = (TextAlignmentOptions)513;
		_itemNameText.text = "物品名称";
		val.AddComponent<LayoutElement>().preferredHeight = 24f;
	}

	private void CreateInfoArea(Transform parent)
	{
		GameObject val = new GameObject("InfoArea");
		val.transform.SetParent(parent, false);
		val.layer = parent.gameObject.layer;
		val.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 20f);
		HorizontalLayoutGroup obj = val.AddComponent<HorizontalLayoutGroup>();
		((HorizontalOrVerticalLayoutGroup)obj).spacing = 8f;
		((LayoutGroup)obj).childAlignment = (TextAnchor)3;
		((HorizontalOrVerticalLayoutGroup)obj).childControlWidth = false;
		((HorizontalOrVerticalLayoutGroup)obj).childControlHeight = true;
		((HorizontalOrVerticalLayoutGroup)obj).childForceExpandWidth = false;
		((HorizontalOrVerticalLayoutGroup)obj).childForceExpandHeight = true;
		val.AddComponent<LayoutElement>().preferredHeight = 20f;
		_priceText = CreateInfoText(val.transform, "Price", "价格: 0");
		_priceText.color = new Color(0.4f, 1f, 0.4f);
		_quantityText = CreateInfoText(val.transform, "Quantity", "数量: x1");
		_quantityText.color = Color.white;
		_durabilityText = CreateInfoText(val.transform, "Durability", "耐久: 100%");
		_durabilityText.color = new Color(0.7f, 0.7f, 1f);
	}

	private TextMeshProUGUI CreateInfoText(Transform parent, string name, string defaultText)
	{
		GameObject val = new GameObject(name);
		val.transform.SetParent(parent, false);
		val.layer = parent.gameObject.layer;
		TextMeshProUGUI obj = val.AddComponent<TextMeshProUGUI>();
		obj.fontSize = 14f;
		obj.color = Color.white;
		obj.alignment = (TextAlignmentOptions)513;
		obj.text = defaultText;
		obj.enableAutoSizing = false;
		return obj;
	}

	private void CreateSellerText(Transform parent)
	{
		GameObject val = new GameObject("Seller");
		val.transform.SetParent(parent, false);
		val.layer = parent.gameObject.layer;
		val.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 16f);
		_sellerText = val.AddComponent<TextMeshProUGUI>();
		_sellerText.fontSize = 12f;
		_sellerText.color = new Color(0.7f, 0.7f, 0.7f);
		_sellerText.alignment = (TextAlignmentOptions)513;
		_sellerText.text = "卖家: 未知";
		val.AddComponent<LayoutElement>().preferredHeight = 16f;
	}

	private void CreatePurchaseButton(Transform parent)
	{
		GameObject val = new GameObject("PurchaseButton");
		val.transform.SetParent(parent, false);
		val.layer = parent.gameObject.layer;
		val.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 28f);
		Image val2 = val.AddComponent<Image>();
		val2.color = new Color(0.2f, 0.6f, 0.8f, 1f);
		_purchaseButton = val.AddComponent<Button>();
		_purchaseButton.targetGraphic = val2;
		_purchaseButton.onClick.AddListener(new UnityAction(OnPurchaseButtonClicked));
		val.AddComponent<LayoutElement>().preferredHeight = 28f;
		GameObject val3 = new GameObject("Text");
		val3.transform.SetParent(val.transform, false);
		val3.layer = val.layer;
		RectTransform obj = val3.AddComponent<RectTransform>();
		obj.anchorMin = Vector2.zero;
		obj.anchorMax = Vector2.one;
		obj.sizeDelta = Vector2.zero;
		obj.anchoredPosition = Vector2.zero;
		_buttonText = val3.AddComponent<TextMeshProUGUI>();
		_buttonText.text = LocalizationStrings.GetBuyButtonLabel();
		_buttonText.fontSize = 16f;
		_buttonText.fontStyle = (FontStyles)1;
		_buttonText.color = Color.white;
		_buttonText.alignment = (TextAlignmentOptions)514;
	}

	public void Setup(Listing listing)
	{
		Listing = listing;
		RefreshDisplay();
	}

	private void RefreshDisplay()
	{
		if (Listing == null)
		{
			Logger.Warning("[DuckMarketEntry] Listing is null, cannot refresh");
			return;
		}
		try
		{
			_itemNameText.text = Listing.item_name ?? "未知物品";
			_priceText.text = string.Format("价格: {0:N0}", Listing.price);
			_quantityText.text = string.Format("数量: x{0}", Listing.quantity);
			if (Listing.durability.HasValue && Listing.durability.Value < 1f)
			{
				_durabilityText.text = string.Format("耐久: {0:F0}%", Listing.durability.Value * 100f);
				_durabilityText.gameObject.SetActive(true);
			}
			else
			{
				_durabilityText.gameObject.SetActive(false);
			}
			_sellerText.text = "卖家: " + (Listing.seller_name ?? "未知");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[DuckMarketEntry] Failed to refresh display: {0}", arg));
		}
	}

	private void OnPurchaseButtonClicked()
	{
		Logger.Info("[DuckMarketEntry] Purchase button clicked for: " + Listing?.item_name);
		this.OnPurchaseClicked?.Invoke(this);
	}

	public void SetInteractable(bool interactable)
	{
		if (_purchaseButton != null)
		{
			_purchaseButton.interactable = interactable;
		}
	}

	public void Clear()
	{
		Listing = null;
		this.OnPurchaseClicked = null;
		if (_itemNameText != null)
		{
			_itemNameText.text = "";
		}
		if (_priceText != null)
		{
			_priceText.text = "";
		}
		if (_quantityText != null)
		{
			_quantityText.text = "";
		}
		if (_sellerText != null)
		{
			_sellerText.text = "";
		}
	}
}


