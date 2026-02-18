using System;
using System.Collections.Generic;
using DuckMarket.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DuckMarket.UI.Components;

public class PurchaseOrderEntryUI : MonoBehaviour
{
	private readonly Color _pendingColor = new Color(0.2f, 0.8f, 0.2f);

	private readonly Color _partialColor = new Color(0.8f, 0.8f, 0.2f);

	private readonly Color _expiredColor = new Color(0.8f, 0.2f, 0.2f);

	private readonly Color _completedColor = new Color(0.5f, 0.5f, 0.5f);

	private PurchaseOrder _order;

	private TextMeshProUGUI _mainText;

	private TextMeshProUGUI _subText;

	private Image _progressBar;

	private Image _statusIndicator;

	private Button _actionButton;

	public void Initialize(PurchaseOrder order, Action<PurchaseOrder> onActionClick)
	{
		_order = order;
		SetupUiComponents();
		UpdateDisplay();

		if (_actionButton == null || onActionClick == null)
		{
			return;
		}

		_actionButton.onClick.RemoveAllListeners();
		_actionButton.onClick.AddListener(() => onActionClick(order));
	}

	private void SetupUiComponents()
	{
		_mainText = GetOrCreateText("MainText");
		_subText = GetOrCreateText("SubText");
		_progressBar = GetOrCreateProgressBar("ProgressBar");
		_statusIndicator = GetOrCreateStatusIndicator("StatusIndicator");
		_actionButton = GetComponent<Button>();
	}

	private TextMeshProUGUI GetOrCreateText(string name)
	{
		Transform child = transform.Find(name);
		if (child == null)
		{
			child = new GameObject(name).transform;
			child.SetParent(transform, false);
		}

		return child.GetComponent<TextMeshProUGUI>() ?? child.gameObject.AddComponent<TextMeshProUGUI>();
	}

	private Image GetOrCreateProgressBar(string name)
	{
		Transform child = transform.Find(name);
		if (child == null)
		{
			child = new GameObject(name).transform;
			child.SetParent(transform, false);

			RectTransform rect = child.gameObject.AddComponent<RectTransform>();
			rect.anchorMin = new Vector2(0f, 0.5f);
			rect.anchorMax = new Vector2(1f, 0.5f);
			rect.offsetMin = new Vector2(10f, -5f);
			rect.offsetMax = new Vector2(-10f, 5f);
		}

		return child.GetComponent<Image>() ?? child.gameObject.AddComponent<Image>();
	}

	private Image GetOrCreateStatusIndicator(string name)
	{
		Transform child = transform.Find(name);
		if (child == null)
		{
			child = new GameObject(name).transform;
			child.SetParent(transform, false);

			RectTransform rect = child.gameObject.AddComponent<RectTransform>();
			rect.anchorMin = new Vector2(1f, 0.5f);
			rect.anchorMax = new Vector2(1f, 0.5f);
			rect.pivot = new Vector2(1f, 0.5f);
			rect.sizeDelta = new Vector2(10f, 10f);
			rect.anchoredPosition = new Vector2(-5f, 0f);
		}

		return child.GetComponent<Image>() ?? child.gameObject.AddComponent<Image>();
	}

	private void UpdateDisplay()
	{
		if (_order == null)
		{
			return;
		}

		if (_mainText != null)
		{
			_mainText.text = FormatMainText();
			_mainText.fontSize = 16f;
			_mainText.fontStyle = FontStyles.Bold;
		}

		if (_subText != null)
		{
			_subText.text = FormatSubText();
			_subText.fontSize = 12f;
			_subText.color = new Color(0.8f, 0.8f, 0.8f);
		}

		if (_progressBar != null)
		{
			float progress = 0f;
			if (_order.Quantity > 0)
			{
				progress = (float)_order.FulfilledQuantity / _order.Quantity;
			}
			_progressBar.fillAmount = progress;
			_progressBar.type = Image.Type.Filled;
			_progressBar.fillMethod = Image.FillMethod.Horizontal;
			_progressBar.color = GetProgressColor(progress);
		}

		if (_statusIndicator != null)
		{
			_statusIndicator.color = GetStatusColor();
		}
	}

	private string FormatMainText()
	{
		string quantityText = _order.Quantity > 0 ? string.Format(" ({0}/{1})", _order.FulfilledQuantity, _order.Quantity) : string.Empty;
		return string.Format("[求购] {0}{1} - ${2:N0}/个", _order.ItemName, quantityText, _order.PricePerUnit);
	}

	private string FormatSubText()
	{
		List<string> sections = new List<string> { "买家: " + _order.BuyerName };

		if (_order.MinDurability.HasValue)
		{
			sections.Add(string.Format("耐久≥{0:F0}%", _order.MinDurability.Value));
		}

		if (_order.RemainingSeconds > 0)
		{
			sections.Add("剩余: " + _order.GetFormattedRemainingTime());
		}
		else
		{
			sections.Add("已过期");
		}

		long remainingValue = _order.RemainingQuantity * _order.PricePerUnit;
		if (remainingValue > 0)
		{
			sections.Add(string.Format("总值: ${0:N0}", remainingValue));
		}

		return string.Join(" | ", sections);
	}

	private Color GetProgressColor(float progress)
	{
		if (progress >= 1f)
		{
			return _completedColor;
		}

		if (progress >= 0.5f)
		{
			return _partialColor;
		}

		if (progress > 0f)
		{
			return Color.Lerp(_pendingColor, _partialColor, progress * 2f);
		}

		return _pendingColor;
	}

	private Color GetStatusColor()
	{
		switch (_order.Status?.ToLower())
		{
		case "pending":
			return _pendingColor;
		case "partial":
			return _partialColor;
		case "completed":
			return _completedColor;
		case "expired":
		case "cancelled":
			return _expiredColor;
		default:
			return Color.white;
		}
	}

	public void UpdateTimeDisplay()
	{
		if (_subText != null && _order != null)
		{
			_subText.text = FormatSubText();
		}
	}
}
