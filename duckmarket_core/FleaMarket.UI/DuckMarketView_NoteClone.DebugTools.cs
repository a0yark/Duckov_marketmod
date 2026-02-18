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
	private void AddDecomposeTestButton()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🔘 添加测试按钮...");
			Transform transform = _clonedViewRoot.transform.Find("Content");
			if (transform == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ Content为空，无法创建测试按钮");
				return;
			}
			Transform transform2 = transform.Find("Inspector");
			if (transform2 == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ Inspector为空，无法创建测试按钮");
				return;
			}
			Button button = null;
			if (_searchBar != null && _searchBar._searchButton != null)
			{
				button = _searchBar._searchButton;
				DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 使用搜索按钮作为模板");
			}
			if (button == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 找不到模板按钮，无法创建测试按钮");
				return;
			}
			GameObject gameObject = UnityEngine.Object.Instantiate(button.gameObject);
			gameObject.name = "DecomposeTestButton";
			gameObject.transform.SetParent(transform2, worldPositionStays: false);
			RectTransform component = gameObject.GetComponent<RectTransform>();
			if (component != null)
			{
				component.anchorMin = new Vector2(0f, 1f);
				component.anchorMax = new Vector2(0f, 1f);
				component.pivot = new Vector2(0f, 1f);
				component.anchoredPosition = new Vector2(10f, -10f);
				component.sizeDelta = new Vector2(120f, 35f);
				LayoutElement layoutElement = gameObject.GetComponent<LayoutElement>();
				if (layoutElement == null)
				{
					layoutElement = gameObject.AddComponent<LayoutElement>();
				}
				layoutElement.ignoreLayout = true;
			}
			Button component2 = gameObject.GetComponent<Button>();
			if (component2 != null)
			{
				component2.onClick.RemoveAllListeners();
				component2.onClick.AddListener(OnDecomposeTestButtonClicked);
			}
			TextMeshProUGUI componentInChildren = gameObject.GetComponentInChildren<TextMeshProUGUI>();
			if (componentInChildren != null)
			{
				componentInChildren.text = "测试分解";
				componentInChildren.fontSize = 16f;
			}
			gameObject.SetActive(value: true);
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 测试分解按钮已添加");
			GameObject gameObject2 = UnityEngine.Object.Instantiate(button.gameObject);
			gameObject2.name = "NotificationTestButton";
			gameObject2.transform.SetParent(transform2, worldPositionStays: false);
			RectTransform component3 = gameObject2.GetComponent<RectTransform>();
			if (component3 != null)
			{
				component3.anchorMin = new Vector2(0f, 1f);
				component3.anchorMax = new Vector2(0f, 1f);
				component3.pivot = new Vector2(0f, 1f);
				component3.anchoredPosition = new Vector2(140f, -10f);
				component3.sizeDelta = new Vector2(120f, 35f);
				LayoutElement layoutElement2 = gameObject2.GetComponent<LayoutElement>();
				if (layoutElement2 == null)
				{
					layoutElement2 = gameObject2.AddComponent<LayoutElement>();
				}
				layoutElement2.ignoreLayout = true;
			}
			Button component4 = gameObject2.GetComponent<Button>();
			if (component4 != null)
			{
				component4.onClick.RemoveAllListeners();
				component4.onClick.AddListener(OnNotificationTestButtonClicked);
			}
			TextMeshProUGUI componentInChildren2 = gameObject2.GetComponentInChildren<TextMeshProUGUI>();
			if (componentInChildren2 != null)
			{
				componentInChildren2.text = "测试通知";
				componentInChildren2.fontSize = 16f;
			}
			gameObject2.SetActive(value: true);
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 测试通知按钮已添加");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 添加测试按钮失败: {0}", arg));
		}
	}

	private void OnDecomposeTestButtonClicked()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🔘 测试分解按钮被点击，准备在StrongNotification中显示分解面板...");
			Type type = Type.GetType("Duckov.StrongNotification, TeamSoda.Duckov.Core");
			if (type == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到StrongNotification类型");
				return;
			}
			PropertyInfo property = type.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
			if (property == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到StrongNotification.Instance属性");
				return;
			}
			object value = property.GetValue(null);
			if (value == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ StrongNotification.Instance为null");
				return;
			}
			if (value as MonoBehaviour == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ StrongNotification不是MonoBehaviour");
				return;
			}
			FieldInfo field = type.GetField("contentFadeGroup", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到contentFadeGroup字段");
				return;
			}
			object value2 = field.GetValue(value);
			if (value2 == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ contentFadeGroup为null");
				return;
			}
			MonoBehaviour monoBehaviour = value2 as MonoBehaviour;
			if (monoBehaviour == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ contentFadeGroup不是MonoBehaviour");
				return;
			}
			Transform transform = monoBehaviour.transform.Find("ClonedDecomposePanel");
			if (transform != null)
			{
				DuckMarket.Logger.Info("[DuckMarket] 🧹 清理之前的克隆面板...");
				UnityEngine.Object.Destroy(transform.gameObject);
			}
			Transform transform2 = monoBehaviour.transform.Find("CustomBackground");
			if (transform2 != null)
			{
				DuckMarket.Logger.Info("[DuckMarket] 🧹 清理之前的背景...");
				UnityEngine.Object.Destroy(transform2.gameObject);
			}
			GameObject obj = new GameObject("CustomBackground");
			obj.transform.SetParent(monoBehaviour.transform, worldPositionStays: false);
			RectTransform rectTransform = obj.AddComponent<RectTransform>();
			rectTransform.anchorMin = new Vector2(0f, 0f);
			rectTransform.anchorMax = new Vector2(1f, 1f);
			rectTransform.offsetMin = Vector2.zero;
			rectTransform.offsetMax = Vector2.zero;
			rectTransform.SetAsFirstSibling();
			obj.AddComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 0.95f);
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 已添加背景到contentFadeGroup");
			Type type2 = Type.GetType("Duckov.UI.ItemDecomposeView, TeamSoda.Duckov.Core");
			if (type2 == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到ItemDecomposeView类型");
				return;
			}
			PropertyInfo property2 = type2.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
			if (property2 == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到ItemDecomposeView.Instance属性");
				return;
			}
			object value3 = property2.GetValue(null);
			if (value3 == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ ItemDecomposeView.Instance为null");
				return;
			}
			MonoBehaviour monoBehaviour2 = value3 as MonoBehaviour;
			if (monoBehaviour2 == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ ItemDecomposeView不是MonoBehaviour");
				return;
			}
			Transform transform3 = monoBehaviour2.transform.Find("Content");
			if (transform3 == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到ItemDecomposeView的Content对象");
				return;
			}
			Transform transform4 = null;
			Slider componentInChildren = transform3.GetComponentInChildren<Slider>();
			if (componentInChildren != null)
			{
				transform4 = componentInChildren.transform.parent;
				if (transform4 != null && (transform4.name.Contains("Slider") || transform4.name.Contains("Count")))
				{
					transform4 = transform4.parent;
				}
			}
			if (transform4 == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到右侧分解面板");
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 找到分解面板: " + transform4.name);
			GameObject obj2 = UnityEngine.Object.Instantiate(transform4.gameObject);
			obj2.name = "ClonedDecomposePanel";
			Image component = obj2.GetComponent<Image>();
			if (component != null)
			{
				DuckMarket.Logger.Verbose("[DuckMarket] 🎨 将克隆面板背景设置为透明...");
				component.color = new Color(0f, 0f, 0f, 0f);
			}
			obj2.transform.SetParent(monoBehaviour.transform, worldPositionStays: false);
			RectTransform component2 = obj2.GetComponent<RectTransform>();
			if (component2 != null)
			{
				component2.anchorMin = new Vector2(0f, 0f);
				component2.anchorMax = new Vector2(1f, 1f);
				component2.offsetMin = Vector2.zero;
				component2.offsetMax = Vector2.zero;
			}
			obj2.SetActive(value: true);
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 分解面板已嵌入到StrongNotification");
			FieldInfo field2 = type.GetField("textMain", BindingFlags.Instance | BindingFlags.NonPublic);
			FieldInfo field3 = type.GetField("textSub", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field2 != null)
			{
				TextMeshProUGUI textMeshProUGUI = field2.GetValue(value) as TextMeshProUGUI;
				if (textMeshProUGUI != null)
				{
					textMeshProUGUI.gameObject.SetActive(value: false);
				}
			}
			if (field3 != null)
			{
				TextMeshProUGUI textMeshProUGUI2 = field3.GetValue(value) as TextMeshProUGUI;
				if (textMeshProUGUI2 != null)
				{
					textMeshProUGUI2.gameObject.SetActive(value: false);
				}
			}
			FieldInfo field4 = type.GetField("contentDelay", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field4 != null)
			{
				field4.SetValue(value, 0f);
			}
			MethodInfo method = type.GetMethod("Push", BindingFlags.Static | BindingFlags.Public, null, new Type[2]
			{
				typeof(string),
				typeof(string)
			}, null);
			if (method != null)
			{
				method.Invoke(null, new object[2]
				{
					"",
					""
				});
				DuckMarket.Logger.Verbose("[DuckMarket] ✅ StrongNotification已显示，分解面板应该可见");
			}
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 在StrongNotification中显示分解面板失败: {0}", arg));
		}
	}

	private void OnNotificationTestButtonClicked()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🔘 测试通知按钮被点击，调用StrongNotification.Push...");
			Type type = Type.GetType("Duckov.StrongNotification, TeamSoda.Duckov.Core");
			if (type == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到StrongNotification类型");
				return;
			}
			PropertyInfo property = type.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
			if (property == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到StrongNotification.Instance属性");
				return;
			}
			object value = property.GetValue(null);
			if (value == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ StrongNotification.Instance为null");
				return;
			}
			if (value as MonoBehaviour == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ StrongNotification不是MonoBehaviour");
				return;
			}
			FieldInfo field = type.GetField("contentFadeGroup", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field != null)
			{
				MonoBehaviour monoBehaviour = field.GetValue(value) as MonoBehaviour;
				if (monoBehaviour != null)
				{
					Transform transform = monoBehaviour.transform.Find("ClonedDecomposePanel");
					if (transform != null)
					{
						DuckMarket.Logger.Info("[DuckMarket] 🧹 清理之前的克隆面板...");
						UnityEngine.Object.Destroy(transform.gameObject);
					}
					Transform transform2 = monoBehaviour.transform.Find("CustomBackground");
					if (transform2 != null)
					{
						DuckMarket.Logger.Info("[DuckMarket] 🧹 清理之前的背景...");
						UnityEngine.Object.Destroy(transform2.gameObject);
					}
				}
			}
			FieldInfo field2 = type.GetField("textMain", BindingFlags.Instance | BindingFlags.NonPublic);
			FieldInfo field3 = type.GetField("textSub", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field2 != null)
			{
				TextMeshProUGUI textMeshProUGUI = field2.GetValue(value) as TextMeshProUGUI;
				if (textMeshProUGUI != null)
				{
					textMeshProUGUI.gameObject.SetActive(value: true);
				}
			}
			if (field3 != null)
			{
				TextMeshProUGUI textMeshProUGUI2 = field3.GetValue(value) as TextMeshProUGUI;
				if (textMeshProUGUI2 != null)
				{
					textMeshProUGUI2.gameObject.SetActive(value: true);
				}
			}
			FieldInfo field4 = type.GetField("contentDelay", BindingFlags.Instance | BindingFlags.NonPublic);
			if (field4 != null)
			{
				object value2 = field4.GetValue(value);
				DuckMarket.Logger.Verbose(string.Format("[DuckMarket] 📊 原始contentDelay值: {0}", value2));
				field4.SetValue(value, 0f);
				DuckMarket.Logger.Verbose("[DuckMarket] ✅ 已将contentDelay设置为0（无延迟）");
			}
			else
			{
				DuckMarket.Logger.Warning("[DuckMarket] ⚠️ 找不到contentDelay字段，将使用默认延迟");
			}
			MethodInfo method = type.GetMethod("Push", BindingFlags.Static | BindingFlags.Public, null, new Type[2]
			{
				typeof(string),
				typeof(string)
			}, null);
			if (method == null)
			{
				DuckMarket.Logger.Error("[DuckMarket] ❌ 找不到StrongNotification.Push(string, string)方法");
				return;
			}
			method.Invoke(null, new object[2]
			{
				"测试主标题",
				"这是一个测试副标题，来自Duck Market MOD"
			});
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ StrongNotification.Push调用成功");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 调用StrongNotification.Push失败: {0}", arg));
		}
	}

	private string GetGameObjectPath(GameObject obj)
	{
		string path = obj.name;
		Transform transform = obj.transform.parent;
		while (transform != null)
		{
			path = transform.name + "/" + path;
			transform = transform.parent;
		}
		return path;
	}

	private void AnalyzeFormulaRegisterButton()
	{
		try
		{
			DuckMarket.Logger.Verbose("[DuckMarket] 🔍 开始分析FormulaRegisterView按钮...");
			GameObject[] array = UnityEngine.Object.FindObjectsOfType<GameObject>(includeInactive: true);
			GameObject gameObject = null;
			GameObject[] array2 = array;
			foreach (GameObject gameObject2 in array2)
			{
				if (gameObject2.name == "FormulaRegisterView")
				{
					gameObject = gameObject2;
					break;
				}
			}
			if (gameObject == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 未找到FormulaRegisterView");
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 找到FormulaRegisterView: " + GetGameObjectPath(gameObject));
			Transform transform = gameObject.transform.Find("Content/BtnContainer_1");
			if (transform == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 未找到BtnContainer_1");
				return;
			}
			Transform transform2 = transform.Find("btn open formula index");
			if (transform2 == null)
			{
				DuckMarket.Logger.Warning("[DuckMarket]   - ⚠️ 未找到btn open formula index");
				return;
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - ✅ 找到按钮: " + transform2.name);
			Component[] components = transform2.GetComponents<Component>();
			DuckMarket.Logger.Verbose(string.Format("[DuckMarket]   - 📊 按钮包含 {0} 个组件：", components.Length));
			Component[] array3 = components;
			foreach (Component component in array3)
			{
				DuckMarket.Logger.Info("[DuckMarket]       - " + component.GetType().Name);
				if (component is Image image)
				{
					DuckMarket.Logger.Info(string.Format("[DuckMarket]         - Color: {0}", image.color));
					DuckMarket.Logger.Verbose("[DuckMarket]         - Sprite: " + image.sprite?.name);
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - Type: {0}", image.type));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - RaycastTarget: {0}", image.raycastTarget));
				}
				if (component is Button button)
				{
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - Interactable: {0}", button.interactable));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - Transition: {0}", button.transition));
					if (button.transition == Selectable.Transition.ColorTint)
					{
						ColorBlock colors = button.colors;
						DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - NormalColor: {0}", colors.normalColor));
						DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - HighlightedColor: {0}", colors.highlightedColor));
						DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - PressedColor: {0}", colors.pressedColor));
						DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - DisabledColor: {0}", colors.disabledColor));
					}
				}
				if (component is RectTransform rectTransform)
				{
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - AnchorMin: {0}", rectTransform.anchorMin));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - AnchorMax: {0}", rectTransform.anchorMax));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - AnchoredPosition: {0}", rectTransform.anchoredPosition));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - SizeDelta: {0}", rectTransform.sizeDelta));
				}
				if (component is LayoutElement layoutElement)
				{
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - PreferredWidth: {0}", layoutElement.preferredWidth));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - PreferredHeight: {0}", layoutElement.preferredHeight));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - FlexibleWidth: {0}", layoutElement.flexibleWidth));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - FlexibleHeight: {0}", layoutElement.flexibleHeight));
				}
			}
			DuckMarket.Logger.Verbose("[DuckMarket]   - 📊 按钮子对象：");
			foreach (Transform item in transform2)
			{
				DuckMarket.Logger.Info("[DuckMarket]       - " + item.name);
				TextMeshProUGUI component2 = item.GetComponent<TextMeshProUGUI>();
				if (component2 != null)
				{
						DuckMarket.Logger.Info("[DuckMarket]         - Text: \"" + component2.text + "\"");
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - FontSize: {0}", component2.fontSize));
					DuckMarket.Logger.Info(string.Format("[DuckMarket]         - Color: {0}", component2.color));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - Alignment: {0}", component2.alignment));
					DuckMarket.Logger.Verbose(string.Format("[DuckMarket]         - FontStyle: {0}", component2.fontStyle));
				}
			}
			DuckMarket.Logger.Verbose("[DuckMarket] ✅ 按钮分析完成");
		}
		catch (Exception arg)
		{
			DuckMarket.Logger.Error(string.Format("[DuckMarket] ❌ 分析按钮失败: {0}", arg));
		}
	}

	private void LogGameObjectHierarchy(Transform parent, int level)
	{
		string indent = new string(' ', level * 2);
		string activeMarker = parent.gameObject.activeSelf ? "✓" : "✗";
		Component[] components = parent.GetComponents<Component>();
		string componentNames = string.Join(", ", components.Select((Component c) => c.GetType().Name));
		DuckMarket.Logger.Verbose("[Hierarchy] " + indent + "[" + activeMarker + "] " + parent.name + " (" + componentNames + ")");
		RectTransform component = parent.GetComponent<RectTransform>();
		if (component != null)
		{
			DuckMarket.Logger.Verbose(string.Format("[Hierarchy] {0}  → Anchors: {1} ~ {2}, Size: {3}", indent, component.anchorMin, component.anchorMax, component.sizeDelta));
		}
		if (level < 5)
		{
			for (int childIndex = 0; childIndex < parent.childCount; childIndex++)
			{
				LogGameObjectHierarchy(parent.GetChild(childIndex), level + 1);
			}
		}
		else if (parent.childCount > 0)
		{
			DuckMarket.Logger.Verbose(string.Format("[Hierarchy] {0}  ... ({1} children, depth限制)", indent, parent.childCount));
		}
	}
}

