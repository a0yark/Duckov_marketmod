using DuckMarket.Core;

namespace DuckMarket.UI.Options;

public class DuckMarketSliderProvider : OptionsProviderBase
{
	private string _key = "";

	private float _defaultValue;

	public override string Key => _key;

	public void Initialize(string key, float defaultValue)
	{
		_key = key;
		_defaultValue = defaultValue;
		Logger.Verbose(string.Format("[DuckMarketSliderProvider] Initialized: key={0}, defaultValue={1}", key, defaultValue));
	}

	public override string GetCurrentOption()
	{
		return DuckMarketSettings.GetFloatSetting(_key, _defaultValue).ToString("F1");
	}

	public override string[] GetOptions()
	{
		return new string[0];
	}

	public override void Set(int index)
	{
	}
}
