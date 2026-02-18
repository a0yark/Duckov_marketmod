using System;
using System.IO;
using System.Reflection;

namespace DuckMarket.Core;

public static class ModVersion
{
	public static readonly string Version;

	public static readonly string UserAgent;

	public static readonly string DisplayVersion;

	static ModVersion()
	{
		try
		{
			Version version = Assembly.GetExecutingAssembly().GetName().Version;
			Version = string.Format("{0}.{1}.{2}", version.Major, version.Minor, version.Build);
			UserAgent = "DuckMarket-MOD/" + Version;
			DisplayVersion = "MOD v" + Version;
			Logger.Verbose("[ModVersion] ✅ Version initialized: " + Version);
			Logger.Info("[ModVersion]   - User-Agent: " + UserAgent);
			Logger.Info("[ModVersion]   - Display: " + DisplayVersion);
		}
		catch (Exception ex)
		{
			Version = "1.1.0";
			UserAgent = "DuckMarket-MOD/" + Version;
			DisplayVersion = "MOD v" + Version;
			Logger.Error("[ModVersion] ❌ Failed to get assembly version, using default: " + Version);
			Logger.Error("[ModVersion] Error: " + ex.Message);
		}
	}

	public static string GetFullInfo()
	{
		try
		{
			Assembly executingAssembly = Assembly.GetExecutingAssembly();
			Version version = executingAssembly.GetName().Version;
			DateTime buildDate = GetBuildDate(executingAssembly);
			return string.Format("DuckMarket v{0} (Build: {1}, Date: {2:yyyy-MM-dd HH:mm:ss})", Version, version.Revision, buildDate);
		}
		catch
		{
			return "DuckMarket v" + Version;
		}
	}

	private static DateTime GetBuildDate(Assembly assembly)
	{
		try
		{
			string location = assembly.Location;
			if (!string.IsNullOrEmpty(location) && File.Exists(location))
			{
				return File.GetLastWriteTime(location);
			}
		}
		catch
		{
		}
		return DateTime.Now;
	}
}
