using Newtonsoft.Json;

namespace DuckMarket.Network;

public class TokenVerifyData
{
	[JsonProperty("user_id")]
	public int user_id { get; set; }

	[JsonProperty("steam_id")]
	public string steam_id { get; set; }

	[JsonProperty("username")]
	public string username { get; set; }

	[JsonProperty("expires_at")]
	public string expires_at { get; set; }
}
