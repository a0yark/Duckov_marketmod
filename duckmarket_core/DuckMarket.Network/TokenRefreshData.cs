using Newtonsoft.Json;

namespace DuckMarket.Network;

public class TokenRefreshData
{
	[JsonProperty("access_token")]
	public string access_token { get; set; }

	[JsonProperty("refresh_token")]
	public string refresh_token { get; set; }

	[JsonProperty("token_type")]
	public string token_type { get; set; }

	[JsonProperty("expires_at")]
	public string expires_at { get; set; }

	[JsonProperty("user_id")]
	public int user_id { get; set; }

	[JsonProperty("steam_id")]
	public string steam_id { get; set; }

	[JsonProperty("username")]
	public string username { get; set; }
}
