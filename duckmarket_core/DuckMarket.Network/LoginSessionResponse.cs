using Newtonsoft.Json;

namespace DuckMarket.Network;

public class LoginSessionResponse
{
	[JsonProperty("session_id")]
	public string session_id { get; set; }

	[JsonProperty("login_url")]
	public string login_url { get; set; }

	[JsonProperty("expires_in")]
	public int expires_in { get; set; }

	[JsonProperty("expires_at")]
	public string expires_at { get; set; }
}
