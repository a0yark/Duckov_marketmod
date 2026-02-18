using Newtonsoft.Json;

namespace DuckMarket.Network;

public class RefreshTokenData
{
	[JsonProperty("access_token")]
	public string access_token { get; set; }

	[JsonProperty("user_id")]
	public int user_id { get; set; }
}
