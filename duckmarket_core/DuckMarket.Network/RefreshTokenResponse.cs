using Newtonsoft.Json;

namespace DuckMarket.Network;

public class RefreshTokenResponse
{
	[JsonProperty("code")]
	public string code { get; set; }

	[JsonProperty("message")]
	public string message { get; set; }

	[JsonProperty("data")]
	public RefreshTokenData data { get; set; }
}
