using Newtonsoft.Json;

namespace DuckMarket.Network;

public class TokenVerifyResponse
{
	[JsonProperty("code")]
	public string code { get; set; }

	[JsonProperty("message")]
	public string message { get; set; }

	[JsonProperty("data")]
	public TokenVerifyData data { get; set; }
}
