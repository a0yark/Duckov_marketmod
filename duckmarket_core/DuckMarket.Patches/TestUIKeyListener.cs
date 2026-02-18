using System;
using Cysharp.Threading.Tasks;
using FleaMarket.UI;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Patches;

public class TestUIKeyListener : MonoBehaviour
{
	private const float DEBOUNCE_TIME = 0.5f;

	private static TestUIKeyListener _instance;

	private void Update()
	{
	}

	public static void Initialize()
	{
		if (_instance == null)
		{
			GameObject obj = new GameObject("DuckMarket_TestUIKeyListener");
			UnityEngine.Object.DontDestroyOnLoad(obj);
			_instance = obj.AddComponent<TestUIKeyListener>();
			Logger.Verbose("[TestUIKeyListener] ✅ Initialized");
			Logger.Verbose("[TestUIKeyListener]   - F8 快捷键已禁用");
			Logger.Info("[TestUIKeyListener]   - 请通过黑市设施的'打开鸭鸭市场'选项打开新市场");
		}
	}

	private async UniTaskVoid OpenNoteCloneAsync()
	{
		try
		{
			Logger.Info("[TestUIKeyListener] ⌨️ F8 pressed - Toggle Duck Market");
			await UniTask.Yield();
			DuckMarketView_NoteClone instance = DuckMarketView_NoteClone.Instance;
			if (instance != null)
			{
				if (instance.open)
				{
					instance.Close();
					Logger.Verbose("[TestUIKeyListener] 🔒 Note Clone View closed");
				}
				else
				{
					instance.Open();
				}
			}
			else
			{
				Logger.Warning("[TestUIKeyListener] ❌ Note Clone View not found!");
			}
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[TestUIKeyListener] ❌ Failed to open Note Clone: {0}", arg));
		}
	}
}




