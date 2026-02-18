using System;
using DuckMarket.Network;
using UnityEngine;
using UnityEngine.UI;

namespace DuckMarket.UI;

public class ListingItemUI : MonoBehaviour
{
	private Button _buyButton;

	private Listing? _listing;

	public event Action<Listing>? OnBuyClicked;

	private void Awake()
	{
		_buyButton = GetComponentInChildren<Button>();
		if (_buyButton != null)
		{
			_buyButton.onClick.AddListener(OnBuyButtonClicked);
		}
	}

	public void SetListing(Listing listing)
	{
		_listing = listing;
		UpdateDisplay();
	}

	private void UpdateDisplay()
	{
		// Listing visuals are currently managed by the parent list container.
	}

	private void OnBuyButtonClicked()
	{
		if (_listing != null)
		{
			Logger.Info("Buy button clicked for: " + _listing.item_name);
			OnBuyClicked?.Invoke(_listing);
		}
	}
}
