using System;
using System.IO;
using Newtonsoft.Json;

namespace DuckMarket.Core;

public static class JsonConfigManager
{
	private static readonly string ConfigDirectory;

	private static readonly string ConfigFilePath;

	private static readonly JsonSerializerSettings JsonSettings;

	static JsonConfigManager()
	{
		string directoryName = Path.GetDirectoryName(typeof(JsonConfigManager).Assembly.Location);
		if (string.IsNullOrEmpty(directoryName))
		{
			Logger.Error("[JsonConfigManager] 无法获取MOD目录路径");
			ConfigDirectory = Environment.CurrentDirectory;
		}
		else
		{
			string loaderDirectory = Directory.GetParent(directoryName)?.Parent?.FullName;
			if (!string.IsNullOrEmpty(loaderDirectory) && Directory.Exists(loaderDirectory))
			{
				ConfigDirectory = loaderDirectory;
				Logger.Info("[JsonConfigManager] 使用loader目录: " + ConfigDirectory);
			}
			else
			{
				ConfigDirectory = directoryName;
				Logger.Warning("[JsonConfigManager] 无法获取loader目录,使用MOD目录: " + ConfigDirectory);
			}
		}
		ConfigFilePath = Path.Combine(ConfigDirectory, "DuckMarket_Config.json");
		Logger.Info("[JsonConfigManager] 配置文件路径: " + ConfigFilePath);
		JsonSettings = new JsonSerializerSettings
		{
			Formatting = (Formatting)1,
			NullValueHandling = (NullValueHandling)1
		};
	}

	public static DuckMarketConfig LoadConfig()
	{
		try
		{
			if (!File.Exists(ConfigFilePath))
			{
				Logger.Info("[JsonConfigManager] 配置文件不存在,创建默认配置");
				DuckMarketConfig duckMarketConfig = new DuckMarketConfig();
				SaveConfig(duckMarketConfig);
				return duckMarketConfig;
			}
			DuckMarketConfig duckMarketConfig2 = JsonConvert.DeserializeObject<DuckMarketConfig>(File.ReadAllText(ConfigFilePath), JsonSettings);
			Logger.Info("[JsonConfigManager] ✅ 配置文件加载成功");
			if (duckMarketConfig2 == null)
			{
				duckMarketConfig2 = new DuckMarketConfig();
			}
			return duckMarketConfig2;
		}
		catch (Exception ex)
		{
			Logger.Error("[JsonConfigManager] ❌ 加载配置文件失败: " + ex.Message);
			Logger.Error("[JsonConfigManager] 堆栈跟踪: " + ex.StackTrace);
			return new DuckMarketConfig();
		}
	}

	public static void SaveConfig(DuckMarketConfig config)
	{
		try
		{
			string contents = JsonConvert.SerializeObject((object)config, JsonSettings);
			File.WriteAllText(ConfigFilePath, contents);
			Logger.Info("[JsonConfigManager] ✅ 配置文件保存成功");
		}
		catch (Exception ex)
		{
			Logger.Error("[JsonConfigManager] ❌ 保存配置文件失败: " + ex.Message);
			Logger.Error("[JsonConfigManager] 堆栈跟踪: " + ex.StackTrace);
		}
	}

	public static string GetConfigFilePath()
	{
		return ConfigFilePath;
	}
}
