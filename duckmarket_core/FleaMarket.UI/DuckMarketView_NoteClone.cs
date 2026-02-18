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

public partial class DuckMarketView_NoteClone : View
{
	private class SupplyEscapeKeyHandler : MonoBehaviour
	{
		private Type _strongNotificationType;

		private object _strongNotificationInstance;

		public void Initialize(Type strongNotificationType, object strongNotificationInstance)
		{
			_strongNotificationType = strongNotificationType;
			_strongNotificationInstance = strongNotificationInstance;
		}

		private void Update()
		{
			try
			{
				if (Input.GetKeyDown(KeyCode.Escape))
				{
					ReEnableStrongNotification();
					FieldInfo field = _strongNotificationType.GetField("confirmed", BindingFlags.Instance | BindingFlags.NonPublic);
					if (field != null)
					{
						field.SetValue(_strongNotificationInstance, true);
						DuckMarket.Logger.Info("[DuckMarket] 🚪 ESC键关闭供货界面");
						UnityEngine.Object.Destroy(this);
					}
				}
			}
			catch (Exception arg)
			{
				DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ ESC键处理失败: {0}", arg));
			}
		}

		private void ReEnableStrongNotification()
		{
			try
			{
				MonoBehaviour monoBehaviour = _strongNotificationInstance as MonoBehaviour;
				if (monoBehaviour != null)
				{
					monoBehaviour.enabled = true;
					DuckMarket.Logger.Info("[DuckMarket] ✅ 已重新启用StrongNotification");
				}
			}
			catch (Exception arg)
			{
				DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 重新启用StrongNotification失败: {0}", arg));
			}
		}
	}

	private class ClickEventBlocker : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
	{
		public void OnPointerClick(PointerEventData eventData)
		{
			eventData.Use();
		}
	}

	private const float ENTRY_HEIGHT_MULTIPLIER = 2f;

	private const int ITEMS_PER_PAGE = 10;

	private readonly List<NoteIndexView_Entry> _activeEntries = new List<NoteIndexView_Entry>();

	private readonly Dictionary<NoteIndexView_Entry, GameObject> _entryCostDisplays = new Dictionary<NoteIndexView_Entry, GameObject>();

	private readonly Dictionary<NoteIndexView_Entry, Button> _entryDealButtons = new Dictionary<NoteIndexView_Entry, Button>();

	private readonly Dictionary<NoteIndexView_Entry, GameObject> _entryExpirationTimes = new Dictionary<NoteIndexView_Entry, GameObject>();

	private readonly Dictionary<NoteIndexView_Entry, ItemDisplay> _entryItemDisplays = new Dictionary<NoteIndexView_Entry, ItemDisplay>();

	private readonly Dictionary<NoteIndexView_Entry, Listing> _entryListings = new Dictionary<NoteIndexView_Entry, Listing>();

	private readonly Dictionary<NoteIndexView_Entry, float> _entryOriginalHeights = new Dictionary<NoteIndexView_Entry, float>();

	private HashSet<NoteIndexView_Entry> _modItemEntries = new HashSet<NoteIndexView_Entry>();

	private readonly Dictionary<NoteIndexView_Entry, GameObject> _entrySellerNames = new Dictionary<NoteIndexView_Entry, GameObject>();

	private readonly Dictionary<NoteIndexView_Entry, GameObject> _entrySoldOutTexts = new Dictionary<NoteIndexView_Entry, GameObject>();

	private readonly Dictionary<NoteIndexView_Entry, GameObject> _entryDemandQuantities = new Dictionary<NoteIndexView_Entry, GameObject>();

	private readonly Dictionary<int, (NoteIndexView_Entry entry, Button button)> _listingIdToButton = new Dictionary<int, (NoteIndexView_Entry, Button)>();

	private readonly HashSet<Tag> _selectedTags = new HashSet<Tag>();

	private GameObject _clonedViewRoot;

	private GameObject _costDisplayPrefab;

	private int _currentPage;

	private string _currentSearchText = "";

	private Button _dealButtonPrefab;

	private GameObject _entriesScrollView;

	private PrefabPool<NoteIndexView_Entry> _entryPool;

	private NoteIndexView_Entry _entryTemplate;

	private FadeGroup _fadeGroup;

	private List<Listing> _filteredListings = new List<Listing>();

	private int? _filterItemTypeId;

	private string _filterItemName;

	private string _filterSortBy = "created_at";

	private bool _hasPopulatedItems;

	private Component _inspector;

	private InventoryFilterDisplay _inspectorFilterDisplay;

	private InventoryDisplay _inspectorInventoryDisplay;

	private PagesControl _inspectorPagesControl;

	private GameStyleSearchBar _inspectorSearchBar;

	private Button _showOwnedOnlyButton;

	private bool _showOwnedOnly;

	private bool _isMyListingsMode;

	private PrefabPool<ItemDisplay> _itemDisplayPool;

	private ItemDisplay _itemDisplayPrefab;

	private List<Listing> _listings = new List<Listing>();

	private bool _isPurchaseOrderMode;

	private List<PurchaseOrder> _purchaseOrders = new List<PurchaseOrder>();

	private Dictionary<NoteIndexView_Entry, PurchaseOrder> _entryPurchaseOrders = new Dictionary<NoteIndexView_Entry, PurchaseOrder>();

	private GameObject _marketButton;

	private Button _myListingsButton;

	private Button _nextPageButton;

	private GameObject _noEntryIndicator;

	private TextMeshProUGUI _noteCountText;

	private NoteIndexView _originalView;

	private TextMeshProUGUI _pageInfoText;

	private bool _paginationButtonsTemporarilyDisabled;

	private GameObject _paginationContainer;

	private Button _prevPageButton;

	private GameObject _purchaseButton;

	private GameObject _purchasePlaceholder;

	private ScrollRect _scrollView;

	private GameStyleSearchBar _searchBar;

	private int _totalItems;

	private int _totalPages;

	private GameObject _currentPurchasePanel;

	private int _currentSupplyQuantity = 1;

	private ScrollRect _inspectorScrollRect;

	private GameObject _inspectorScrollViewContent;

	public static DuckMarketView_NoteClone Instance { get; private set; }

	public static InventoryDisplay MarketInventoryDisplay { get; private set; }

	public bool IsPurchaseOrderMode => _isPurchaseOrderMode;

}

