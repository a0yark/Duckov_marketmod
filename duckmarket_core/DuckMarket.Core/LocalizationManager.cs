using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DuckMarket.Core;

public static class LocalizationManager
{
	public enum Language
	{
		ChineseSimplified,
		ChineseTraditional,
		English,
		Japanese,
		Korean,
		French,
		Vietnamese
	}

	private static Language _currentLanguage = Language.ChineseSimplified;

	private static readonly Dictionary<string, Dictionary<Language, string>> _translations = new Dictionary<string, Dictionary<Language, string>>();

	private static bool _initialized;

	public static event Action<Language> OnLanguageChanged;

	public static void Initialize()
	{
		if (_initialized)
		{
			return;
		}
		try
		{
			DetectGameLanguage();
			LoadTranslations();
			_initialized = true;
			Logger.Verbose(string.Format("[LocalizationManager] ✅ 初始化完成，当前语言: {0}", _currentLanguage));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[LocalizationManager] ❌ 初始化失败: {0}", arg));
		}
	}

	private static void DetectGameLanguage()
	{
		SystemLanguage systemLanguage = Application.systemLanguage;
		int systemLanguageValue = (int)systemLanguage;
		_currentLanguage = systemLanguageValue switch
		{
			6 => Language.ChineseSimplified,
			14 => Language.French,
			22 => Language.Japanese,
			23 => Language.Korean,
			39 => Language.Vietnamese,
			40 => Language.ChineseSimplified,
			41 => Language.ChineseTraditional,
			_ => Language.English
		};
		Logger.Info(string.Format("[LocalizationManager] 检测到系统语言: {0} -> {1}", systemLanguage, _currentLanguage));
	}

	private static void LoadTranslations()
	{
		try
		{
			string directoryName = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
			string[] searchPaths = new string[3]
			{
				Path.Combine(directoryName, "Localization"),
				Path.Combine(directoryName, "..", "Localization"),
				Path.Combine(directoryName, "..\\..\\Localization")
			};
			string localizationDirectory = null;
			string[] array = searchPaths;
			foreach (string candidatePath in array)
			{
				if (Directory.Exists(candidatePath))
				{
					localizationDirectory = candidatePath;
					Logger.Verbose("[LocalizationManager] 找到本地化目录: " + localizationDirectory);
					break;
				}
			}
			if (localizationDirectory == null)
			{
				Logger.Warning("[LocalizationManager] ⚠️ 本地化目录不存在，使用默认翻译");
				LoadDefaultTranslations();
				return;
			}
			LoadLanguageFile(localizationDirectory, "zh-CN.txt", Language.ChineseSimplified);
			LoadLanguageFile(localizationDirectory, "zh-TW.txt", Language.ChineseTraditional);
			LoadLanguageFile(localizationDirectory, "en-US.txt", Language.English);
			LoadLanguageFile(localizationDirectory, "ja-JP.txt", Language.Japanese);
			LoadLanguageFile(localizationDirectory, "ko-KR.txt", Language.Korean);
			LoadLanguageFile(localizationDirectory, "fr-FR.txt", Language.French);
			LoadLanguageFile(localizationDirectory, "vi-VN.txt", Language.Vietnamese);
			Logger.Verbose(string.Format("[LocalizationManager] ✅ 加载了 {0} 个翻译条目", _translations.Count));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[LocalizationManager] ❌ 加载翻译文件失败: {0}", arg));
			LoadDefaultTranslations();
		}
	}

	private static void LoadLanguageFile(string directory, string filename, Language language)
	{
		try
		{
			string filePath = Path.Combine(directory, filename);
			if (!File.Exists(filePath))
			{
				Logger.Warning("[LocalizationManager] 语言文件不存在: " + filePath);
				return;
			}
			string[] lines = File.ReadAllLines(filePath);
			int loadedCount = 0;
			string[] array2 = lines;
			foreach (string line in array2)
			{
				if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
				{
					continue;
				}
				string[] array3 = line.Split(new char[1] { '=' }, 2);
				if (array3.Length == 2)
				{
					string key = array3[0].Trim();
					string translation = array3[1].Trim();
					translation = translation.Replace("\n", " ").Replace("\t", "	").Replace("\r", " ");
					if (!_translations.ContainsKey(key))
					{
						_translations[key] = new Dictionary<Language, string>();
					}
					_translations[key][language] = translation;
					loadedCount++;
				}
			}
			Logger.Verbose(string.Format("[LocalizationManager] ✅ 加载 {0}: {1} 条", filename, loadedCount));
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[LocalizationManager] ❌ 加载 {0} 失败: {1}", filename, arg));
		}
	}

	private static void LoadDefaultTranslations()
	{
		try
		{
			_translations["market.title"] = new Dictionary<Language, string>
			{
				{
					Language.ChineseSimplified,
					"鸭鸭市场"
				},
				{
					Language.ChineseTraditional,
					"鴨鴨市場"
				},
				{
					Language.English,
					"Duck Market"
				}
			};
			_translations["market.per_item"] = new Dictionary<Language, string>
			{
				{
					Language.ChineseSimplified,
					"每个物品"
				},
				{
					Language.ChineseTraditional,
					"每個物品"
				},
				{
					Language.English,
					"Per Item"
				}
			};
			_translations["market.seller"] = new Dictionary<Language, string>
			{
				{
					Language.ChineseSimplified,
					"卖家"
				},
				{
					Language.ChineseTraditional,
					"賣家"
				},
				{
					Language.English,
					"Seller"
				}
			};
			Logger.Verbose("[LocalizationManager] ✅ 加载了默认翻译");
		}
		catch (Exception arg)
		{
			Logger.Error(string.Format("[LocalizationManager] ❌ 加载默认翻译失败: {0}", arg));
		}
	}

	public static string GetText(string key, string defaultValue = null)
	{
		if (!_initialized)
		{
			Initialize();
		}
		if (_translations.ContainsKey(key) && _translations[key].ContainsKey(_currentLanguage))
		{
			return _translations[key][_currentLanguage];
		}
		if (_translations.ContainsKey(key) && _translations[key].ContainsKey(Language.English))
		{
			return _translations[key][Language.English];
		}
		return defaultValue ?? key;
	}

	public static void SetLanguage(Language language)
	{
		if (_currentLanguage != language)
		{
			_currentLanguage = language;
			Logger.Info(string.Format("[LocalizationManager] 语言已切换为: {0}", language));
			LocalizationManager.OnLanguageChanged?.Invoke(language);
		}
	}

	public static Language GetCurrentLanguage()
	{
		return _currentLanguage;
	}

	public static string GetTextFormatted(string key, string defaultValue, params object[] args)
	{
		string localizedTemplate = GetText(key, defaultValue);
		try
		{
			return string.Format(localizedTemplate, args);
		}
		catch (Exception ex)
		{
			Logger.Error("[LocalizationManager] ❌ 格式化翻译文本失败: " + key + ", " + ex.Message);
			return localizedTemplate;
		}
	}
}


