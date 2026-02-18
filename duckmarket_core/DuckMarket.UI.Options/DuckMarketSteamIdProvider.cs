using System;
using Steamworks;

namespace DuckMarket.UI.Options;

public class DuckMarketSteamIdProvider : OptionsProviderBase
{
	private string _displayText = "N/A";

	public override string Key => "DuckMarket_SteamId";

	public void Initialize()
	{
		try
		{
			string personaName = SteamFriends.GetPersonaName();
			string steamIdText = ((object)SteamUser.GetSteamID()/*cast due to .constrained prefix*/).ToString();
			_displayText = personaName + " (" + steamIdText + ")";
			Logger.Info("[DuckMarketSteamIdProvider] Display Text: " + _displayText);
		}
		catch (Exception ex)
		{
			Logger.Error("[DuckMarketSteamIdProvider] Failed to get Steam info: " + ex.Message);
			_displayText = "N/A";
		}
	}

	public override string[] GetOptions()
	{
		return new string[1] { _displayText };
	}

	public override string GetCurrentOption()
	{
		return _displayText;
	}

	public override void Set(int index)
	{
		Logger.Verbose("[DuckMarketSteamIdProvider] Steam ID is read-only, ignoring Set() call");
	}
}
