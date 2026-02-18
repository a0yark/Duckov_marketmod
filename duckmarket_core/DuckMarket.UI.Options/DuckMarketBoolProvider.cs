using DuckMarket.Core;

namespace DuckMarket.UI.Options;

public class DuckMarketBoolProvider : OptionsProviderBase
{
	private string _key = "";

	private bool _defaultValue;

	private readonly string[] _options = new string[2]
	{
		"False",
		"True"
	};

	public override string Key => _key;

	public void Initialize(string key, bool defaultValue)
	{
		_key = key;
		_defaultValue = defaultValue;
		Logger.Verbose(string.Format("[DuckMarketBoolProvider] Initialized: key={0}, defaultValue={1}", key, defaultValue));
	}

	public override string GetCurrentOption()
	{
		if (!DuckMarketSettings.GetBoolSetting(_key, _defaultValue))
		{
			return "False";
		}
		return "True";
	}

	public override string[] GetOptions()
	{
		return _options;
	}

	public override void Set(int index)
	{
		if (index >= 0 && index < _options.Length)
		{
			bool isEnabled = index == 1;
			DuckMarketSettings.SetBoolSetting(_key, isEnabled);
			Logger.Info(string.Format("[DuckMarketBoolProvider] Set {0} = {1}", _key, isEnabled));
		}
	}
}
