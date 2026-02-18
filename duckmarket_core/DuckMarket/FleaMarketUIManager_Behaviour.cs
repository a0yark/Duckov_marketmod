using System;
using System.Collections.Generic;
using System.Reflection;
using Duckov.UI;
using FleaMarket.UI;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket;

public class FleaMarketUIManager_Behaviour : MonoBehaviour
{
	private void Update()
	{
		CheckSafeHouseStatus();
		CheckInput();
		CheckAndPatchBlackMarket();
	}

	private void CheckSafeHouseStatus()
	{
	}

	private void CheckInput()
	{
		if (Input.GetKeyDown((KeyCode)27))
		{
			DuckMarketView_NoteClone viewInstance = GameplayUIManager.GetViewInstance<DuckMarketView_NoteClone>();
			if (viewInstance != null && viewInstance.gameObject.activeSelf)
			{
				FleaMarketUIManager.CloseFleaMarket();
			}
		}
	}

	private void CheckAndPatchBlackMarket()
	{
	}

	public void EnsureDuckMarketViewExists()
	{
		try
		{
			GameplayUIManager instance = GameplayUIManager.Instance;
			if (instance == null)
			{
				Logger.Error("[FleaMarketUIManager] GameplayUIManager instance not found");
				return;
			}
			if (GameplayUIManager.GetViewInstance<DuckMarketView_NoteClone>() != null)
			{
				Logger.Info("[FleaMarketUIManager] DuckMarketView_NoteClone already exists");
				return;
			}
			Logger.Info("[FleaMarketUIManager] Creating new DuckMarketView_NoteClone...");
			FieldInfo field = typeof(GameplayUIManager).GetField("views", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null)
			{
				Logger.Error("[FleaMarketUIManager] Failed to find 'views' field in GameplayUIManager");
				return;
			}
			if (!(field.GetValue(instance) is List<View> list))
			{
				Logger.Error("[FleaMarketUIManager] Failed to get views list from GameplayUIManager");
				return;
			}
			GameObject val = new GameObject("DuckMarketView_NoteClone");
			val.transform.SetParent(instance.transform, false);
			DuckMarketView_NoteClone item = val.AddComponent<DuckMarketView_NoteClone>();
			list.Add((View)(object)item);
			Logger.Info("[FleaMarketUIManager] DuckMarketView_NoteClone created successfully");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[FleaMarketUIManager] Error ensuring DuckMarketView exists: {0}", arg));
		}
	}
}


