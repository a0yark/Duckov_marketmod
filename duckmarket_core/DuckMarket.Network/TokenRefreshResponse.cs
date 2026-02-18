using Newtonsoft.Json;

namespace DuckMarket.Network;

public class TokenRefreshResponse
{
	[JsonProperty("code")]
	public string code { get; set; }

	[JsonProperty("message")]
	public string message { get; set; }

	[JsonProperty("data")]
	public TokenRefreshData data { get; set; }
}
