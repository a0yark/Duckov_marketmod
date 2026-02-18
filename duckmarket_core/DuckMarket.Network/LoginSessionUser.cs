using Newtonsoft.Json;

namespace DuckMarket.Network;

public class LoginSessionUser
{
	[JsonProperty("user_id")]
	public int user_id { get; set; }

	[JsonProperty("steam_id")]
	public string steam_id { get; set; }

	[JsonProperty("username")]
	public string username { get; set; }

	[JsonProperty("avatar_url")]
	public string avatar_url { get; set; }

	[JsonProperty("profile_url")]
	public string profile_url { get; set; }
}
