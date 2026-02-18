using Newtonsoft.Json;

namespace DuckMarket.Network;

public class P2PTicketStatusData
{
	[JsonProperty("status")]
	public string status { get; set; }

	[JsonProperty("steam_id")]
	public string steam_id { get; set; }

	[JsonProperty("username")]
	public string username { get; set; }

	[JsonProperty("user_id")]
	public int user_id { get; set; }

	[JsonProperty("access_token")]
	public string access_token { get; set; }

	[JsonProperty("refresh_token")]
	public string refresh_token { get; set; }

	[JsonProperty("error_message")]
	public string error_message { get; set; }
}
